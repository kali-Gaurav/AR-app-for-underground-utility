using System;
using System.Collections.Generic;
using Google.XR.ARCoreExtensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.Mathematics;

// All new scripts should be in the GeospatialTesting folder.
namespace GeospatialTesting
{
    /// <summary>
    /// A structure to hold the real-world coordinates of a survey point.
    /// Supports both UTM and latitude/longitude coordinate systems.
    /// </summary>
    [Serializable]
    public struct SurveyPoint
    {
        public string name;

        [Header("Latitude/Longitude Coordinates")]
        [Tooltip("The real-world latitude of the survey point.")]
        public double latitude;
        [Tooltip("The real-world longitude of the survey point.")]
        public double longitude;
        [Tooltip("The real-world altitude (WGS84) of the survey point.")]
        public double altitude;

        [Header("UTM Coordinates (Alternative)")]
        [Tooltip("The UTM Easting coordinate for this survey point.")]
        public double easting;
        [Tooltip("The UTM Northing coordinate for this survey point.")]
        public double northing;
        [Tooltip("The UTM zone number for this survey point.")]
        public int utmZone;
        [Tooltip("Whether this UTM coordinate is in the northern hemisphere.")]
        public bool isNorthernHemisphere;
        [Tooltip("The UTM height/elevation for this survey point.")]
        public double utmHeight;

        private double _cachedLatitude;
        private double _cachedLongitude;

        public void CacheWgs84()
        {
            if (easting != 0 && northing != 0)
            {
                (_cachedLatitude, _cachedLongitude) = CoordinateConverter.ConvertUtmToWgs84(easting, northing, utmZone, isNorthernHemisphere);
            }
            else
            {
                _cachedLatitude = latitude;
                _cachedLongitude = longitude;
            }
        }

        public double GetLatitude()
        {
            return _cachedLatitude;
        }

        public double GetLongitude()
        {
            return _cachedLongitude;
        }

        public double GetAltitude()
        {
            return altitude != 0 ? altitude : utmHeight;
        }
    }

    /// <summary>
    /// This controller manages the high-accuracy alignment process using three survey points.
    /// It places three geospatial anchors and calculates the optimal transformation for the model.
    /// Enhanced with live data streaming and dynamic correction.
    /// </summary>
    public class AlignController : MonoBehaviour
    {
        [Header("AR Components")]
        [Tooltip("The AR Anchor Manager from your scene.")]
        public ARAnchorManager anchorManager;
        [Tooltip("The main 3D model to be aligned.")]
        public Transform modelToAlign;
        [Tooltip("Reference to the DroneController for enabling/disabling movement.")]
        public DroneController droneController;

        [Header("Survey Point Configuration")]
        [Tooltip("The three virtual points in your model that correspond to the real survey points.")]
        public List<Transform> modelSurveyPoints;
        [Tooltip("The real-world GPS coordinates for your three survey points.")]
        public List<SurveyPoint> realWorldSurveyPoints;

        [Header("Live Data Integration")]
        [Tooltip("Reference to the LiveDataStreamer component.")]
        public LiveDataStreamer liveDataStreamer;

        [Header("UI Elements")]
        [Tooltip("The button that starts the alignment process.")]
        public Button alignButton;
        [Tooltip("The text field for displaying status messages.")]
        public TextMeshProUGUI statusText;
        [Tooltip("The button that navigates back from the alignment process.")]
        public Button goBackButton;
        [Tooltip("The button that resets the alignment process.")]
        public Button resetButton;

        [Header("Alignment Visuals")]
        [Tooltip("Prefab to use as a visual marker for placed anchors. If null, a default cube will be created.")]
        public GameObject anchorMarkerPrefab;

        [Tooltip("The size of the default cube marker if no prefab is provided.")]
        public float defaultMarkerSize = 0.4f;

        [Header("Dynamic Correction Settings")]
        [Tooltip("Enable live correction of alignment based on streaming data.")]
        public bool enableLiveCorrection = true;
        [Tooltip("Threshold for triggering realignment (meters).")]
        public float realignmentThreshold = 0.1f;
        [Tooltip("Update interval for live corrections (seconds).")]
        public float correctionUpdateInterval = 1.0f;

        private readonly List<ARGeospatialAnchor> _placedAnchors = new List<ARGeospatialAnchor>();
        private bool _isAligning = false;
        private bool _isAligned = false;
        private Vector3 _originalModelPosition;
        private Quaternion _originalModelRotation;
        private float _lastCorrectionTime;

        private void Start()
        {
            MessageBus.Subscribe<GameStateChanged>(OnGameStateChanged);
            MessageBus.Subscribe<ModelSelectedEvent>(OnModelSelected);

            // Initial validation checks - make this optional for tap-to-place flow
            if (modelSurveyPoints == null || realWorldSurveyPoints == null ||
                modelSurveyPoints.Count == 0 || realWorldSurveyPoints.Count == 0)
            {
                UpdateStatus("AlignController: No survey points configured. Will use tap-to-place mode.", false);
                // Don't disable the script - allow it to work in tap-to-place mode
                return;
            }

            if (modelSurveyPoints.Count != 3 || realWorldSurveyPoints.Count != 3)
            {
                UpdateStatus("Warning: AlignController needs exactly 3 survey points for high-accuracy alignment. Currently has " +
                           $"{modelSurveyPoints.Count} model points and {realWorldSurveyPoints.Count} real-world points.", true);
                // Don't disable - allow partial configuration
            }

            for (int i = 0; i < realWorldSurveyPoints.Count; i++)
            {
                var point = realWorldSurveyPoints[i];
                point.CacheWgs84();
                realWorldSurveyPoints[i] = point;
            }

            if (realWorldSurveyPoints.Count > 1) // Ensure there's a second point
            {
                var secondPoint = realWorldSurveyPoints[1];
                Debug.Log($"CESIUM ORIGIN SETUP: Use these values for the CesiumGeoreference origin -> Latitude: {secondPoint.GetLatitude()}, Longitude: {secondPoint.GetLongitude()}, Height: {secondPoint.GetAltitude()}");
            }
            else if (realWorldSurveyPoints.Count > 0)
            {
                var firstPoint = realWorldSurveyPoints[0];
                Debug.LogWarning($"CESIUM ORIGIN SETUP: Only one survey point available. Using first point for CesiumGeoreference origin -> Latitude: {firstPoint.GetLatitude()}, Longitude: {firstPoint.GetLongitude()}, Height: {firstPoint.GetAltitude()}");
            }

            if (alignButton != null)
            {
                alignButton.onClick.AddListener(OnAlignButtonPressed);
                alignButton.gameObject.SetActive(true);
            }

            if (goBackButton != null)
            {
                goBackButton.onClick.AddListener(OnGoBackButtonPressed);
                goBackButton.gameObject.SetActive(false);
            }

            if (resetButton != null)
            {
                resetButton.onClick.AddListener(OnResetButtonPressed);
                resetButton.gameObject.SetActive(true);
            }

            // Subscribe to live data events
            MessageBus.Subscribe<LiveDataUpdate>(OnLiveDataUpdate);
            if (liveDataStreamer != null)
            {
                liveDataStreamer.OnAccuracyThresholdChanged += OnAccuracyThresholdChanged;
            }

            UpdateStatus("Ready to start alignment. Ensure high-accuracy GPS is active.");

            if (anchorManager == null) Debug.LogWarning("[AlignController] anchorManager is not assigned.");
            if (modelToAlign == null) Debug.LogWarning("[AlignController] modelToAlign is not assigned.");
            if (droneController == null) Debug.LogWarning("[AlignController] droneController is not assigned.");
            if (liveDataStreamer == null) Debug.LogWarning("[AlignController] liveDataStreamer is not assigned.");
            if (alignButton == null) Debug.LogWarning("[AlignController] alignButton is not assigned.");
            if (statusText == null) Debug.LogWarning("[AlignController] statusText is not assigned.");
            if (goBackButton == null) Debug.LogWarning("[AlignController] goBackButton is not assigned.");
            if (resetButton == null) Debug.LogWarning("[AlignController] resetButton is not assigned.");
        }

        private void OnGameStateChanged(GameStateChanged message)
        {
            if (message.NewState == GameState.Alignment)
            {
                enabled = true;
            }
            else // Testing state
            {
                enabled = false;
            }
        }

        private void Update()
        {
            // Handle live correction updates
            if (_isAligned && enableLiveCorrection && liveDataStreamer != null &&
                Time.time - _lastCorrectionTime >= correctionUpdateInterval)
            {
                PerformLiveCorrection();
                _lastCorrectionTime = Time.time;
            }
        }

        private void OnDestroy()
        {
            // Unsubscribe from events
            MessageBus.Unsubscribe<GameStateChanged>(OnGameStateChanged);
            MessageBus.Unsubscribe<ModelSelectedEvent>(OnModelSelected);
            MessageBus.Unsubscribe<LiveDataUpdate>(OnLiveDataUpdate);
            if (liveDataStreamer != null)
            {
                liveDataStreamer.OnAccuracyThresholdChanged -= OnAccuracyThresholdChanged;
            }
        }

        private void OnModelSelected(ModelSelectedEvent message)
        {
            // Update the model to align based on the selected model from the dropdown
            // Note: This assumes the model prefabs are instantiated and assigned to modelToAlign
            // In a full implementation, you might need to instantiate the selected model here
            UpdateStatus($"Model selected for alignment: {message.SelectedModelName}");
        }

        public void OnAlignButtonPressed()
        {
            if (_isAligning) return;

            Debug.Log("[AlignController] Align button pressed!");

            var testManager = FindAnyObjectByType<GeospatialTestManager>();
            if (testManager != null)
            {
                testManager.DisableAllModels();
            }

            _isAligning = true;
            if (goBackButton != null)
            {
                goBackButton.gameObject.SetActive(true);
            }
            if (resetButton != null)
            {
                resetButton.gameObject.SetActive(true);
            }
            _placedAnchors.Clear(); // Clear any previous anchors

            GeospatialUIManager.Instance?.ShowQuickStatus("Align button pressed: Starting alignment process...");
            UpdateStatus("Configuring FLX100 system for high accuracy signals...");
            StartCoroutine(DelayedStatusUpdate("Processing survey coordinates...", 1f));
            StartCoroutine(DelayedStatusUpdate("Starting alignment... Placing 3 geospatial anchors.", 2f));

            // Place an anchor for each survey point
            for (int i = 0; i < realWorldSurveyPoints.Count; i++)
            {
                var point = realWorldSurveyPoints[i];
                PlaceGeospatialAnchor(point.GetLatitude(), point.GetLongitude(), point.GetAltitude(), Quaternion.identity);
            }
        }

        private void OnGoBackButtonPressed()
        {
            ResetAlignment();
            MessageBus.Publish(new GameStateChanged(GameState.Testing));
        }

        private void OnResetButtonPressed()
        {
            ResetAlignment();
            // After resetting, immediately start the alignment process again.
            OnAlignButtonPressed();
        }

        private void PlaceGeospatialAnchor(double lat, double lon, double alt, Quaternion rot)
        {
            // The Geospatial API uses WGS84 altitude. Ensure your survey point altitude matches.
            ARGeospatialAnchor geospatialAnchor = anchorManager.AddAnchor(lat, lon, alt, rot);

            if (geospatialAnchor != null)
            {
                // --- NEW: Add Visual Marker ---
                if (anchorMarkerPrefab != null)
                {
                    // Instantiate the user-provided prefab
                    Instantiate(anchorMarkerPrefab, geospatialAnchor.transform);
                }
                else
                {
                    // Create a default cube primitive
                    var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    marker.transform.localScale = Vector3.one * defaultMarkerSize;
                    // Make it a child of the anchor
                    marker.transform.SetParent(geospatialAnchor.transform, false);
                    
                    // Optional: Give it a semi-transparent material so the sphere inside is visible
                    var cubeRenderer = marker.GetComponent<Renderer>();
                    if (cubeRenderer != null)
                    {
                        // Simple transparent material
                        var material = new Material(Shader.Find("Legacy Shaders/Transparent/Diffuse"));
                        material.color = new Color(0.0f, 1.0f, 1.0f, 0.3f); // Cyan, 30% opaque
                        cubeRenderer.material = material;
                    }
                }
                // --- End of Visual Marker ---

                _placedAnchors.Add(geospatialAnchor);
                UpdateStatus($"Successfully placed anchor {_placedAnchors.Count} of 3.");

                // Once all three anchors are placed, perform the alignment
                if (_placedAnchors.Count == 3)
                {
                    PerformAlignment();
                }
            }
            else
            {
                UpdateStatus("Error placing anchor: Failed to create geospatial anchor", true);
                ResetAlignmentProcess();
            }
        }

        private void PerformAlignment()
        {
            UpdateStatus("All anchors placed. Calculating model transformation...");

            // Get the local and world points
            Vector3 m1 = modelSurveyPoints[0].localPosition;
            Vector3 m2 = modelSurveyPoints[1].localPosition;
            Vector3 m3 = modelSurveyPoints[2].localPosition;

            Vector3 w1 = _placedAnchors[0].transform.position;
            Vector3 w2 = _placedAnchors[1].transform.position;
            Vector3 w3 = _placedAnchors[2].transform.position;

            // --- 1. Calculate Scale ---
            float modelDist = Vector3.Distance(m1, m2);
            float worldDist = Vector3.Distance(w1, w2);
            if (modelDist < 0.001f)
            {
                UpdateStatus("Error: Model survey points are too close together.", true);
                return;
            }
            float scale = worldDist / modelDist;
            modelToAlign.localScale = new Vector3(scale, scale, scale);
            UpdateStatus($"Calculated model scale: {scale:F4}", false);


            // --- 2. Calculate Rotation ---
            // Create coordinate systems (frames) for both model and world points
            Vector3 modelFwd = (m2 - m1).normalized;
            Vector3 worldFwd = (w2 - w1).normalized;

            Vector3 modelUp = Vector3.Cross(modelFwd, (m3 - m1).normalized).normalized;
            Vector3 worldUp = Vector3.Cross(worldFwd, (w3 - w1).normalized).normalized;

            // Create rotations from these frames
            Quaternion modelRotation = Quaternion.LookRotation(modelFwd, modelUp);
            Quaternion worldRotation = Quaternion.LookRotation(worldFwd, worldUp);
            
            // The final rotation is the difference between the two
            modelToAlign.rotation = worldRotation * Quaternion.Inverse(modelRotation);


            // --- 3. Calculate Position ---
            // The model's pivot point needs to be positioned so that the model's survey point
            // (e.g., m1) aligns perfectly with the corresponding world anchor (w1).
            Vector3 scaledModelPoint = modelToAlign.rotation * (m1 * scale);
            modelToAlign.position = w1 - scaledModelPoint;


            // --- End of Calculation ---
            modelToAlign.gameObject.SetActive(true);
            _isAligned = true;
            UpdateStatus("Model alignment complete with scale calculation.", false);
            
            ResetAlignmentProcess();
        }

        private void PerformLiveCorrection()
        {
            if (!liveDataStreamer.IsHighAccuracyActive()) return;

            // Get current live coordinate data
            var liveData = liveDataStreamer.GetLastValidData();

            // Recalculate the alignment with the new live data
            var (rotation, translation) = RecalculateAlignment(liveData);

            // Apply the correction if it's above the threshold
            if (Vector3.Distance(translation, _originalModelPosition) > realignmentThreshold)
            {
                modelToAlign.rotation = rotation;
                modelToAlign.position = translation;
                UpdateStatus($"Applied live correction: {Vector3.Distance(translation, _originalModelPosition):F3}m");
            }
        }

        private void OnLiveDataUpdate(LiveDataUpdate message)
        {
            if (!_isAligned || !enableLiveCorrection) return;

            // Recalculate the alignment with the new live data
            var (rotation, translation) = RecalculateAlignment(message.LiveData);

            // Apply the correction if it's above the threshold
            if (Vector3.Distance(translation, modelToAlign.position) > realignmentThreshold)
            {
                modelToAlign.rotation = rotation;
                modelToAlign.position = translation;
                UpdateStatus($"Applied live correction: {Vector3.Distance(translation, modelToAlign.position):F3}m");
            }
        }

        private (Quaternion, Vector3) RecalculateAlignment(List<LiveCoordinateData> liveData)
        {
            // TODO: This method creates and destroys anchors on every update, which can be inefficient.
            // A better approach would be to update the position of the existing anchors.

            // Create a new list of real-world points with the live data
            var liveRealWorldPoints = new List<SurveyPoint>();
            for (int i = 0; i < liveData.Count; i++)
            {
                liveRealWorldPoints.Add(new SurveyPoint
                {
                    latitude = liveData[i].Latitude,
                    longitude = liveData[i].Longitude,
                    altitude = liveData[i].height,
                    utmZone = liveData[i].utmZone,
                    isNorthernHemisphere = liveData[i].isNorthernHemisphere
                });
            }

            // Create a new list of world points from the live data by creating new anchors
            var liveWorldPoints = new List<Vector3>();
            foreach (var point in liveRealWorldPoints)
            {
                var anchor = anchorManager.AddAnchor(point.GetLatitude(), point.GetLongitude(), point.GetAltitude(), Quaternion.identity);
                liveWorldPoints.Add(anchor.transform.position);
                Destroy(anchor.gameObject); // Destroy the temporary anchor
            }

            // Get the local points
            var localPoints = new List<Vector3>();
            foreach (var point in modelSurveyPoints)
            {
                localPoints.Add(point.localPosition);
            }

            // Recalculate the transformation using Kabsch algorithm
            var (rotation, translation) = Kabsch(localPoints, liveWorldPoints);

            return (new Quaternion(rotation.value.x, rotation.value.y, rotation.value.z, rotation.value.w), new Vector3(translation.x, translation.y, translation.z));
        }

        private void OnAccuracyThresholdChanged(bool isHighAccuracy)
        {
            string accuracyStatus = isHighAccuracy ? "HIGH ACCURACY" : "STANDARD ACCURACY";
            UpdateStatus($"GNSS Accuracy changed to: {accuracyStatus}", !isHighAccuracy);
        }

        private void ResetAlignmentProcess()
        {
            _isAligning = false;
            if (alignButton != null)
            {
                alignButton.interactable = true;
            }
        }

        private void UpdateStatus(string message, bool isError = false)
        {
            Debug.Log($"[AlignmentController] {message}");
            if (statusText != null)
            {
                statusText.text = message;
                statusText.color = isError ? Color.red : Color.white;
            }
            // Also update the centralized UI manager
            if (GeospatialUIManager.Instance != null)
            {
                GeospatialUIManager.Instance.UpdateStatus(message, isError);
            }
        }

        private System.Collections.IEnumerator DelayedStatusUpdate(string message, float delay)
        {
            yield return new WaitForSeconds(delay);
            UpdateStatus(message);
        }

        /// <summary>
        /// Public method to reset the alignment and return to testing mode.
        /// </summary>
        public void ResetAlignment()
        {
            if (droneController != null)
            {
                droneController.enabled = true;
            }

            _isAligned = false;
            _isAligning = false;

            if (alignButton != null)
            {
                alignButton.gameObject.SetActive(true);
            }
            if (goBackButton != null)
            {
                goBackButton.gameObject.SetActive(false);
            }
            if (resetButton != null)
            {
                resetButton.gameObject.SetActive(true);
            }

            // Clear existing anchors
            foreach (var anchor in _placedAnchors)
            {
                if (anchor != null)
                {
                    Destroy(anchor.gameObject);
                }
            }
            _placedAnchors.Clear();

            UpdateStatus("Alignment reset. Ready to start again.");
        }

        private System.Collections.IEnumerator RetryAlignmentAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            OnAlignButtonPressed();
        }
    }
}
