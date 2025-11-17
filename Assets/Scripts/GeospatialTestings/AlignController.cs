using System;
using System.Collections.Generic;
using Google.XR.ARCoreExtensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// All new scripts should be in the GeospatialTesting folder.
namespace GeospatialTesting
{
    /// <summary>
    /// A structure to hold the real-world coordinates of a survey point.
    /// </summary>
    [Serializable]
    public struct SurveyPoint
    {
        public string name;
        [Tooltip("The real-world latitude of the survey point.")]
        public double latitude;
        [Tooltip("The real-world longitude of the survey point.")]
        public double longitude;
        [Tooltip("The real-world altitude (WGS84) of the survey point.")]
        public double altitude;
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
            // Initial validation checks
            if (modelSurveyPoints.Count != 3 || realWorldSurveyPoints.Count != 3)
            {
                UpdateStatus("Error: Exactly 3 model points and 3 real-world points must be configured.", true);
                return;
            }

            if (alignButton != null)
            {
                alignButton.onClick.AddListener(OnAlignButtonPressed);
            }

            // Subscribe to live data events
            if (liveDataStreamer != null)
            {
                liveDataStreamer.OnCoordinateUpdate += OnLiveCoordinateUpdate;
                liveDataStreamer.OnAccuracyThresholdChanged += OnAccuracyThresholdChanged;
            }

            UpdateStatus("Ready to start alignment. Ensure high-accuracy GPS is active.");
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
            if (liveDataStreamer != null)
            {
                liveDataStreamer.OnCoordinateUpdate -= OnLiveCoordinateUpdate;
                liveDataStreamer.OnAccuracyThresholdChanged -= OnAccuracyThresholdChanged;
            }
        }

        private void OnAlignButtonPressed()
        {
            if (_isAligning) return;

            _isAligning = true;
            alignButton.interactable = false;
            _placedAnchors.Clear(); // Clear any previous anchors

            UpdateStatus("Starting alignment... Placing 3 geospatial anchors.");

            // Place an anchor for each survey point
            for (int i = 0; i < realWorldSurveyPoints.Count; i++)
            {
                var point = realWorldSurveyPoints[i];
                PlaceGeospatialAnchor(point.latitude, point.longitude, point.altitude, Quaternion.identity);
            }
        }

        private void PlaceGeospatialAnchor(double lat, double lon, double alt, Quaternion rot)
        {
            // The Geospatial API uses WGS84 altitude. Ensure your survey point altitude matches.
            ARGeospatialAnchor geospatialAnchor = anchorManager.AddAnchor(lat, lon, alt, rot);

            if (geospatialAnchor != null)
            {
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

            // Get the positions of the three virtual points in the model's local space
            Vector3 p1_local = modelSurveyPoints[0].localPosition;
            Vector3 p2_local = modelSurveyPoints[1].localPosition;
            Vector3 p3_local = modelSurveyPoints[2].localPosition;

            // Get the world positions of the three newly created real-world anchors
            Vector3 q1_world = _placedAnchors[0].transform.position;
            Vector3 q2_world = _placedAnchors[1].transform.position;
            Vector3 q3_world = _placedAnchors[2].transform.position;

            // --- Calculate the transformation ---
            // This is a simplified version of the Kabsch algorithm for 3 points.

            // 1. Find the centroids of both point sets
            Vector3 p_centroid = (p1_local + p2_local + p3_local) / 3.0f;
            Vector3 q_centroid = (q1_world + q2_world + q3_world) / 3.0f;

            // 2. Define two basis vectors for each coordinate system
            Vector3 p_vec1 = (p1_local - p_centroid).normalized;
            Vector3 p_vec2 = (p2_local - p_centroid).normalized;
            Vector3 q_vec1 = (q1_world - q_centroid).normalized;
            Vector3 q_vec2 = (q2_world - q_centroid).normalized;

            // 3. Create rotation matrices (as Quaternions) for both systems
            // This aligns the local model's coordinate system with the world anchor's coordinate system.
            Quaternion p_rotation = Quaternion.LookRotation(Vector3.Cross(p_vec1, p_vec2), p_vec1);
            Quaternion q_rotation = Quaternion.LookRotation(Vector3.Cross(q_vec1, q_vec2), q_vec1);

            // 4. Calculate the final rotation and position for the model
            // The final rotation aligns the model's orientation with the anchor's orientation.
            modelToAlign.rotation = q_rotation * Quaternion.Inverse(p_rotation);

            // The final position moves the model so its centroid aligns with the anchor's centroid,
            // adjusted for the new rotation.
            modelToAlign.position = q_centroid - modelToAlign.rotation * p_centroid;

            // --- End of Calculation ---

            // Store original transformation for live corrections
            _originalModelPosition = modelToAlign.position;
            _originalModelRotation = modelToAlign.rotation;

            modelToAlign.gameObject.SetActive(true);
            _isAligned = true;
            UpdateStatus("Alignment complete! Model is now placed with live correction active.", false);

            // Optional: Clean up the anchor GameObjects if they are not needed for visualization
            foreach (var anchor in _placedAnchors)
            {
                 // You might want to keep them for debugging
                 // Destroy(anchor.gameObject);
            }

            ResetAlignmentProcess();
        }

        /// <summary>
        /// Performs live correction of the model alignment based on streaming GNSS data.
        /// </summary>
        private void PerformLiveCorrection()
        {
            if (!liveDataStreamer.IsHighAccuracyActive()) return;

            // Get current live coordinate data
            var liveData = liveDataStreamer.GetLastValidData();

            // Calculate correction based on reference point movement
            // This is a simplified approach - in practice, you'd use all three points
            Vector3 correctionVector = CalculateCorrectionVector(liveData);

            if (correctionVector.magnitude > realignmentThreshold)
            {
                // Apply correction
                modelToAlign.position = _originalModelPosition + correctionVector;
                UpdateStatus($"Applied live correction: {correctionVector.magnitude:F3}m");
            }
        }

        /// <summary>
        /// Calculates the correction vector based on live coordinate data.
        /// </summary>
        private Vector3 CalculateCorrectionVector(LiveCoordinateData liveData)
        {
            // This is a simplified implementation
            // In a full implementation, you'd compare the live coordinates of all three survey points
            // and recalculate the full transformation matrix

            // For now, assume the first survey point is being updated
            var referencePoint = realWorldSurveyPoints[0];
            var modelPoint = modelSurveyPoints[0];

            // Calculate the difference between expected and actual coordinates
            double deltaLat = liveData.Latitude - referencePoint.latitude;
            double deltaLon = liveData.Longitude - referencePoint.longitude;
            double deltaAlt = liveData.height - referencePoint.altitude;

            // Convert to Unity world space (approximate conversion)
            float metersPerDegreeLat = 111320f; // Approximate
            float metersPerDegreeLon = 111320f * Mathf.Cos(Mathf.Deg2Rad * (float)referencePoint.latitude);

            Vector3 correction = new Vector3(
                (float)(deltaLon * metersPerDegreeLon),
                (float)deltaAlt,
                (float)(deltaLat * metersPerDegreeLat)
            );

            return correction;
        }

        private void OnLiveCoordinateUpdate(LiveCoordinateData data)
        {
            // Handle live coordinate updates if needed
            // This could trigger accuracy-based UI updates
        }

        private void OnAccuracyThresholdChanged(bool isHighAccuracy)
        {
            string accuracyStatus = isHighAccuracy ? "HIGH ACCURACY" : "STANDARD ACCURACY";
            UpdateStatus($"GNSS Accuracy changed to: {accuracyStatus}", !isHighAccuracy);
        }

        private void ResetAlignmentProcess()
        {
            _isAligning = false;
            alignButton.interactable = true;
        }

        private void UpdateStatus(string message, bool isError = false)
        {
            Debug.Log($"[AlignmentController] {message}");
            if (statusText != null)
            {
                statusText.text = message;
                statusText.color = isError ? Color.red : Color.white;
            }
        }

        /// <summary>
        /// Public method to reset the alignment.
        /// </summary>
        public void ResetAlignment()
        {
            _isAligned = false;
            _isAligning = false;
            alignButton.interactable = true;
            modelToAlign.gameObject.SetActive(false);
            UpdateStatus("Alignment reset. Ready to start again.");
        }
    }
}
