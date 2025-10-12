using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ImageTrackingController : MonoBehaviour
{
    private ARTrackedImageManager trackedImageManager;

    void Awake()
    {
        trackedImageManager = GetComponent<ARTrackedImageManager>();
    }

    void OnEnable()
    {
        trackedImageManager.trackedImagesChanged += OnTrackedImagesChanged;
    }

    void OnDisable()
    {
        trackedImageManager.trackedImagesChanged -= OnTrackedImagesChanged;
    }

    void OnTrackedImagesChanged(ARTrackedImagesChangedEventArgs eventArgs)
    {
        foreach (var trackedImage in eventArgs.updated)
        {
            bool isTracking = trackedImage.trackingState == TrackingState.Tracking;
            if (isTracking)
            {
                if (!trackedImage.transform.GetChild(0).gameObject.activeSelf)
                {
                    trackedImage.transform.GetChild(0).gameObject.SetActive(true);
                }
            } else
            {
                for (int i = 0; i < trackedImage.transform.childCount; i++)
                {
                    trackedImage.transform.GetChild(i).gameObject.SetActive(false);
                }
            }
        }
    }
}