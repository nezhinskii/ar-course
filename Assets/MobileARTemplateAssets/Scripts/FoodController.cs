using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class FoodController : MonoBehaviour
{
    private ARRaycastManager raycastManager;
    private ARPlaneManager planeManager;
    private GameObject snakeHead;
    [SerializeField] private float minDistanceFromSnake = 0.5f;
    private MeshRenderer meshRenderer;
    private Collider objectCollider;

    void Start()
    {
        raycastManager = FindObjectOfType<ARRaycastManager>();
        planeManager = FindObjectOfType<ARPlaneManager>();
        snakeHead = GameObject.Find("SnakeHead");
        meshRenderer = gameObject.GetComponent<MeshRenderer>();
        objectCollider = gameObject.GetComponent<Collider>();
        meshRenderer.enabled = false;
        objectCollider.enabled = false;
        PlaceFood();
    }

    private void Update()
    {
        if (!meshRenderer.enabled)
        {
            PlaceFood();
        }
    }

    public void PlaceFood()
    {
        meshRenderer.enabled = false;
        objectCollider.enabled = false;
        ARPlane snakePlane = GetSnakePlane();
        Debug.Log(snakePlane);
        if (snakePlane == null) return;
        
        int maxAttempts = 50;
        for (int attempts = 0; attempts < maxAttempts; attempts++)
        {
            Vector2 planeSize = snakePlane.size;
            Vector2 randomLocalPoint = new Vector2(
                Random.Range(-planeSize.x / 2f, planeSize.x / 2f),
                Random.Range(-planeSize.y / 2f, planeSize.y / 2f)
            );

            Vector3 worldPoint = snakePlane.transform.TransformPoint(new Vector3(randomLocalPoint.x, 0, randomLocalPoint.y));

            if (Vector3.Distance(worldPoint, snakeHead.transform.position) >= minDistanceFromSnake)
            {
                Ray ray = new Ray(worldPoint + Vector3.up * 0.5f, Vector3.down);
                var hits = new System.Collections.Generic.List<ARRaycastHit>();
                if (raycastManager.Raycast(ray, hits, TrackableType.PlaneWithinPolygon) && hits[0].trackable == snakePlane)
                {
                    transform.position = hits[0].pose.position;
                    transform.rotation = hits[0].pose.rotation;
                    meshRenderer.enabled = true;
                    objectCollider.enabled = true;
                    return;
                }
            }
        }
    }

    private ARPlane GetSnakePlane()
    {
        Ray ray = new Ray(snakeHead.transform.position + Vector3.up * 0.5f, Vector3.down);
        var hits = new System.Collections.Generic.List<ARRaycastHit>();
        if (raycastManager.Raycast(ray, hits, TrackableType.PlaneWithinPolygon))
        {
            return hits[0].trackable as ARPlane;
        }
        return null;
    }
}