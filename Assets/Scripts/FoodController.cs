using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[RequireComponent(typeof(Collider))]
public class FoodController : MonoBehaviour
{
    [SerializeField] private float minDistanceFromSnake = 1f;

    private ARRaycastManager raycastManager;
    private Transform snakeHead;
    private MeshRenderer meshRenderer;
    private Collider col;

    private void Awake()
    {
        raycastManager = FindObjectOfType<ARRaycastManager>();
        meshRenderer = GetComponentInChildren<MeshRenderer>();
        col = GetComponent<Collider>();

        meshRenderer.enabled = false;
        col.enabled = false;
    }

    public void PlaceOnPlane(Transform snakeHeadTransform, ARPlane targetPlane)
    {
        snakeHead = snakeHeadTransform;

        int maxAttempts = 50;
        for (int i = 0; i < maxAttempts; i++)
        {
            Vector2 planeSize = targetPlane.size;
            Vector2 randomLocal = new Vector2(
                Random.Range(-planeSize.x / 2f, planeSize.x / 2f),
                Random.Range(-planeSize.y / 2f, planeSize.y / 2f)
            );

            Vector3 worldPoint = targetPlane.transform.TransformPoint(new Vector3(randomLocal.x, 0, randomLocal.y));

            if (Vector3.Distance(worldPoint, snakeHead.position) < minDistanceFromSnake)
                continue;

            var hits = new List<ARRaycastHit>();
            Ray ray = new Ray(worldPoint + Vector3.up * 0.5f, Vector3.down);
            if (raycastManager.Raycast(ray, hits, TrackableType.PlaneWithinPolygon) &&
                hits[0].trackable == targetPlane)
            {
                transform.position = hits[0].pose.position;
                transform.rotation = hits[0].pose.rotation;
                meshRenderer.enabled = true;
                col.enabled = true;
                return;
            }
        }

        meshRenderer.enabled = false;
        col.enabled = false;
    }
}