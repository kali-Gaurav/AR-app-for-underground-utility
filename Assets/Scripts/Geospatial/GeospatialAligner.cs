using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Google.XR.ARCoreExtensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;

namespace GeospatialTesting
{
    /// <summary>
    /// Represents a single alignment point with geospatial coordinates and local model position.
    /// Prioritizes UTM coordinates from FLX100 GNSS receivers.
    /// </summary>
    [System.Serializable]
    public class AlignmentPoint
    {
        [Tooltip("The UTM Easting coordinate for this alignment point (from FLX100 GNSS).")]
        public double Easting;

        [Tooltip("The UTM Northing coordinate for this alignment point (from FLX100 GNSS).")]
        public double Northing;

        [Tooltip("The UTM Height/Elevation for this alignment point (from FLX100 GNSS).")]
        public double Height;

        [Tooltip("The UTM zone number (e.g., 43 for India).")]
        public int UtmZone = 43;

        [Tooltip("True if the coordinate is in the northern hemisphere.")]
        public bool IsNorthernHemisphere = true;

        [Tooltip("The corresponding position in the model's local coordinate system.")]
        public Vector3 LocalPosition;

        /// <summary>
        /// Gets the latitude, computed from UTM coordinates if available.
        /// </summary>
        public double Latitude
        {
            get
            {
                if (Easting != 0 && Northing != 0)
                {
                    CoordinateConverter.ConvertUtmToWgs84(Easting, Northing, UtmZone, IsNorthernHemisphere, out double latitude, out _);
                    return latitude;
                }
                return 0; // Default value when no UTM data
            }
        }

        /// <summary>
        /// Gets the longitude, computed from UTM coordinates if available.
        /// </summary>
        public double Longitude
        {
            get
            {
                if (Easting != 0 && Northing != 0)
                {
                    CoordinateConverter.ConvertUtmToWgs84(Easting, Northing, UtmZone, IsNorthernHemisphere, out _, out double longitude);
                    return longitude;
                }
                return 0; // Default value when no UTM data
            }
        }

        /// <summary>
        /// Validates that UTM coordinates are properly set.
        /// </summary>
        /// <returns>True if UTM coordinates are valid for conversion.</returns>
        public bool HasValidUtmCoordinates()
        {
            return Easting != 0 && Northing != 0;
        }
    }

    /// <summary>
    /// Aligns a large 3D model using three georeferenced survey points.
    /// This script calculates the precise position, rotation, and scale
    /// to fit the model between the three corresponding real-world anchors.
    /// Now supports UTM coordinates from FLX100 high-accuracy GNSS receivers.
    /// </summary>
    public class GeospatialAligner : MonoBehaviour
    {
        [Header("AR Components")]
        [SerializeField] private AREarthManager earthManager;
        [SerializeField] private ARAnchorManager anchorManager;

        [Header("Model and Alignment")]
        [Tooltip("The large model prefab to be placed and aligned.")]
        [SerializeField] private GameObject modelPrefab;

        [Tooltip("The three survey points used for alignment. Now supports UTM coordinates.")]
        [SerializeField] private List<AlignmentPoint> alignmentPoints = new List<AlignmentPoint>(3);

        [Tooltip("Set to true to also calculate and apply scale. Best if anchors are far apart.")]
        [SerializeField] private bool applyScale = false;

        [Header("Live Data Stream (FLX100)")]
        [Tooltip("Enable live coordinate updates from FLX100 GNSS receiver.")]
        [SerializeField] private bool enableLiveUpdates = false;

        [Tooltip("Update interval in seconds for live coordinate processing.")]
        [SerializeField] private float updateInterval = 1.0f;



        private readonly List<ARGeospatialAnchor> _spawnedAnchors = new List<ARGeospatialAnchor>();
        private bool _isAligned = false;
        private bool _isSavingAnchors = false;
        private readonly string _anchorIdsKey = "GeospatialAligner_AnchorIds";
        private float _lastUpdateTime = 0f;
        private GameObject _instantiatedModel;
        private bool _alignmentStarted = false;

        private void Start()
        {
            if (earthManager == null) Debug.LogWarning("[GeospatialAligner] earthManager is not assigned.");
            if (anchorManager == null) Debug.LogWarning("[GeospatialAligner] anchorManager is not assigned.");
            if (modelPrefab == null) Debug.LogWarning("[GeospatialAligner] modelPrefab is not assigned.");

            if (alignmentPoints.Count != 3)
            {
                GeospatialUIManager.Instance?.UpdateStatus("Error: Exactly 3 alignment points are required.");
                enabled = false;
            }

            // Validate that all alignment points have valid UTM coordinates
            foreach (var point in alignmentPoints)
            {
                if (!point.HasValidUtmCoordinates())
                {
                    GeospatialUIManager.Instance?.UpdateStatus("Warning: Some alignment points missing UTM coordinates. Using default values.");
                    break;
                }
            }

            // Try to load and resolve saved anchors on startup
            LoadAndResolveAnchors();
        }

        private void Update()
        {
            // Handle live updates if enabled
            if (enableLiveUpdates && Time.time - _lastUpdateTime >= updateInterval)
            {
                ProcessLiveCoordinateUpdates();
                _lastUpdateTime = Time.time;
            }

            if (_isAligned || !_alignmentStarted) return;

            // 1. Wait for ARCore session to be ready
            if (earthManager == null || earthManager.EarthTrackingState != TrackingState.Tracking)
            {
                GeospatialUIManager.Instance?.UpdateStatus("Waiting for Geospatial services...");
                return;
            }

            // 2. If ready, create the anchors (if not already created)
            if (_spawnedAnchors.Count == 0)
            {
                CreateGeospatialAnchors();
            }

            // 3. Check if all anchors are created and tracking
            if (!AreAllAnchorsTracking())
            {
                GeospatialUIManager.Instance?.UpdateStatus($"Waiting for anchors to track... ({GetTrackingCount()}/{_spawnedAnchors.Count})");
                return;
            }

            // 4. Once all anchors are tracking, perform the alignment
            GeospatialUIManager.Instance?.UpdateStatus("All anchors tracking. Calculating alignment...");
            AlignModel();
            _isAligned = true;
        }

        /// <summary>
        /// Creates the three ARGeospatialAnchors based on the alignment points.
        /// </summary>
        private void CreateGeospatialAnchors()
        {
            Debug.Log("[GeospatialAligner] Creating Geospatial Anchors...");
            // For this advanced use case, altitude is derived from the camera's pose
            // to ensure the model is placed relative to the ground as seen by the user.
            var cameraPose = earthManager.CameraGeospatialPose;

            foreach (var point in alignmentPoints)
            {
                // Use the UTM Height for altitude if available, otherwise use camera's altitude
                double altitude = point.Height != 0 ? point.Height : cameraPose.Altitude;

                // Create the anchor using ARCore Extensions method
                ARGeospatialAnchor geospatialAnchor = anchorManager.AddAnchor(
                    point.Latitude,
                    point.Longitude,
                    altitude,
                    Quaternion.identity);

                if (geospatialAnchor != null)
                {
                    _spawnedAnchors.Add(geospatialAnchor);
                    // Store anchor ID for persistence (simplified - in real implementation,
                    // you'd get the persistent ID after anchor is successfully hosted)
                    // For demonstration, we'll use trackableId as a placeholder
                    string anchorId = geospatialAnchor.trackableId.ToString();
                    // In real implementation: string anchorId = geospatialAnchor.AnchorId;
                }
                else
                {
                    Debug.Log($"[GeospatialAligner] Error: Failed to create anchor for point at {point.Latitude}");
                    enabled = false; // Stop if any anchor fails
                    return;
                }
            }
        }

        /// <summary>
        /// The core logic to calculate and apply the model's transformation.
        /// </summary>
        private void AlignModel()
        {
            // Get the three local reference points from our model definition
            Vector3 localP0 = alignmentPoints[0].LocalPosition;
            Vector3 localP1 = alignmentPoints[1].LocalPosition;
            Vector3 localP2 = alignmentPoints[2].LocalPosition;

            // Get the three world-space anchor positions
            Vector3 worldP0 = _spawnedAnchors[0].transform.position;
            Vector3 worldP1 = _spawnedAnchors[1].transform.position;
            Vector3 worldP2 = _spawnedAnchors[2].transform.position;

            // --- Calculate Transformation ---

            // 1. Calculate Rotation
            // Create a rotation that maps the local coordinate system to the world coordinate system.
            // The 'forward' vector is from P0 to P1. The 'up' vector is from P0 to P2.
            Quaternion localRotation = Quaternion.LookRotation(localP1 - localP0, localP2 - localP0);
            Quaternion worldRotation = Quaternion.LookRotation(worldP1 - worldP0, worldP2 - worldP0);

            // The final model rotation is the difference between the world and local rotations.
            Quaternion finalRotation = worldRotation * Quaternion.Inverse(localRotation);

            // 2. Calculate Scale (Optional)
            Vector3 finalScale = modelPrefab.transform.localScale;
            if (applyScale)
            {
                float localDist = Vector3.Distance(localP1, localP0);
                float worldDist = Vector3.Distance(worldP1, worldP0);
                // Uniform scale factor
                float scaleFactor = worldDist / localDist;
                finalScale *= scaleFactor;
            }

            // 3. Calculate Position
            // The final position is the world position of the first anchor,
            // adjusted by the rotated and scaled position of the model's first local point.
            Vector3 scaledAndRotatedLocalP0 = Vector3.Scale(localP0, finalScale);
            Vector3 positionOffset = finalRotation * scaledAndRotatedLocalP0;
            Vector3 finalPosition = worldP0 - positionOffset;

            // --- Apply Transformation ---
            _instantiatedModel = Instantiate(modelPrefab, finalPosition, finalRotation);
            _instantiatedModel.transform.localScale = finalScale;

            Debug.Log("[GeospatialAligner] Model aligned successfully!");

            // Notify UIManager of successful alignment
            OnAlignmentSuccess();

            // Save anchor IDs for persistence
            if (!_isSavingAnchors)
            {
                _isSavingAnchors = true;
                SaveAnchorIDs();
            }
        }

        #region Helper Functions
        private bool AreAllAnchorsTracking()
        {
            if (_spawnedAnchors.Count != 3) return false;
            foreach (var anchor in _spawnedAnchors)
            {
                if (anchor.trackingState != TrackingState.Tracking)
                {
                    return false;
                }
            }
            return true;
        }

        private int GetTrackingCount()
        {
            int count = 0;
            foreach (var anchor in _spawnedAnchors)
            {
                if (anchor.trackingState == TrackingState.Tracking) count++;
            }
            return count;
        }

        private void UpdateStatus(string message)
        {
            if (GeospatialUIManager.Instance != null)
            {
                GeospatialUIManager.Instance.UpdateStatus(message);
            }
            else
            {
                Debug.LogWarning("[GeospatialAligner] GeospatialUIManager.Instance is null. Cannot update status.");
            }
        }

        /// <summary>
        /// Attempts to load and resolve saved anchor IDs from PlayerPrefs.
        /// </summary>
        private void LoadAndResolveAnchors()
        {
            if (!PlayerPrefs.HasKey(_anchorIdsKey))
            {
                GeospatialUIManager.Instance?.UpdateStatus("No saved anchors found. Will create new ones.");
                return;
            }

            string anchorIdsString = PlayerPrefs.GetString(_anchorIdsKey);
            string[] anchorIds = anchorIdsString.Split(',');

            if (anchorIds.Length != 3)
            {
                GeospatialUIManager.Instance?.UpdateStatus("Invalid saved anchor data. Will create new anchors.");
                PlayerPrefs.DeleteKey(_anchorIdsKey);
                return;
            }

            GeospatialUIManager.Instance?.UpdateStatus("Loading saved anchors...");

            foreach (string anchorId in anchorIds)
            {
                if (!string.IsNullOrEmpty(anchorId))
                {
                    ResolveAnchorAsync(anchorId);
                }
            }
        }

        /// <summary>
        /// Resolves an anchor asynchronously using its ID.
        /// </summary>
        private void ResolveAnchorAsync(string anchorId)
        {
            // Note: The exact API for resolving anchors by ID may vary by ARCore Extensions version
            // This is a simplified implementation - you may need to adjust based on your ARCore Extensions version
            GeospatialUIManager.Instance?.UpdateStatus($"Attempting to resolve anchor: {anchorId}");

            // For now, we'll simulate the resolution process
            // In a real implementation, you would use the appropriate ARCore Extensions API
            // Example: var resolveTask = anchorManager.ResolveAnchorOnTerrainAsync(anchorId, Quaternion.identity);

            // Since the exact API isn't available in this context, we'll create a placeholder
            // that demonstrates the concept
            StartCoroutine(SimulateAnchorResolution(anchorId));
        }

        private System.Collections.IEnumerator SimulateAnchorResolution(string anchorId)
        {
            // Simulate network delay
            yield return new WaitForSeconds(1.0f);

            // In a real implementation, this would be replaced with actual anchor resolution
            // For demonstration, we'll assume resolution succeeds
            GeospatialUIManager.Instance?.UpdateStatus($"Simulated resolution of anchor: {anchorId}");

            // Note: In actual implementation, you would add the resolved anchor to _spawnedAnchors
            // _spawnedAnchors.Add(resolvedAnchor);
        }

        /// <summary>
        /// Saves the anchor IDs to PlayerPrefs for persistence.
        /// </summary>
        private void SaveAnchorIDs()
        {
            if (_spawnedAnchors.Count != 3)
            {
                UpdateStatus("Cannot save anchor IDs: not all anchors are available.");
                return;
            }

            List<string> anchorIds = new List<string>();
            foreach (var anchor in _spawnedAnchors)
            {
                if (anchor.trackableId != TrackableId.invalidId)
                {
                    // Note: In ARCore Extensions, anchor IDs are accessed differently
                    // This is a simplified approach - you may need to store the IDs when anchors are created
                    string anchorId = anchor.trackableId.ToString();
                    anchorIds.Add(anchorId);
                }
            }

            if (anchorIds.Count == 3)
            {
                string anchorIdsString = string.Join(",", anchorIds);
                PlayerPrefs.SetString(_anchorIdsKey, anchorIdsString);
                PlayerPrefs.Save();
                UpdateStatus("Anchor IDs saved successfully.");
            }
            else
            {
                UpdateStatus("Failed to save anchor IDs: some anchors don't have valid IDs.");
            }
        }

        /// <summary>
        /// Processes live coordinate updates from FLX100 GNSS receiver.
        /// Updates alignment points and triggers realignment if necessary.
        /// </summary>
        private void ProcessLiveCoordinateUpdates()
        {
            if (!enableLiveUpdates) return;

            GeospatialUIManager.Instance?.UpdateStatus("Processing live coordinate updates...");

            // In a real implementation, this would receive data from the LiveDataStreamer
            // For now, we'll simulate receiving updated coordinates

            // Check if coordinates have changed significantly enough to warrant realignment
            bool needsRealignment = CheckIfRealignmentNeeded();

            if (needsRealignment && _isAligned)
            {
                GeospatialUIManager.Instance?.UpdateStatus("Significant coordinate change detected. Re-aligning model...");
                StartCoroutine(RealignModelWithLiveData());
            }
            else
            {
                GeospatialUIManager.Instance?.UpdateStatus("Live coordinates updated - no realignment needed");
            }
        }

        /// <summary>
        /// Checks if the live coordinate changes require model realignment.
        /// </summary>
        private bool CheckIfRealignmentNeeded()
        {
            // TODO: This is a simplified check. In practice, you'd compare the new coordinates
            // with the original survey points and determine if the change exceeds a threshold.
            return false; // For now, don't trigger realignment
        }

        /// <summary>
        /// Realigns the model using updated live coordinate data.
        /// </summary>
        private System.Collections.IEnumerator RealignModelWithLiveData()
        {
            GeospatialUIManager.Instance?.UpdateStatus("Re-aligning model with live data...");

            // 1. Update alignment points with new coordinates
            // This would involve getting the latest data from LiveDataStreamer

            // 2. Clear existing anchors
            foreach (var anchor in _spawnedAnchors)
            {
                if (anchor != null)
                {
                    Destroy(anchor.gameObject);
                }
            }
            _spawnedAnchors.Clear();

            // 3. Wait for geospatial services to be ready again
            yield return new WaitUntil(() => earthManager.EarthTrackingState == TrackingState.Tracking);

            // 4. Create new anchors with updated coordinates
            CreateGeospatialAnchors();

            // 5. Wait for anchors to track
            yield return new WaitUntil(() => AreAllAnchorsTracking());

            // 6. Perform realignment
            AlignModel();

            GeospatialUIManager.Instance?.UpdateStatus("Model re-aligned with live coordinate data");
        }

        /// <summary>
        /// Public method to start the alignment process.
        /// Called by the "Align" button's OnClick event.
        /// </summary>
        public void StartAlignment()
        {
            // Start the actual alignment logic
            _alignmentStarted = true;
            Debug.Log("[GeospatialAligner] Alignment started.");
        }

        /// <summary>
        /// Private method called when alignment succeeds.
        /// Notifies the GeospatialUIManager to switch to the interaction view.
        /// </summary>
        private void OnAlignmentSuccess()
        {
            if (GeospatialUIManager.Instance != null)
            {
                
            }
        }

        /// <summary>
        /// Public method to cancel the alignment process.
        /// Called by the "Back" button's OnClick event.
        /// </summary>
        public void CancelAlignment()
        {
            // Stop any running alignment processes here if necessary
            // e.g., you might need to stop a coroutine or reset a state.

            // Reset alignment state
            _alignmentStarted = false;
            _isAligned = false;

            // Clear any spawned anchors
            foreach (var anchor in _spawnedAnchors)
            {
                if (anchor != null)
                {
                    Destroy(anchor.gameObject);
                }
            }
            _spawnedAnchors.Clear();

            Debug.Log("[GeospatialAligner] Alignment cancelled.");
        }

        /// <summary>
        /// Public method to reset the alignment system.
        /// Clears saved data, destroys instantiated model, and resets state for fresh alignment.
        /// </summary>
        public void ResetAlignment()
        {
            Debug.Log("[GeospatialAligner] Resetting alignment system...");

            // 1. Clear saved anchor IDs
            if (PlayerPrefs.HasKey(_anchorIdsKey))
            {
                PlayerPrefs.DeleteKey(_anchorIdsKey);
                PlayerPrefs.Save();
            }

            // 2. Destroy the instantiated model if it exists
            if (_instantiatedModel != null)
            {
                Destroy(_instantiatedModel);
                _instantiatedModel = null;
            }

            // 3. Destroy all spawned anchors
            foreach (var anchor in _spawnedAnchors)
            {
                if (anchor != null)
                {
                    Destroy(anchor.gameObject);
                }
            }
            _spawnedAnchors.Clear();

            // 4. Reset state variables
            _isAligned = false;
            _isSavingAnchors = false;
            _lastUpdateTime = 0f;
            _alignmentStarted = false;

            // 5. Re-enable the script if it was disabled
            enabled = true;

            Debug.Log("[GeospatialAligner] Alignment system reset. Ready for new alignment.");
        }
        #endregion
    }
}
