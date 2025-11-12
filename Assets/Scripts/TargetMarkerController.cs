using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class TargetMarkerController : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private float raycastInterval = 0.02f;
    private float raycastTimer = 0f;
    private Camera arCamera;
    private ARRaycastManager raycastManager;

    void Start()
    {
        raycastManager = FindObjectOfType<ARRaycastManager>();
        arCamera = Camera.main;
    }

    void Update()
    {
        if (!gameManager.IsPlaying && !gameManager.IsFieldSetup)
            return;
        raycastTimer += Time.deltaTime;
        if (raycastTimer >= raycastInterval)
        {
            Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
            Ray ray = arCamera.ScreenPointToRay(screenCenter);
            var hits = new System.Collections.Generic.List<ARRaycastHit>();

            if (raycastManager.Raycast(ray, hits, TrackableType.PlaneWithinPolygon))
            {
                Pose hitPose = hits[0].pose;
                transform.position = hitPose.position;
                transform.rotation = hitPose.rotation * Quaternion.Euler(180, 0, 0);
            }
            raycastTimer = 0f;
        }
    }
}