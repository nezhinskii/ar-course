using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class TargetMarkerController : MonoBehaviour
{
    private Camera arCamera;
    private ARRaycastManager raycastManager;
    private ARAnchor anchor;

    void Start()
    {
        anchor = GetComponent<ARAnchor>();
        raycastManager = FindObjectOfType<ARRaycastManager>();
        arCamera = Camera.main;
    }

    void Update()
    {
        Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Ray ray = arCamera.ScreenPointToRay(screenCenter);
        var hits = new System.Collections.Generic.List<ARRaycastHit>();

        if (raycastManager.Raycast(ray, hits, TrackableType.PlaneWithinPolygon))
        {
            Pose hitPose = hits[0].pose;
            transform.position = hitPose.position;
            transform.rotation = hitPose.rotation;
        }
    }
}