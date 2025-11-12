using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class SnakeHeadController : MonoBehaviour
{
    [SerializeField] private Transform targetMarker;
    [SerializeField] private float speed = 0.5f;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameObject bodySegmentPrefab;
    [SerializeField] private int initialBodyLength = 5;
    [SerializeField] private float turnSpeed = 1f;
    [SerializeField] private float inertiaDistance = 0.1f;
    [SerializeField] private float positionRecordInterval = 0.02f;
    [SerializeField] private float planeCheckInterval = 1f;
    [SerializeField] private int spacing = 5;
    [SerializeField] private Material eatMaterial;
    [SerializeField] private int ignoreCollisionSegments = 3;
    [SerializeField] private AudioClip eatSound;
    [SerializeField] private AudioClip gameOverSound;

    private ARRaycastManager raycastManager;
    private List<GameObject> bodySegments = new List<GameObject>();
    private List<Vector3> positionHistory = new List<Vector3>();
    private Vector3 currentDirection;
    private float positionTimer = 0f;
    private float planeCheckTimer = 0f;
    private MeshRenderer[] headRenderers;
    private Material[] originalMaterials;
    private ARPlane currentPlane;
    private AudioSource audioSource;
    public ARPlane GetCurrentPlane() => currentPlane;

    void Awake()
    {
        raycastManager = FindObjectOfType<ARRaycastManager>();
        headRenderers = GetComponentsInChildren<MeshRenderer>();
        originalMaterials = headRenderers.Select(r => r.material).ToArray();
        audioSource = GetComponent<AudioSource>();
        Hide();
        currentDirection = Vector3.forward;
    }
    
    public void Hide()
    {
        foreach (var item in headRenderers)
        {
            item.enabled = false;
        };
    }

    public void Initialize()
    {
        ClearBodySegments();
        ClearPositionHistory();
        ResetPlacement();

        foreach (var item in headRenderers)
        {
            item.enabled = true;
        };
        PlaceOnPlane();
    }

    public void ClearBodySegments()
    {
        foreach (GameObject segment in bodySegments)
            Destroy(segment);
        bodySegments.Clear();
    }

    public void ClearPositionHistory()
    {
        positionHistory.Clear();
        positionTimer = 0f;
    }

    public void ResetPlacement()
    {
        currentPlane = null;
    }

    void Update()
    {
        if (!gameManager.IsPlaying)
            return;

        if (currentPlane != null)
        {
            MoveToTarget();
        }
        else
        {
            PlaceOnPlane();
        }
    }

    void FixedUpdate()
    {
        if (!gameManager.IsPlaying || currentPlane == null) return;
        UpdatePositionRecording();
    }

    void LateUpdate()
    {
        if (!gameManager.IsPlaying) return;
        UpdateBodySegments();
    }

    private void PlaceOnPlane()
    {
        Vector2 screenBottomCenter = new Vector2(Screen.width / 2f, Screen.height / 4f);
        Ray ray = Camera.main.ScreenPointToRay(screenBottomCenter);
        var hits = new List<ARRaycastHit>();

        if (raycastManager.Raycast(ray, hits, TrackableType.PlaneWithinPolygon))
        {
            transform.position = hits[0].pose.position;
            transform.rotation = hits[0].pose.rotation;
            currentPlane = hits[0].trackable as ARPlane;

            if (bodySegments.Count == 0)
            {
                for (int i = 0; i < initialBodyLength; i++)
                    AddBodySegment();
            }
        }
    }

    private void MoveToTarget()
    {
        Vector3 targetPosition = targetMarker.position;
        Vector3 desiredDirection = (targetPosition - transform.position).normalized;

        if (Vector3.Distance(transform.position, targetPosition) >= inertiaDistance)
        {
            currentDirection = Vector3.Slerp(currentDirection, desiredDirection, turnSpeed * Time.deltaTime);
        }

        transform.position += currentDirection * speed * Time.deltaTime;
        transform.forward = currentDirection;

        planeCheckTimer += Time.deltaTime;
        if (planeCheckTimer >= planeCheckInterval)
        {
            planeCheckTimer = 0;

            Ray ray = new Ray(transform.position + Vector3.up * 0.5f, Vector3.down);
            var hits = new List<ARRaycastHit>();
            if (raycastManager.Raycast(ray, hits, TrackableType.PlaneWithinPolygon))
            {
                transform.position = new Vector3(transform.position.x, hits[0].pose.position.y, transform.position.z);
                ARPlane newPlane = hits[0].trackable as ARPlane;
                if (newPlane != currentPlane)
                {
                    currentPlane = newPlane;
                    gameManager.RespawnFood();
                }
            }
        }
    }

    private void UpdatePositionRecording()
    {
        positionHistory.Add(transform.position);
        int maxHistory = bodySegments.Count * spacing + 50;
        while (positionHistory.Count > maxHistory)
        {
            positionHistory.RemoveAt(0);
        }
    }

    private void UpdateBodySegments()
    {
        for (int i = 0; i < bodySegments.Count; i++)
        {
            int posIndex = positionHistory.Count - 1 - (i + 1) * spacing;
            if (posIndex >= 0)
            {
                bodySegments[i].transform.position = positionHistory[posIndex];
            }
        }
    }

    public void AddBodySegment()
    {
        Vector3 segmentPosition;
        int lastSegmentIndex = bodySegments.Count * spacing;
        if (positionHistory.Count > lastSegmentIndex)
        {
            segmentPosition = positionHistory[positionHistory.Count - 1 - lastSegmentIndex];
        }
        else
        {
            segmentPosition = transform.position - currentDirection * 0.1f;
        }

        GameObject segment = Instantiate(bodySegmentPrefab, segmentPosition, Quaternion.identity);
        segment.transform.SetParent(transform.parent);
        bodySegments.Add(segment);

        if (bodySegments.Count <= ignoreCollisionSegments)
        {
            segment.tag = "BodyFirst";
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Food"))
        {
            audioSource.PlayOneShot(eatSound);
            AddBodySegment();
            gameManager.OnFoodConsumed();
            StartCoroutine(FlashHeadMaterial());
        }
        else if (other.CompareTag("Body"))
        {
            audioSource.PlayOneShot(gameOverSound);
            gameManager.GameOver();
        }
    }

    private IEnumerator FlashHeadMaterial()
    {
        foreach (var item in headRenderers)
        {
            item.material = eatMaterial;
        };
        yield return new WaitForSeconds(0.1f);
        for(int i = 0; i < originalMaterials.Length; i++)
        {
            headRenderers[i].material = originalMaterials[i];
        };
        yield return new WaitForSeconds(0.1f);
        foreach (var item in headRenderers)
        {
            item.material = eatMaterial;
        };
        yield return new WaitForSeconds(0.1f);
        for (int i = 0; i < originalMaterials.Length; i++)
        {
            headRenderers[i].material = originalMaterials[i];
        };
    }
}