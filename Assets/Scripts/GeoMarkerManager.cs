using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Niantic.Lightship.AR.WorldPositioning;
using Niantic.Lightship.AR.XRSubsystems;
using System.Linq;
using System.Collections;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;
using UnityEngine.Timeline;

[System.Serializable]
public class MarkerDatabase
{
    public List<MarkerData> Markers = new List<MarkerData>();
}

[RequireComponent(typeof(ARWorldPositioningManager))]
public class GeoMarkerManager : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private GameObject markerPrefab;
    [SerializeField] private int maxVisibleMarkers = 10;
    [SerializeField] private float maxDistance = 200f;

    [Header("Debug")]
    [SerializeField] private bool showDebugUI = true;
    [SerializeField] private bool verboseLogging = true;

    public UnityAction OnWPSInitialized;

    private ARWorldPositioningManager _wpsManager;
    private ARWorldPositioningObjectHelper _objectHelper;
    private ARWorldPositioningCameraHelper _cameraHelper;
    private Camera _arCamera;

    private MarkerDatabase _database;
    private string _savePath;
    private List<GameObject> _activeMarkers = new();

    private bool _isInitialized = false;
    private int _spawnedThisSession = 0;

    public bool IsInitialized => _isInitialized;
    public List<GameObject> ActiveMarkers => _activeMarkers;

    void Awake()
    {
        _arCamera = Camera.main;

        Log("Awake: Started GeoMarkerManager initialization");

        _wpsManager = GetComponent<ARWorldPositioningManager>();
        _objectHelper = GetComponent<ARWorldPositioningObjectHelper>();
        _cameraHelper = FindObjectOfType<ARWorldPositioningCameraHelper>();
        _savePath = Path.Combine(Application.persistentDataPath, "geo_markers.json");
        Log($"Awake: DB path {_savePath}");

        LoadMarkers();
    }

    void OnEnable()
    {
        Log("OnEnable: Subscribe to WPS events");
        if (_wpsManager) _wpsManager.OnStatusChanged += OnWPSStatusChanged;
    }

    void OnDisable()
    {
        Log("OnDisable: Unsubscribing from WPS events");
        if (_wpsManager) _wpsManager.OnStatusChanged -= OnWPSStatusChanged;
    }

    private void OnWPSStatusChanged(WorldPositioningStatus status)
    {
        Log($"OnWPSStatusChanged: WPS Status - {status}");

        if (status == WorldPositioningStatus.Available && !_isInitialized)
        {
            _isInitialized = true;
            Log("OnWPSStatusChanged: WPS is ready");
            UpdateVisibleMarkers();
            OnWPSInitialized?.Invoke();
            Log("OnWPSStatusChanged: OnWPSInitialized called");
        }
    }

    void Update()
    {
        if (!_isInitialized) return;
        if (Time.frameCount % 120 == 0)
        {
            Log($"[GPS] Lat: {_cameraHelper.Latitude:F6}, Lon: {_cameraHelper.Longitude:F6}, Alt: {_cameraHelper.Altitude:F1}");
            Log($"[WPS] Status: {_wpsManager.Status}, Active markers: {_activeMarkers.Count}");
        }

        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            Vector2 touchPos = Input.GetTouch(0).position;
            TryTapOnMarker(touchPos);
        }
    }

    private void SaveMarkers()
    {
        string json = JsonUtility.ToJson(_database, true);
        File.WriteAllText(_savePath, json);
        Log($"SaveMarkers: Saved {_database.Markers.Count} markers to {_savePath}");
    }
    private void LoadMarkers()
    {
        if (File.Exists(_savePath))
        {
            string json = File.ReadAllText(_savePath);
            _database = JsonUtility.FromJson<MarkerDatabase>(json);
            Log($"LoadMarkers: Loaded {_database.Markers.Count} markers from DB");
        }
        else
        {
            _database = new MarkerDatabase();
            Log("LoadMarkers: DB path not found — new DB created");
        }
    }

    public void AddMarkerAtCurrentLocation()
    {
        Log("AddMarkerAtCurrentLocation: PRESSED");

        if (!_isInitialized)
        {
            LogError("AddMarkerAtCurrentLocation: WPS not initialized yet");
            return;
        }

        var data = new MarkerData
        {
            Latitude = _cameraHelper.Latitude,
            Longitude = _cameraHelper.Longitude,
            Timestamp = System.DateTime.Now.ToString("o")
        };

        var newObject = Instantiate(markerPrefab, Vector3.zero, Quaternion.identity);
        var geoComp = newObject.GetComponent<GeoMarker>();
        geoComp.Data = data;

        _activeMarkers.Add(newObject);
        _objectHelper.AddOrUpdateObject(
            newObject,
            data.Latitude,
            data.Longitude,
            0,
            Quaternion.identity
        );
        StartCoroutine(CheckDistanceAndHide(newObject, data));

        _database.Markers.Add(data);
        SaveMarkers();

        Log($"AddMarkerAtCurrentLocation: NEW MARKER Lat {data.Latitude:F6}, Lon {data.Longitude:F6}");
    }

    private void UpdateVisibleMarkers()
    {
        Log($"UpdateVisibleMarkers: CALLED");
        Log($"UpdateVisibleMarkers: Markers in DB - {_database.Markers.Count}");

        foreach (var marker in _activeMarkers)
        {
            if (marker)
            {
                Destroy(marker);
            }
        }
        _activeMarkers.Clear();
        _spawnedThisSession = 0;

        if (_database.Markers.Count == 0)
        {
            Log("UpdateVisibleMarkers: No markers in DB");
            return;
        }

        var recent = _database.Markers
            .OrderByDescending(m => m.Timestamp)
            .Take(maxVisibleMarkers)
            .ToList();

        foreach (var data in recent)
        {
            var tempObj = new GameObject("TempDistanceCheck");
            _objectHelper.AddOrUpdateObject(tempObj, data.Latitude, data.Longitude, 0, Quaternion.identity);

            float distance = Vector3.Distance(Camera.main.transform.position, tempObj.transform.position);

            Destroy(tempObj);

            Log($"UpdateVisibleMarkers: Marker {data.Latitude:F6},{data.Longitude:F6} | Distance: {distance:F1}ì");

            if (distance > maxDistance + 100f)
            {
                Log($"UpdateVisibleMarkers: Marker too far ({distance:F0}m > {maxDistance + 10f}m) — skipping");
                continue;
            }

            var newObject = Instantiate(markerPrefab, Vector3.zero, Quaternion.identity);
            var geoComp = newObject.GetComponent<GeoMarker>();
            geoComp.Data = data;

            _activeMarkers.Add(newObject);
            _spawnedThisSession++;

            LogSuccess($"UpdateVisibleMarkers: Marker spawned #{_spawnedThisSession}");

            double groundHeight = _cameraHelper.Altitude - 1.6;
            double markerHeight = groundHeight + 1.0f;

            _objectHelper.AddOrUpdateObject(newObject, data.Latitude, data.Longitude, 0, Quaternion.identity);

            StartCoroutine(CheckDistanceAndHide(newObject, data));
        }

        Log($"UpdateVisibleMarkers: FINISHED, {_spawnedThisSession} active markers");
    }

    private IEnumerator CheckDistanceAndHide(GameObject marker, MarkerData data)
    {
        var wait = new WaitForSeconds(1f);
        bool wasVisible = false;

        Log($"CheckDistanceAndHide: Started coroutine for marker ID {marker.GetInstanceID()}");

        while (marker != null)
        {
            if (!marker.activeInHierarchy)
            {
                LogWarning($"CheckDistanceAndHide: Marker ID {marker.GetInstanceID()} deactivated");
                yield return wait;
                continue;
            }

            float distance = Vector3.Distance(Camera.main.transform.position, marker.transform.position);
            bool inRange = distance <= maxDistance;

            if (inRange && !wasVisible)
            {
                wasVisible = true;
            }

            marker.SetActive(inRange);

            if (showDebugUI && inRange)
            {
                var label = marker.GetComponentInChildren<TMPro.TextMeshPro>();
                if (label) label.text = $"{distance:F0}m";
            }

            yield return wait;
        }

    }

    private bool IsPointerOverUI(Vector2 screenPos)
    {
        var eventData = new PointerEventData(EventSystem.current)
        {
            position = screenPos
        };

        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (var result in results)
        {
            if (result.gameObject.GetComponent<UnityEngine.UI.Button>() != null)
            {
                return true;
            }
        }

        return false;
    }

    private void TryTapOnMarker(Vector2 screenPos)
    {
        if (IsPointerOverUI(screenPos))
        {
            return;
        }
        Ray ray = _arCamera.ScreenPointToRay(screenPos);
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity))
        {
            var geoMarker = hit.collider.GetComponent<GeoMarker>();
            if (geoMarker != null)
            {
                OnMarkerTapped(geoMarker);
                return;
            }
        }
    }
    public void OnMarkerTapped(GeoMarker marker)
    {
        if (marker == null || marker.Data == null) return;

        Log($"OnMarkerTapped: On marker {marker.Data.Latitude:F6}, {marker.Data.Longitude:F6}");

        if (_activeMarkers.Contains(marker.gameObject))
        {
            _activeMarkers.Remove(marker.gameObject);
            Destroy(marker.gameObject);
            LogSuccess("OnMarkerTapped: Marker deleted");
        }

        _database.Markers.Remove(marker.Data);
        SaveMarkers();
    }

    private void Log(string msg) { if (verboseLogging) Debug.Log($"[GeoMarker] {msg}"); }
    private void LogSuccess(string msg) { if (verboseLogging) Debug.Log($"[GeoMarker SUCCESS] {msg}"); }
    private void LogWarning(string msg) { Debug.LogWarning($"[GeoMarker WARNING] {msg}"); }
    private void LogError(string msg) { Debug.LogError($"[GeoMarker ERROR] {msg}"); }
}