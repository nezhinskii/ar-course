using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARInputHandler : MonoBehaviour
{
    private ARRaycastManager arRaycastManager;
    public GameObject objectToSpawn;
    public Material selectedMaterial;
    public Material baseMaterial;
    private Camera arCamera;
    private GameObject selectedObject;
    private bool isDragging;

    void Start()
    {
        arRaycastManager = FindObjectOfType<ARRaycastManager>();
        arCamera = Camera.main;
        isDragging = false;
    }

    void Update()
    {
        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);
            HandleOneTouch(touch);
        }
        else if (Input.touchCount == 0 && Input.GetMouseButton(0))
        {
            HandleMouse();
        }
    }

    void HandleOneTouch(Touch touch)
    {
        if (touch.phase == TouchPhase.Began)
        {
            HandleTouchBegan(touch.position);
        }
        else if (touch.phase == TouchPhase.Moved && isDragging && selectedObject != null)
        {
            UpdateObjectPosition(touch.position);
        } else if (touch.phase == TouchPhase.Ended)
        {
            isDragging = false;
        }
    }

    void HandleMouse()
    {
        if (Input.GetMouseButtonDown(0))
        {
            HandleTouchBegan(Input.mousePosition);
        }
        else if (Input.GetMouseButton(0) && isDragging && selectedObject != null)
        {
            UpdateObjectPosition(Input.mousePosition);
        }
        else if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
        }
    }

    void HandleTouchBegan(Vector2 screenPosition)
    {
        isDragging = false;
        Ray ray = arCamera.ScreenPointToRay(screenPosition);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit))
        {
            if (hit.transform.CompareTag("ARObject"))
            {
                if (hit.transform.gameObject == selectedObject)
                {
                    return;
                }
                DeselectObject();
                selectedObject = hit.transform.gameObject;
                isDragging = true;
                Renderer renderer = selectedObject.GetComponent<Renderer>();
                renderer.material = selectedMaterial;
                return;
            }
        }
        List<ARRaycastHit> hits = new List<ARRaycastHit>();
        if (arRaycastManager.Raycast(screenPosition, hits, TrackableType.PlaneWithinPolygon))
        {
            ARRaycastHit firstHit = hits[0];
            GameObject newObject = Instantiate(objectToSpawn, firstHit.pose.position, firstHit.pose.rotation);
        }
    }

    void UpdateObjectPosition(Vector2 screenPosition)
    {
        List<ARRaycastHit> hits = new List<ARRaycastHit>();
        if (arRaycastManager.Raycast(screenPosition, hits, TrackableType.PlaneWithinPolygon))
        {
            ARRaycastHit firstHit = hits[0];
            selectedObject.transform.position = firstHit.pose.position;
        }
    }

    void DeselectObject()
    {
        if (selectedObject != null)
        {
            Renderer renderer = selectedObject.GetComponent<Renderer>();
            renderer.material = baseMaterial;
        }
        selectedObject = null;
    }
}