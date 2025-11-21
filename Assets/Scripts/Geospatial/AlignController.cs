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
            var localPoints = new List<Vector3>();
            foreach (var point in modelSurveyPoints)
            {
                localPoints.Add(point.localPosition);
            }

            // Get the world positions of the three newly created real-world anchors
            var worldPoints = new List<Vector3>();
            foreach (var anchor in _placedAnchors)
            {
                worldPoints.Add(anchor.transform.position);
            }

            // --- Calculate the transformation using Kabsch algorithm ---
            var (rotation, translation) = Kabsch(localPoints, worldPoints);

            // Apply the transformation to the model
            modelToAlign.rotation = rotation;
            modelToAlign.position = translation;

            // --- End of Calculation ---

            // Store original transformation for live corrections
            _originalModelPosition = modelToAlign.position;
            _originalModelRotation = modelToAlign.rotation;

            modelToAlign.gameObject.SetActive(true);
            _isAligned = true;
            UpdateStatus("Model has jumped into its real world coordinates space.", false);

            // Optional: Clean up the anchor GameObjects if they are not needed for visualization
            foreach (var anchor in _placedAnchors)
            {
                // You might want to keep them for debugging
                // Destroy(anchor.gameObject);
            }

            ResetAlignmentProcess();
        }

        /// <summary>
        /// Implementation of the Kabsch algorithm to find the optimal rotation and translation
        /// between two sets of corresponding points.
        /// </summary>
        /// <param name="points1">The first set of points.</param>
        /// <param name="points2">The second set of points.</param>
        /// <returns>A tuple containing the optimal rotation and translation.</returns>
        public static (quaternion, float3) Kabsch(List<Vector3> points1, List<Vector3> points2)
        {
            if (points1.Count != points2.Count)
            {
                throw new ArgumentException("The number of points in both lists must be equal.");
            }

            // 1. Find the centroids of both point sets
            var centroid1 = float3.zero;
            var centroid2 = float3.zero;
            for (int i = 0; i < points1.Count; i++)
            {
                centroid1 += (float3)points1[i];
                centroid2 += (float3)points2[i];
            }
            centroid1 /= points1.Count;
            centroid2 /= points2.Count;

            // 2. Center the points around their centroids
            var centeredPoints1 = new List<float3>();
            var centeredPoints2 = new List<float3>();
            for (int i = 0; i < points1.Count; i++)
            {
                centeredPoints1.Add((float3)points1[i] - centroid1);
                centeredPoints2.Add((float3)points2[i] - centroid2);
            }

            // 3. Calculate the covariance matrix
            var covarianceMatrix = float3x3.zero;
            for (int i = 0; i < centeredPoints1.Count; i++)
            {
                covarianceMatrix.c0 += centeredPoints1[i] * centeredPoints2[i].x;
                covarianceMatrix.c1 += centeredPoints1[i] * centeredPoints2[i].y;
                covarianceMatrix.c2 += centeredPoints1[i] * centeredPoints2[i].z;
            }

            // 4. Perform Singular Value Decomposition (SVD)
            Svd(covarianceMatrix, out var u, out var s, out var v);

            // 5. Calculate the rotation
            var rotation = math.mul(v, math.transpose(u));

            // 6. Handle reflection
            if (math.determinant(rotation) < 0)
            {
                v.c2 *= -1;
                rotation = math.mul(v, math.transpose(u));
            }

            // 7. Calculate the translation
            var translation = centroid2 - math.mul(rotation, centroid1);

            return (new quaternion(rotation), translation);
        }

        // Self-contained SVD for 3x3 matrix, based on "Numerical Recipes in C"
        private static void Svd(float3x3 a, out float3x3 u, out float3 s, out float3x3 v)
        {
            u = float3x3.identity;
            v = float3x3.identity;
            s = float3.zero;

            float[] g = new float[3];
            float[] w = new float[3];
            float anorm = 0, c = 0, f = 0, h = 0, scale = 0, x = 0, y = 0, z = 0;

            for (int i = 0; i < 3; i++)
            {
                g[i] = 0;
                scale = 0;
                for (int k = 0; k < 3; k++)
                {
                    scale += math.abs(a[i][k]);
                }

                if (scale > 0)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        a[i][k] /= scale;
                        anorm += a[i][k] * a[i][k];
                    }
                    f = a[i][i];
                    g[i] = -math.sqrt(anorm) * (f >= 0 ? 1 : -1);
                    h = f * g[i] - anorm;
                    a[i][i] = f - g[i];

                    for (int j = i + 1; j < 3; j++)
                    {
                        f = 0;
                        for (int k = 0; k < 3; k++)
                        {
                            f += a[i][k] * a[j][k];
                        }
                        f /= h;
                        for (int k = 0; k < 3; k++)
                        {
                            a[j][k] += f * a[i][k];
                        }
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        a[i][k] *= scale;
                    }
                }
            }

            for (int i = 0; i < 3; i++)
            {
                w[i] = g[i];
            }

            for (int i = 2; i >= 0; i--)
            {
                if (g[i] != 0)
                {
                    for (int j = i + 1; j < 3; j++)
                    {
                        float sum = 0;
                        for (int k = i; k < 3; k++)
                        {
                            sum += a[k][i] * a[k][j];
                        }
                        sum /= (a[i][i] * g[i]);
                        for (int k = i; k < 3; k++)
                        {
                            a[k][j] += sum * a[k][i];
                        }
                    }
                    for (int j = i; j < 3; j++)
                    {
                        a[j][i] /= g[i];
                    }
                }
                else
                {
                    for (int j = i; j < 3; j++)
                    {
                        a[j][i] = 0;
                    }
                }
                a[i][i] += 1;
            }

            for (int k = 2; k >= 0; k--)
            {
                for (int its = 0; its < 30; its++)
                {
                    bool flag = true;
                    int l;
                    for (l = k; l >= 0; l--)
                    {
                        int nm = l - 1;
                        if (math.abs(g[l]) + anorm == anorm)
                        {
                            flag = false;
                            break;
                        }
                        if (nm >= 0 && math.abs(w[nm]) + anorm == anorm)
                        {
                            c = 0;
                            float s_val = 1;
                            for (int i = l; i <= k; i++)
                            {
                                f = s_val * g[i];
                                g[i] = c * g[i];
                                if (math.abs(f) + anorm == anorm) break;
                                h = w[i];
                                float r = math.sqrt(f * f + h * h);
                                w[i] = r;
                                c = h / r;
                                s_val = -f / r;
                                for (int j = 0; j < 3; j++)
                                {
                                    y = a[j][nm];
                                    z = a[j][i];
                                    a[j][nm] = y * c + z * s_val;
                                    a[j][i] = z * c - y * s_val;
                                }
                            }
                        }
                    }
                    if (flag)
                    {
                        z = w[k];
                        if (l == k)
                        {
                            if (z < 0)
                            {
                                w[k] = -z;
                                for (int j = 0; j < 3; j++)
                                {
                                    v[j][k] = -v[j][k];
                                }
                            }
                            break;
                        }
                        x = w[l];
                        y = w[k - 1];
                        g[k] = y;
                        h = g[k];
                        f = ((y - z) * (y + z) + (g[k] - h) * (g[k] + h)) / (2 * h * y);
                        g[k] = math.sqrt(f * f + 1);
                        f = ((x - z) * (x + z) + h * (y / (f + (f >= 0 ? g[k] : -g[k])) - h)) / x;

                        c = 1;
                        float s_val2 = 1;
                        for (int j = l; j < k; j++)
                        {
                            int i = j + 1;
                            g[i] = w[i];
                            y = g[i];
                            h = s_val2 * y;
                            y = c * y;
                            z = math.sqrt(f * f + h * h);
                            w[i] = z;
                            c = f / z;
                            s_val2 = h / z;
                            f = x * c + g[j] * s_val2;
                            g[j] = g[j] * c - x * s_val2;
                            h = y * s_val2;
                            y = y * c;
                            for (int nm2 = 0; nm2 < 3; nm2++)
                            {
                                x = v[nm2][j];
                                z = v[nm2][i];
                                v[nm2][j] = x * c + z * s_val2;
                                v[nm2][i] = z * c - x * s_val2;
                            }
                            z = math.sqrt(f * f + h * h);
                            w[j] = z;
                            if (z != 0)
                            {
                                c = f / z;
                                s_val2 = h / z;
                            }
                            f = c * g[j] + s_val2 * y;
                            x = c * y - s_val2 * g[j];
                            for (int nm2 = 0; nm2 < 3; nm2++)
                            {
                                y = a[nm2][j];
                                z = a[nm2][i];
                                a[nm2][j] = y * c + z * s_val2;
                                a[nm2][i] = z * c - y * s_val2;
                            }
                        }
                        g[l] = 0;
                        g[k] = f;
                        w[k] = x;
                    }
                }
            }

            s = new float3(w[0], w[1], w[2]);
            u = a;
        }


        /// <summary>
        /// Performs live correction of the model alignment based on streaming GNSS data.
        /// </summary>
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
