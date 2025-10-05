using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[RequireComponent(typeof(ARAnchor))]
public class SnakeHeadController : MonoBehaviour
{
    [SerializeField] private Transform targetMarker;
    [SerializeField] private float speed = 0.4f;
    private ARRaycastManager raycastManager;
    [SerializeField] private GameObject gameUIManager;
    [SerializeField] private GameObject bodySegmentPrefab;
    [SerializeField] private GameObject foodPrefab;
    [SerializeField] private int initialBodyLength = 5;
    [SerializeField] private float turnSpeed = 1f;
    [SerializeField] private float inertiaDistance = 0.1f;
    [SerializeField] private float positionRecordInterval = 0.02f;
    [SerializeField] private int spacing = 5;
    [SerializeField] private Material eatMaterial;
    [SerializeField] private int ignoreCollisionSegments = 3;

    private List<GameObject> bodySegments = new List<GameObject>();
    private List<Vector3> positionHistory = new List<Vector3>();
    private Vector3 currentDirection;
    private bool placed;
    private float positionTimer = 0f;
    private MeshRenderer headRenderer;
    private Material originalMaterial;
    private ARPlane currentPlane;
    private bool isPlaying = false;

    void Start()
    {
        raycastManager = FindObjectOfType<ARRaycastManager>();
        placed = false;
        currentDirection = Vector3.forward;
        headRenderer = GetComponent<MeshRenderer>();
        originalMaterial = headRenderer.material;
        headRenderer.enabled = false;
    }

    void Update()
    {
        if (!isPlaying)
        {
            return;
        }
        if (placed)
        {
            MoveToTarget();
            UpdatePositionRecording();
            UpdateBodySegments();
        }
        else
        {
            PlaceOnPlane();
        }
    }

    public void StartGame()
    {
        headRenderer.enabled = true;
        isPlaying = true;
        PlaceOnPlane();
    }

    public void StopGame()
    {
        headRenderer.enabled = false;
        isPlaying = false;
        foreach (GameObject segment in bodySegments)
        {
            Destroy(segment);
        }
        bodySegments.Clear();
        positionHistory.Clear();
        positionTimer = 0f;
        GameObject food = GameObject.FindGameObjectWithTag("Food");
        if (food != null)
        {
            Destroy(food);
        }
        placed = false;
    }

    void PlaceOnPlane()
    {
        Vector2 screenBottomCenter = new Vector2(Screen.width / 2f, Screen.height / 4f);
        Ray ray = Camera.main.ScreenPointToRay(screenBottomCenter);
        var hits = new List<ARRaycastHit>();

        if (raycastManager.Raycast(ray, hits, TrackableType.PlaneWithinPolygon))
        {
            transform.position = hits[0].pose.position;
            transform.rotation = hits[0].pose.rotation;
            placed = true;
            positionHistory.Clear();
            positionTimer = 0f;
            currentPlane = hits[0].trackable as ARPlane;
            GameObject food = Instantiate(foodPrefab, transform.position, Quaternion.identity);
            food.transform.SetParent(transform.parent);
            if (bodySegments.Count == 0)
            {
                for (int i = 0; i < initialBodyLength; i++)
                {
                    AddBodySegment();
                }
            }
        }
    }

    void MoveToTarget()
    {
        Vector3 targetPosition = targetMarker.position;
        Vector3 desiredDirection = (targetPosition - transform.position).normalized;

        if (Vector3.Distance(transform.position, targetPosition) < inertiaDistance)
        {
            desiredDirection = currentDirection;
        }
        else
        {
            currentDirection = Vector3.Slerp(currentDirection, desiredDirection, turnSpeed * Time.deltaTime);
        }
        transform.position += currentDirection * speed * Time.deltaTime;
        transform.forward = currentDirection;

        Ray ray = new Ray(transform.position + Vector3.up * 0.5f, Vector3.down);
        var hits = new System.Collections.Generic.List<ARRaycastHit>();
        if (raycastManager.Raycast(ray, hits, TrackableType.PlaneWithinPolygon))
        {
            transform.position = new Vector3(transform.position.x, hits[0].pose.position.y, transform.position.z);
            ARPlane newPlane = hits[0].trackable as ARPlane;
            if (newPlane != currentPlane)
            {
                currentPlane = newPlane;
                GameObject food = GameObject.Find("Food");
                if (food != null)
                {
                    food.GetComponent<FoodController>().PlaceFood();
                }
            }
        }
        Debug.Log(transform.position);
    }

    void UpdatePositionRecording()
    {
        positionTimer += Time.deltaTime;
        if (positionTimer >= positionRecordInterval)
        {
            positionHistory.Add(transform.position);
            positionTimer = 0f;

            int maxHistory = bodySegments.Count * spacing + 50;
            while (positionHistory.Count > maxHistory)
            {
                positionHistory.RemoveAt(0);
            }
        }
    }

    void UpdateBodySegments()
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
        if (positionHistory.Count > lastSegmentIndex && lastSegmentIndex >= 0)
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

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Food"))
        {
            FoodController food = other.GetComponent<FoodController>();
            if (food != null)
            {
                AddBodySegment();
                food.PlaceFood();
                StartCoroutine(FlashHeadMaterial());
            }
        }
        else if (other.CompareTag("Body"))
        {
            gameUIManager.GetComponent<GameUIController>().OnButtonClick();
        }
    }

    private IEnumerator FlashHeadMaterial()
    {
        headRenderer.material = eatMaterial;
        yield return new WaitForSeconds(0.1f);
        headRenderer.material = originalMaterial;
        yield return new WaitForSeconds(0.1f);
        headRenderer.material = eatMaterial;
        yield return new WaitForSeconds(0.1f);
        headRenderer.material = originalMaterial;
    }
}