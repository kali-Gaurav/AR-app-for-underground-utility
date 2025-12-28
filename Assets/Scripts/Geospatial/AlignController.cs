using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Google.XR.ARCoreExtensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI; 
using UnityEngine.XR.ARFoundation;
using Unity.XR.CoreUtils;
using UnityEngine.XR.ARSubsystems;
using Unity.Mathematics;
using ProjNet.CoordinateSystems;
using ProjNet.CoordinateSystems.Transformations;
using GeoAPI.CoordinateSystems;
using GeoAPI.CoordinateSystems.Transformations;
using GeospatialTesting.Core.DI;
using GeospatialTesting.Core.Interfaces; // Explicitly added
using GeospatialTesting.Configuration; // Explicitly added
using GeospatialTesting.Devices; // Explicitly added

namespace GeospatialTesting
{
    [System.Serializable]
    public struct SurveyPoint
    {
        public string name;
        public double latitude;
        public double longitude;
        public double altitude;
        public double horizontalAccuracy; // New field
        public double verticalAccuracy;   // New field
    }

    [System.Serializable]
    public struct UTMSurveyPoint
    {
        public string name;
        public double easting;
        public double northing;
        public double altitude;
        public double horizontalAccuracy; // New field
        public double verticalAccuracy;   // New field
    }

    [System.Serializable]
    public struct GeoPose
    {
        public double latitude;
        public double longitude;
        public double altitude;
    }

    public class AlignController : MonoBehaviour, IAlignController
    {
        private IAnchorManager _anchorManager;
        private XROrigin _arSessionOrigin;
        private ARInputManager _arInputManager; // For hit testing
        private AREarthManager _arEarthManager;

        [Header("Scene Objects")]
        public Transform modelToAlign { get; set; }
        private Matrix4x4 _lastSuccessfulAlignmentTransform = Matrix4x4.identity; // Stores the local-to-world matrix of the last successful alignment
        
		public List<UTMSurveyPoint> ProvidedUtmSurveyPoints { get; set; } = new List<UTMSurveyPoint>();

        [Header("Manual Offset Corrections (degrees/meters)")]
        [Tooltip("Latitude offset to apply after conversion (degrees).")]
        public double latitudeOffset = 0.0;
        [Tooltip("Longitude offset to apply after conversion (degrees).")]
        public double longitudeOffset = 0.0;
        [Tooltip("Altitude offset to apply after conversion (meters).")]
        public double altitudeOffset = 0.0;

        // We'll fill and use this list for alignment from child components
		[HideInInspector]
		public List<Transform> modelSurveyPoints = new List<Transform>();
        [HideInInspector]
        public List<SurveyPoint> realWorldSurveyPoints;

        // Removed UI Elements fields as they are managed by GeospatialTestManager

        [Header("Alignment Visuals")]
        public GameObject anchorMarkerPrefab;
        public float defaultMarkerSize = 0.4f;

        [Header("Live Alignment Log")]
        [Tooltip("Text component to display a running log of the alignment process.")]
        public TextMeshProUGUI alignmentLogText;
        private List<string> _logMessages = new List<string>();
        
        private readonly List<ARGeospatialAnchor> _placedAnchors = new List<ARGeospatialAnchor>();
        public IReadOnlyList<ARGeospatialAnchor> PlacedAnchors => _placedAnchors;
        private bool _isProcessingAlignment = false; // Internal flag for processing
        public GeoPose InitialDeviceGeoPose { get; private set; }
        
        private Coroutine _continuousCorrectionCoroutine; // New field to hold the coroutine reference
        
        private IConfigurationService _configService;
        private IGNSSManager _gnssManager; // New private field
        private IFLX100Device _flx100Device; // New private field

        [Inject]
        public void Construct(IAnchorManager anchorManager, XROrigin arSessionOrigin, ARInputManager arInputManager, AREarthManager arEarthManager, IConfigurationService configService, IGNSSManager gnssManager, IFLX100Device flx100Device) // Modified parameter list
        {
            _anchorManager = anchorManager;
            _arSessionOrigin = arSessionOrigin;
            _arInputManager = arInputManager;
            _arEarthManager = arEarthManager;
            _configService = configService;
            _gnssManager = gnssManager;
            _flx100Device = flx100Device; // Assign the new manager
        }

        private void Awake()
        {
            if (_anchorManager == null)
            {
                Debug.LogError("AlignController: IAnchorManager dependency not injected!");
                enabled = false;
                return;
            }
            if (_arSessionOrigin == null)
            {
                Debug.LogError("AlignController: XROrigin dependency not injected!");
                enabled = false;
                return;
            }
            if (_arEarthManager == null)
            {
                Debug.LogError("AlignController: AREarthManager dependency not injected!");
                enabled = false;
                return;
            }
            if (_configService == null)
            {
                Debug.LogError("AlignController: IConfigurationService dependency not injected!");
                enabled = false;
                return;
            }
            if (_gnssManager == null)
            {
                Debug.LogError("AlignController: IGNSSManager dependency not injected!");
                enabled = false;
                return;
            }
            if (_flx100Device == null) // New null check
            {
                Debug.LogError("AlignController: IFLX100Device dependency not injected!");
                enabled = false;
                return;
            }
        }

        private void Start()
        {
            if (modelToAlign == null)
            {
                UpdateStatus("AlignController: modelToAlign is not assigned in the Inspector!", StatusType.Error);
                enabled = false;
                return;
            }

            // Initialize lists
            modelSurveyPoints.Clear();
            realWorldSurveyPoints = new List<SurveyPoint>();

            // Subscribe to GameState changes via MessageBus
            MessageBus.Subscribe<GameStateChanged>(OnGameStateChanged);

            UpdateStatus("Ready for alignment.", StatusType.Info);
        }
        
        private void OnDestroy()
        {
            MessageBus.Unsubscribe<GameStateChanged>(OnGameStateChanged);
            if (_continuousCorrectionCoroutine != null)
            {
                StopCoroutine(_continuousCorrectionCoroutine);
                _continuousCorrectionCoroutine = null;
            }
        }

        private void OnGameStateChanged(GameStateChanged message)
        {
            // Clear the log when entering alignment mode
            if (message.NewState == GameState.Alignment || message.NewState == GameState.ProcessingAlignment)
            {
                ClearLog();
            }
            
            // If the state changes away from ProcessingAlignment unexpectedly, abort.
            if (message.NewState != GameState.ProcessingAlignment && _isProcessingAlignment)
            {
                Debug.LogWarning("AlignController: Aborting alignment process due to unexpected state change.");
                _isProcessingAlignment = false;
                StopAllCoroutines(); // Stop any ongoing alignment coroutines
                CleanUpAnchors();
                UpdateStatus("Alignment process aborted.", StatusType.Warning);
            }
        }

        private void ClearLog()
        {
            _logMessages.Clear();
            if (alignmentLogText != null)
            {
                alignmentLogText.text = "";
            }
        }

        private void Log(string message)
        {
            _logMessages.Add($"[{DateTime.Now:HH:mm:ss}] {message}");
            if (_logMessages.Count > 10) // Keep the log from getting too long
            {
                _logMessages.RemoveAt(0);
            }

            if (alignmentLogText != null)
            {
                alignmentLogText.text = string.Join("\n", _logMessages);
            }
            Debug.Log($"[AlignController Log] {message}");
        }

        private async Task<bool> LoadSurveyPoints()
        {
            ProvidedUtmSurveyPoints.Clear();

            if (_configService.Settings.dataSourceMode == DataSourceMode.Live)
            {
                Log("Loading survey points from live FLX100 device.");
                if (_flx100Device == null)
                {
                    Log("ERROR: FLX100 device not initialized!");
                    UpdateStatus("FLX100 device not available for live data.", StatusType.Error);
                    return false;
                }

                if (!_flx100Device.IsConnected)
                {
                    Log("Attempting to connect to FLX100 device...");
                    if (!_flx100Device.Connect())
                    {
                        Log("ERROR: Failed to connect to FLX100 device!");
                        UpdateStatus("Failed to connect to FLX100 device.", StatusType.Error);
                        return false;
                    }
                    Log("Connected to FLX100 device.");
                }

                // In a real live scenario, this would likely be an ongoing stream.
                // For this implementation, we'll assume it provides a batch of points when queried.
                ProvidedUtmSurveyPoints.AddRange(_flx100Device.GetSurveyPoints());
                Log($"Loaded {ProvidedUtmSurveyPoints.Count} points from FLX100 device.");
            }
            else // Default to CSV loading for Mock or other modes
            {
                string filePath = Path.Combine(Application.streamingAssetsPath, _configService.Settings.surveyDataFileName);
                Log($"Loading survey points from CSV: {filePath}");

                if (!File.Exists(filePath))
                {
                    Log("ERROR: File not found!");
                    UpdateStatus($"Error: Survey data file not found at {filePath}", StatusType.Error);
                    return false;
                }

                try
                {
                    string[] lines = await File.ReadAllLinesAsync(filePath);
                    for (int i = 1; i < lines.Length; i++)
                    {
                        string line = lines[i];
                        if (string.IsNullOrWhiteSpace(line)) continue;

                        string[] values = line.Split(',');
                        // Expecting at least 4 values (name, easting, northing, altitude)
                        // Optional 2 more values for horizontalAccuracy, verticalAccuracy
                        if (values.Length >= 4)
                        {
                            var point = new UTMSurveyPoint {
                                name = values[0].Trim(),
                                easting = double.Parse(values[1].Trim()),
                                northing = double.Parse(values[2].Trim()),
                                altitude = double.Parse(values[3].Trim()),
                                horizontalAccuracy = (values.Length >= 5 && double.TryParse(values[4].Trim(), out double hAcc)) ? hAcc : -1.0,
                                verticalAccuracy = (values.Length >= 6 && double.TryParse(values[5].Trim(), out double vAcc)) ? vAcc : -1.0
                            };
                            ProvidedUtmSurveyPoints.Add(point);
                        }
                    }
                    Log($"Loaded {ProvidedUtmSurveyPoints.Count} points from CSV.");
                }
                catch (Exception e)
                {
                    Log($"ERROR reading CSV: {e.Message}");
                    UpdateStatus($"Error reading survey data file: {e.Message}", StatusType.Error);
                    return false;
                }
            }
            
            if (ProvidedUtmSurveyPoints.Count == 0)
            {
                Log("ERROR: No valid points loaded from data source.");
                UpdateStatus("No valid survey points loaded from data source.", StatusType.Error);
                return false;
            }

            realWorldSurveyPoints.Clear();
            modelSurveyPoints.Clear();

            foreach (var utmPoint in ProvidedUtmSurveyPoints)
            {
                Transform modelPointTransform = FindDeepChild(modelToAlign, utmPoint.name);
                if (modelPointTransform != null)
                {
                    modelSurveyPoints.Add(modelPointTransform);
                    realWorldSurveyPoints.Add(ConvertUtmToWgs84(utmPoint.name, utmPoint.easting, utmPoint.northing, utmPoint.altitude, utmPoint.horizontalAccuracy, utmPoint.verticalAccuracy));
                }
            }

            Log($"Matched {modelSurveyPoints.Count} points in the model.");
            if (modelSurveyPoints.Count < realWorldSurveyPoints.Count)
            {
                UpdateStatus($"Warning: Found {ProvidedUtmSurveyPoints.Count} points in data source, but only matched {modelSurveyPoints.Count} in the model.", StatusType.Warning);
            }

            return modelSurveyPoints.Count >= 3;
        }

        private SurveyPoint ConvertUtmToWgs84(string name, double easting, double northing, double height, double horizontalAccuracy, double verticalAccuracy)
        {
            var ctf = new CoordinateTransformationFactory();

            var wgs84 = GeographicCoordinateSystem.WGS84;
            var utm = ProjectedCoordinateSystem.WGS84_UTM(_configService.Settings.utmZone, true);
            var transform = ctf.CreateFromCoordinateSystems(utm, wgs84);

            double currentHeight = height; // Use a temporary variable for height

            // Apply geoid-ellipsoid conversion if necessary
            if (_configService.Settings.surveyAltitudeReference == AltitudeReference.Geoid)
            {
                // TODO: Implement geoid-to-ellipsoid conversion here.
                // This typically involves:
                // 1. Determining the geoid undulation (N) at the given lat/lon.
                // 2. ellipsoidal_height = orthometric_height (currentHeight) + geoid_undulation (N)
                // For high accuracy, N would come from an EGM96 (or similar) model.
                // This conversion is highly location-dependent.
                // Example: currentHeight += GetGeoidUndulation(toPoint[1], toPoint[0]);
                Debug.LogWarning("Geoid-to-ellipsoid conversion is needed but not yet implemented for high-accuracy. Using orthometric height as ellipsoidal.");
            }

            double[] fromPoint = { easting, northing, currentHeight }; // Use currentHeight for transformation
            double[] toPoint = transform.MathTransform.Transform(fromPoint);

            return new SurveyPoint
            {
                name = name,
                latitude = toPoint[1] + latitudeOffset,
                longitude = toPoint[0] + longitudeOffset,
                altitude = toPoint[2] + altitudeOffset,
                horizontalAccuracy = horizontalAccuracy, // Pass through accuracy
                verticalAccuracy = verticalAccuracy     // Pass through accuracy
            };
        }

        public Vector3 GeoPoseToUnityPosition(GeoPose targetGeoPose, GeoPose originGeoPose)
        {
            // Use CoordinateConverter to convert WGS84 to Unity relative position.
            // This assumes the Y-coordinate (altitude) is handled appropriately by CoordinateConverter.
            // CoordinateConverter.ConvertWgs84ToUnity will calculate X and Z based on UTM.
            // The Y (altitude) component will come directly from the targetGeoPose.altitude.
            // CoordinateConverter.ConvertWgs84ToUnity does not currently handle altitude in its calculation of Y.
            // For now, let's pass targetGeoPose.altitude as the Y component.

            Vector3 unityPosXZ = CoordinateConverter.ConvertWgs84ToUnity(
                targetGeoPose.latitude, targetGeoPose.longitude,
                originGeoPose.latitude, originGeoPose.longitude);
            
            // Adjust for altitude directly
            // This is a simplification. A more accurate approach would involve converting altitude difference
            // between the target and origin GeoPose into Unity Y units, taking into account Earth curvature locally.
            // For ARCore Anchors, ARCore handles the vertical placement based on its understanding of the world.
            // Here we are providing a raw vertical offset.
            // Let's assume the originGeoPose.altitude is our reference 0 in Unity Y space for now.
            float y = (float)(targetGeoPose.altitude - originGeoPose.altitude);

            return new Vector3(unityPosXZ.x, y, unityPosXZ.z);
        }

        // Helper to find a child transform by name, searching recursively
        private Transform FindDeepChild(Transform aParent, string aName)
        {
            Queue<Transform> queue = new Queue<Transform>();
            queue.Enqueue(aParent);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                if (c.name == aName)
                    return c;
                foreach (Transform t in c)
                    queue.Enqueue(t);
            }
            return null;
        }

        private bool ValidateSurveyPointDistribution(List<Transform> points)
        {
            if (points.Count < 3) return true;
            for (int i = 0; i < points.Count; i++)
            {
                for (int j = i + 1; j < points.Count; j++)
                {
                    if (Vector3.Distance(points[i].localPosition, points[j].localPosition) < 0.1f)
                    {
                        Debug.LogWarning($"Model survey points {i} and {j} are very close.");
                        return false;
                    }
                }
            }
            return true;
        }

        private bool ValidateSurveyPointDistributionTranslations()
        {
            if (realWorldSurveyPoints == null || realWorldSurveyPoints.Count < 3) return true;
            for (int i = 0; i < realWorldSurveyPoints.Count; i++)
            {
                for (int j = i + 1; j < realWorldSurveyPoints.Count; j++)
                {
                    var p1 = realWorldSurveyPoints[i];
                    var p2 = realWorldSurveyPoints[j];
                    var dx = p1.latitude - p2.latitude;
                    var dy = p1.longitude - p2.longitude;
                    var dist = Math.Sqrt(dx * dx + dy * dy);
                    if (dist < 0.00001) // ~1mm difference in lat/lon
                    {
                        Debug.LogWarning($"Real-world survey points {p1.name} and {p2.name} are very close.");
                        return false;
                    }
                }
            }
            return true;
        }

        public async void OnAlignButtonPressed()
        {
            if (_isProcessingAlignment)
            {
                UpdateStatus("Alignment is already in progress.", StatusType.Warning);
                return;
            }

            ClearLog();
            Log("Align pressed. Loading survey points...");
            bool success = await LoadSurveyPoints();
            if (!success)
            {
                Log("ERROR: Failed to load valid survey points.");
                UpdateStatus("Failed to load valid survey points. Alignment cannot proceed.", StatusType.Error);
                MessageBus.Publish(new GameStateChanged(GameState.Error));
                return;
            }

            if (modelSurveyPoints.Count < 3)
            {
                Log($"ERROR: Need at least 3 matching points, found {modelSurveyPoints.Count}.");
                UpdateStatus($"Not enough matching model points found ({modelSurveyPoints.Count}). Need at least 3.", StatusType.Error);
                MessageBus.Publish(new GameStateChanged(GameState.Error));
                return;
            }

            if (_arEarthManager == null)
            {
                Log("CRITICAL: AREarthManager not found.");
                UpdateStatus("Critical Error: AREarthManager not found.", StatusType.Error);
                MessageBus.Publish(new GameStateChanged(GameState.Error));
                return;
            }
            
            Log("Survey points loaded successfully. Starting alignment coroutine.");
            StartCoroutine(AlignmentProcessCoroutine());
        }

        public async void PerformAlignmentWithProvidedPoints(List<Transform> modelTransforms, List<GeoPose> realWorldGeoPoses)
        {
            if (_isProcessingAlignment)
            {
                UpdateStatus("Alignment is already in progress.", StatusType.Warning);
                return;
            }

            if (modelTransforms.Count < 3 || realWorldGeoPoses.Count < 3 || modelTransforms.Count != realWorldGeoPoses.Count)
            {
                UpdateStatus($"Cannot perform alignment: Need at least 3 matching points. Provided {modelTransforms.Count}.", StatusType.Error);
                return;
            }

            ClearLog();
            Log("Starting alignment with provided points...");
            _isProcessingAlignment = true;
            MessageBus.Publish(new GameStateChanged(GameState.ProcessingAlignment));

            CleanUpAnchors();

            Log("Waiting for ARCore Earth tracking...");

            if (_arEarthManager == null || _arEarthManager.EarthTrackingState != TrackingState.Tracking)
            {
                UpdateStatus("ARCore Earth Tracking not active. Cannot perform alignment.", StatusType.Error);
                EndAlignmentProcess(GameState.Error);
                return;
            }

            Log($"Earth Tracking is ACTIVE. Placing {realWorldGeoPoses.Count} anchors.");

            // Populate internal lists from provided data
            modelSurveyPoints.Clear();
            realWorldSurveyPoints.Clear();
            
            // This is a simplified approach. Real-world survey points are GeoPose here,
            // but PerformAlignment expects realWorldSurveyPoints to be SurveyPoint.
            // Let's create dummy SurveyPoints from GeoPose. Accuracy will be unknown (-1.0).
            for(int i = 0; i < realWorldGeoPoses.Count; i++)
            {
                modelSurveyPoints.Add(modelTransforms[i]); // Model transforms are already in Unity local space
                realWorldSurveyPoints.Add(new SurveyPoint {
                    name = modelTransforms[i].name, // Use model point name for survey point
                    latitude = realWorldGeoPoses[i].latitude,
                    longitude = realWorldGeoPoses[i].longitude,
                    altitude = realWorldGeoPoses[i].altitude,
                    horizontalAccuracy = -1.0, // Unknown accuracy from GeoPose
                    verticalAccuracy = -1.0    // Unknown accuracy from GeoPose
                });
            }


            // Place ARCore Geospatial Anchors for each realWorldGeoPose
            foreach (var geoPose in realWorldGeoPoses)
            {
                Log($"Placing anchor for Lat: {geoPose.latitude:F6}, Lon: {geoPose.longitude:F6}...");
                ARGeospatialAnchor geospatialAnchor = _anchorManager.AddAnchor(
                    geoPose.latitude, geoPose.longitude, geoPose.altitude, Quaternion.identity);

                if (geospatialAnchor != null)
                {
                    if (anchorMarkerPrefab != null)
                    {
                        Instantiate(anchorMarkerPrefab, geospatialAnchor.transform);
                    }
                    _placedAnchors.Add(geospatialAnchor);
                    Log($"-> SUCCESS: Anchor placed. ({_placedAnchors.Count}/{realWorldGeoPoses.Count})");
                    await Task.Yield(); // Allow frame to pass for anchor creation
                }
                else
                {
                    Log($"-> FATAL ERROR: Failed to create anchor for GeoPose: {geoPose.latitude}, {geoPose.longitude}, {geoPose.altitude}.");
                    UpdateStatus($"FATAL: Failed to create geospatial anchor. Aborting.", StatusType.Error);
                    EndAlignmentProcess(GameState.Error);
                    return;
                }
            }
            
            if (_placedAnchors.Count < 3)
            {
                Log($"ERROR: Only {_placedAnchors.Count} anchors placed. Need at least 3.");
                UpdateStatus($"Error: Only {_placedAnchors.Count} anchors were placed. Need at least 3 for alignment.", StatusType.Error);
                EndAlignmentProcess(GameState.Error);
                return;
            }

            Log("All anchors placed. Calculating transformation...");
            PerformAlignment(); // Use the existing PerformAlignment method

            Log("Alignment process finished.");
            UpdateStatus("Alignment calculated. Press Drop to finalize.", StatusType.Success);
            EndAlignmentProcess(GameState.Alignment);
        }

        private IEnumerator AlignmentProcessCoroutine()
        {
            _isProcessingAlignment = true;
            MessageBus.Publish(new GameStateChanged(GameState.ProcessingAlignment));
            Log("State -> ProcessingAlignment. Cleaning old anchors.");
            yield return null;

            CleanUpAnchors();

            Log("Waiting for ARCore Earth tracking...");
            yield return null;

            while (_arEarthManager.EarthTrackingState != TrackingState.Tracking)
            {
                Log($"Earth Tracking State: {_arEarthManager.EarthTrackingState}");
                yield return new WaitForSeconds(1.0f);
            }

            Log($"Earth Tracking is ACTIVE. Placing {realWorldSurveyPoints.Count} anchors.");
            yield return null;

            foreach (var point in realWorldSurveyPoints)
            {
                Log($"Placing anchor for '{point.name}'...");
                ARGeospatialAnchor geospatialAnchor = _anchorManager.AddAnchor(point.latitude, point.longitude, point.altitude, Quaternion.identity);

                if (geospatialAnchor != null)
                {
                    if (anchorMarkerPrefab != null)
                    {
                        Instantiate(anchorMarkerPrefab, geospatialAnchor.transform);
                    }
                    _placedAnchors.Add(geospatialAnchor);
                    Log($"-> SUCCESS: Anchor '{point.name}' placed. ({_placedAnchors.Count}/{realWorldSurveyPoints.Count})");
                    yield return new WaitForSeconds(0.1f); 
                }
                else
                {
                    Log($"-> FATAL ERROR: Failed to create anchor for '{point.name}'.");
                    UpdateStatus($"FATAL: Failed to create geospatial anchor for '{point.name}'. Aborting.", StatusType.Error);
                    EndAlignmentProcess(GameState.Error);
                    yield break; 
                }
            }

            if (_placedAnchors.Count < 3)
            {
                Log($"ERROR: Only {_placedAnchors.Count} anchors placed. Need at least 3.");
                UpdateStatus($"Error: Only {_placedAnchors.Count} anchors were placed. Need at least 3 for alignment.", StatusType.Error);
                EndAlignmentProcess(GameState.Error);
                yield break;
            }

            Log("All anchors placed. Calculating transformation...");
            yield return null; 

            PerformAlignment(); 
            
            // After initial alignment, apply GNSS correction if available
            ApplyGNSSCorrection(); // Call the new method here

            Log("Alignment process finished.");
            UpdateStatus("Alignment calculated. Press Drop to finalize.", StatusType.Success);
            EndAlignmentProcess(GameState.Alignment);
        }
        
        private void PerformAlignment()
        {
            Log("Performing SVD Alignment calculation...");
            
            // --- Enhanced Logging: Initial Device Pose and GNSS Accuracy ---
            if (_gnssManager != null && _gnssManager.IsGNSSDataAvailable)
            {
                GeoPose currentGnssPose = _gnssManager.GetLatestGeoPose();
                Log($"GNSS Initial Device GeoPose: Lat={currentGnssPose.latitude:F7}, Lon={currentGnssPose.longitude:F7}, Alt={currentGnssPose.altitude:F3}m");
                Log($"GNSS Accuracy (H/V): {_gnssManager.GetHorizontalAccuracy():F3}m / {_gnssManager.GetVerticalAccuracy():F3}m");
            }
            else
            {
                Log("GNSS data not available for initial device pose logging.");
            }
            if (_arEarthManager.EarthTrackingState == TrackingState.Tracking)
            {
                var cameraGeoPose = _arEarthManager.CameraGeospatialPose;
                Log($"ARCore Initial Camera GeoPose: Lat={cameraGeoPose.Latitude:F7}, Lon={cameraGeoPose.Longitude:F7}, Alt={cameraGeoPose.Altitude:F3}m");
                Log($"ARCore Accuracy (H/V): {cameraGeoPose.HorizontalAccuracy:F3}m / {cameraGeoPose.VerticalAccuracy:F3}m");
            } else {
                 Log("ARCore Earth tracking not active for initial camera pose logging.");
            }
            // ----------------------------------------------------------------

            var localPoints = modelSurveyPoints.Select(p => p.localPosition).ToList();
            var worldPoints = _placedAnchors.Select(a => a.transform.position).ToList();
            Log($"-> Using {localPoints.Count} local points and {worldPoints.Count} world points.");

            FindAbsoluteOrientation(localPoints, worldPoints, realWorldSurveyPoints, out float calculatedScale, out Quaternion rotation, out Vector3 translation);

            if (calculatedScale == 0)
            {
                Log("SVD calculation failed. Points may be collinear.");
                UpdateStatus("Alignment calculation failed. Check survey points.", StatusType.Error);
                return;
            }
            
            Log($"SVD Calculated -> Scale: {calculatedScale:F4}");
            Log($"-> Rotation(Euler): {rotation.eulerAngles}");
            Log($"-> Translation: {translation}");

            Log("Applying transformation to model...");
            modelToAlign.localScale = new Vector3(calculatedScale, calculatedScale, calculatedScale);
            modelToAlign.rotation = rotation;
            modelToAlign.position = translation;

            _lastSuccessfulAlignmentTransform = modelToAlign.localToWorldMatrix;

            if (Input.location.status == LocationServiceStatus.Running)
            {
                InitialDeviceGeoPose = new GeoPose { latitude = Input.location.lastData.latitude, longitude = Input.location.lastData.longitude, altitude = Input.location.lastData.altitude };
                Log("Captured initial device GeoPose.");
            }
            else
            {
                Log("Warning: Location service not running.");
            }

            float rmsError = CalculateRmsError(localPoints, worldPoints, calculatedScale, rotation, translation);
            Log($"Initial RMS Error: {rmsError:F4} meters");
            UpdateStatus($"Initial alignment complete. RMS Error: {rmsError:F4} meters", StatusType.Info);

            if (_configService.Settings.enableIterativeRefinement && rmsError > _configService.Settings.refinementErrorThreshold)
            {
                Log("RMS error > threshold. Starting refinement...");
                IterativeRefinement(localPoints, worldPoints, realWorldSurveyPoints, calculatedScale, rotation, translation, _configService.Settings.refinementIterations, out calculatedScale, out rotation, out translation);
                
                modelToAlign.localScale = new Vector3(calculatedScale, calculatedScale, calculatedScale);
                modelToAlign.rotation = rotation;
                modelToAlign.position = translation;

                rmsError = CalculateRmsError(localPoints, worldPoints, calculatedScale, rotation, translation);
                Log($"Refinement complete! Final RMS: {rmsError:F4}m");
                UpdateStatus($"Refinement complete! Final RMS Error: {rmsError:F4}m", StatusType.Success);
            }
        }

        // Add this private method to the AlignController class
        private void ApplyGNSSCorrection()
        {
            if (_gnssManager == null || !_gnssManager.IsGNSSDataAvailable)
            {
                // No high-accuracy GNSS data available or manager not set up.
                return;
            }

            if (_arEarthManager == null || _arEarthManager.EarthTrackingState != TrackingState.Tracking)
            {
                // ARCore Earth tracking not active, cannot get a reliable device pose.
                return;
            }

            // Get high-accuracy GNSS pose
            GeoPose gnssPose = _gnssManager.GetLatestGeoPose();
            double gnssHAcc = _gnssManager.GetHorizontalAccuracy();
            double gnssVAcc = _gnssManager.GetVerticalAccuracy();
            
            // Get current device pose from ARCore
            var cameraGeospatialPose = _arEarthManager.CameraGeospatialPose;

            // --- Enhanced Logging: Pre-correction State ---
            Vector3 preCorrectionPosition = modelToAlign.position;
            Log($"Applying GNSS Correction - Pre-Correction Model Pos: {preCorrectionPosition}");
            Log($"GNSS Data used for correction: Lat={gnssPose.latitude:F7}, Lon={gnssPose.longitude:F7}, Alt={gnssPose.altitude:F3}m (HAcc:{gnssHAcc:F3}m, VAcc:{gnssVAcc:F3}m)");
            Log($"ARCore Camera GeoPose: Lat={cameraGeospatialPose.Latitude:F7}, Lon={cameraGeospatialPose.Longitude:F7}, Alt={cameraGeospatialPose.Altitude:F3}m (HAcc:{cameraGeospatialPose.HorizontalAccuracy:F3}m, VAcc:{cameraGeospatialPose.VerticalAccuracy:F3}m)");
            // ------------------------------------------------

            // To convert GeoPose to Unity position, we can create a temporary ARGeospatialAnchor
            // and get its world position.
            // Create a temporary anchor at the GNSS pose
            ARGeospatialAnchor gnssTempAnchor = _anchorManager.AddAnchor(
                gnssPose.latitude,
                gnssPose.longitude,
                gnssPose.altitude,
                Quaternion.identity 
            );

            // Create a temporary anchor at the ARCore camera pose
            ARGeospatialAnchor arcoreTempAnchor = _anchorManager.AddAnchor(
                cameraGeospatialPose.Latitude,
                cameraGeospatialPose.Longitude,
                cameraGeospatialPose.Altitude,
                Quaternion.identity
            );

            if (gnssTempAnchor == null || arcoreTempAnchor == null)
            {
                Debug.LogWarning("Failed to create temporary anchors for GNSS correction calculation.");
                if (gnssTempAnchor != null) Destroy(gnssTempAnchor.gameObject);
                if (arcoreTempAnchor != null) Destroy(arcoreTempAnchor.gameObject);
                return;
            }

            Vector3 gnssWorldPosition = gnssTempAnchor.transform.position;
            Vector3 arcoreWorldPosition = arcoreTempAnchor.transform.position;

            // Calculate the positional difference (GNSS - ARCore) in world space
            Vector3 correctionVector = gnssWorldPosition - arcoreWorldPosition;

            // Destroy temporary anchors
            Destroy(gnssTempAnchor.gameObject);
            Destroy(arcoreTempAnchor.gameObject);
            
            // Apply correction to the model
            // This applies an instantaneous correction. A smoother approach might involve lerping.
            modelToAlign.position += correctionVector;

            // --- Enhanced Logging: Post-correction State ---
            Vector3 postCorrectionPosition = modelToAlign.position;
            Log($"Applied GNSS correction: {correctionVector.magnitude:F3}m. New Model Pos: {postCorrectionPosition}");
            // ------------------------------------------------
        }

        // New Coroutine for continuous correction
        private IEnumerator ContinuousCorrectionCoroutine()
        {
            while (true)
            {
                if (_configService.Settings.continuousCorrectionInterval > 0)
                {
                    yield return new WaitForSeconds(_configService.Settings.continuousCorrectionInterval);
                    Log("Applying continuous GNSS correction...");
                    ApplyGNSSCorrection();
                }
                else
                {
                    yield return null; // Wait for next frame if interval is 0 or less
                }
            }
        }
        
        private float CalculateRmsError(List<Vector3> modelPoints, List<Vector3> worldPoints, float scale, Quaternion rotation, Vector3 translation)
        {
            if (modelPoints.Count != worldPoints.Count || modelPoints.Count == 0) return -1f;
            
            float sumSquaredDistance = 0f;
            for (int i = 0; i < modelPoints.Count; i++)
            {
                Vector3 transformedPoint = scale * (rotation * modelPoints[i]) + translation;
                sumSquaredDistance += (worldPoints[i] - transformedPoint).sqrMagnitude;
            }
            return Mathf.Sqrt(sumSquaredDistance / modelPoints.Count);
        }
        
        private void CleanUpAnchors()
        {
             foreach (var anchor in _placedAnchors)
            {
                if (anchor != null) Destroy(anchor.gameObject);
            }
            _placedAnchors.Clear();
        }

        public void EndAlignmentProcess(GameState nextState)
        {
            _isProcessingAlignment = false;
            CleanUpAnchors(); // Always clean up anchors
            MessageBus.Publish(new GameStateChanged(nextState)); // Transition to the next state

            if (nextState == GameState.Alignment) // Assuming GameState.Alignment means alignment is successfully established
            {
                if (_continuousCorrectionCoroutine != null)
                {
                    StopCoroutine(_continuousCorrectionCoroutine); // Ensure no old coroutine is running
                }
                _continuousCorrectionCoroutine = StartCoroutine(ContinuousCorrectionCoroutine());
                Log("Started continuous GNSS correction.");
            }
            else
            {
                if (_continuousCorrectionCoroutine != null)
                {
                    StopCoroutine(_continuousCorrectionCoroutine);
                    _continuousCorrectionCoroutine = null;
                    Log("Stopped continuous GNSS correction.");
                }
            }
        }

        private void IterativeRefinement(List<Vector3> modelPoints, List<Vector3> worldPoints, List<SurveyPoint> realWorldSurveyPoints, float initialScale, Quaternion initialRotation, Vector3 initialTranslation, int iterations, out float scale, out Quaternion rotation, out Vector3 translation)
        {
            scale = initialScale;
            rotation = initialRotation;
            translation = initialTranslation;

            for (int i = 0; i < iterations; i++)
            {
                var transformedPoints = new List<Vector3>();
                foreach (var p in modelPoints)
                {
                    transformedPoints.Add(scale * (rotation * p) + translation);
                }

                FindAbsoluteOrientation(modelPoints, worldPoints, realWorldSurveyPoints,
                    out float newScale, out Quaternion newRotation, out Vector3 newTranslation);

                // Update parameters; break if change is minimal
                float scaleDelta = Mathf.Abs(newScale - scale);
                float angleDelta = Quaternion.Angle(newRotation, rotation);
                float translationDelta = Vector3.Distance(newTranslation, translation);

                scale = newScale;
                rotation = newRotation;
                translation = newTranslation;

                if (scaleDelta < 0.0001f && angleDelta < 0.01f && translationDelta < 0.001f)
                {
                    break;
                }
            }
        }

        public void OnGoBackButtonPressed()
        {
            if (_isProcessingAlignment)
            {
                StopAllCoroutines();
            }
            if (_continuousCorrectionCoroutine != null) // Stop correction when going back
            {
                StopCoroutine(_continuousCorrectionCoroutine);
                _continuousCorrectionCoroutine = null;
                Log("Stopped continuous GNSS correction due to GoBack.");
            }
            EndAlignmentProcess(GameState.Testing); // Exit alignment mode to model placement
            UpdateStatus("Exited Alignment Mode.", StatusType.Info);
        }

        public void OnResetButtonPressed() // This button now restarts the alignment process from scratch
        {
            if (_continuousCorrectionCoroutine != null) // Stop correction when resetting
            {
                StopCoroutine(_continuousCorrectionCoroutine);
                _continuousCorrectionCoroutine = null;
                Log("Stopped continuous GNSS correction due to Reset.");
            }
            UpdateStatus("Restarting alignment process due to inaccurate placement.", StatusType.Warning);
            StartCoroutine(AlignmentProcessCoroutine()); // Re-run alignment process
        }

        public void OnDropButtonPressed()
        {
            if (_lastSuccessfulAlignmentTransform == Matrix4x4.identity) // Check if alignment was successful
            {
                UpdateStatus("No successful alignment to drop. Perform alignment first.", StatusType.Error);
                return;
            }
            // Apply the last successful transform to the model.
            // This essentially "fixes" the model's current position/rotation based on the last calculated accurate alignment.
            modelToAlign.SetPositionAndRotation(_lastSuccessfulAlignmentTransform.GetColumn(3), _lastSuccessfulAlignmentTransform.rotation);
            modelToAlign.localScale = _lastSuccessfulAlignmentTransform.lossyScale;

            UpdateStatus("Model 'dropped' to its last accurate alignment coordinates.", StatusType.Success);
            EndAlignmentProcess(GameState.Testing); // After dropping, user returns to testing mode
        }

        private void UpdateStatus(string message, StatusType type)
        {
            if (GeospatialUIManager.Instance != null)
            {
                GeospatialUIManager.Instance.UpdateStatus(message, type);
            }
            else
            {
                Debug.Log($"[AlignController] Status ({type}): {message}");
            }
        }

        // Helper method to calculate the max radius of model survey spheres for scale calculation
        private float CalculateMaxModelSphereRadius()
        {
            float maxRadius = 0f;
            foreach (var surveyPoint in modelSurveyPoints)
            {
                var sphereCollider = surveyPoint.GetComponent<SphereCollider>();
                if (sphereCollider != null)
                {
                    if (sphereCollider.radius > maxRadius)
                    {
                        maxRadius = sphereCollider.radius;
                    }
                }
                else
                {
                    // If no SphereCollider found, estimate radius from bounding sphere approx
                    var renderer = surveyPoint.GetComponent<Renderer>();
                    if (renderer != null)
                    {
                        float radius = renderer.bounds.extents.magnitude;
                        if (radius > maxRadius)
                        {
                            maxRadius = radius;
                        }
                    }
                }
            }
            return maxRadius > 0 ? maxRadius : defaultMarkerSize; // Return default if no spheres found
        }
        public static void FindAbsoluteOrientation(List<Vector3> points1, List<Vector3> points2, List<SurveyPoint> realWorldSurveyPoints, out float scale, out Quaternion rotation, out Vector3 translation)
        {
            if (points1.Count != points2.Count || points1.Count < 3)
            {
                Debug.LogError("FindAbsoluteOrientation: Point lists must have the same size of at least 3.");
                scale = 0;
                rotation = Quaternion.identity;
                translation = Vector3.zero;
                return;
            }
            // Ensure realWorldSurveyPoints count matches for meaningful comparison
            if (realWorldSurveyPoints.Count != points1.Count)
            {
                Debug.LogWarning("FindAbsoluteOrientation: realWorldSurveyPoints count does not match model/world points. Accuracy logging might be inaccurate.");
            }

            // Log accuracy for each point and check for significant variations
            double totalHorizontalAccuracy = 0;
            double totalVerticalAccuracy = 0;
            int validAccuracyPoints = 0;

            for (int i = 0; i < realWorldSurveyPoints.Count; i++)
            {
                var point = realWorldSurveyPoints[i];
                if (point.horizontalAccuracy > 0 && point.verticalAccuracy > 0)
                {
                    Debug.Log($"Point '{point.name}' - HAcc: {point.horizontalAccuracy:F3}m, VAcc: {point.verticalAccuracy:F3}m");
                    totalHorizontalAccuracy += point.horizontalAccuracy;
                    totalVerticalAccuracy += point.verticalAccuracy;
                    validAccuracyPoints++;
                }
                else
                {
                    Debug.Log($"Point '{point.name}' - Accuracy data unavailable.");
                }
            }

            if (validAccuracyPoints > 1)
            {
                double avgHAcc = totalHorizontalAccuracy / validAccuracyPoints;
                double avgVAcc = totalVerticalAccuracy / validAccuracyPoints;

                Debug.Log($"Average Horizontal Accuracy: {avgHAcc:F3}m, Average Vertical Accuracy: {avgVAcc:F3}m");

                // Check for significant variation (e.g., if one point is much less accurate than others)
                foreach (var point in realWorldSurveyPoints)
                {
                    if (point.horizontalAccuracy > 0 && point.verticalAccuracy > 0)
                    {
                        if (point.horizontalAccuracy > avgHAcc * 2 || point.verticalAccuracy > avgVAcc * 2) // Simple threshold
                        {
                            Debug.LogWarning($"Point '{point.name}' has significantly lower accuracy than average (HAcc: {point.horizontalAccuracy:F3}m, VAcc: {point.verticalAccuracy:F3}m). This might affect alignment quality.");
                        }
                    }
                }
            }
            else if (validAccuracyPoints == 1)
            {
                Debug.LogWarning("Only one point with accuracy data available. Cannot assess accuracy variation.");
            }
            else
            {
                Debug.LogWarning("No accuracy data available for survey points. Cannot assess accuracy variation.");
            }

            if (ArePointsCollinear(points1) || ArePointsCollinear(points2))
            {
                Debug.LogError("Alignment failed: Survey points cannot be in a straight line.");
                scale = 0;
                rotation = Quaternion.identity;
                translation = Vector3.zero;
                return;
            }

            var centroid1 = Vector3.zero;
            var centroid2 = Vector3.zero;
            for (int i = 0; i < points1.Count; i++)
            {
                centroid1 += points1[i];
                centroid2 += points2[i];
            }
            centroid1 /= points1.Count;
            centroid2 /= points2.Count;

            var centeredPoints1 = new List<Vector3>();
            var centeredPoints2 = new List<Vector3>();
            float sumSqMag1 = 0.0f;
            float sumSqMag2 = 0.0f;

            for (int i = 0; i < points1.Count; i++)
            {
                var p1 = points1[i] - centroid1;
                var p2 = points2[i] - centroid2;
                centeredPoints1.Add(p1);
                centeredPoints2.Add(p2);
                sumSqMag1 += p1.sqrMagnitude;
                sumSqMag2 += p2.sqrMagnitude;
            }
            
            if (sumSqMag1 < 0.0001f)
            {
                Debug.LogError("Alignment failed: Model survey points are too close together.");
                scale = 0;
                rotation = Quaternion.identity;
                translation = Vector3.zero;
                return;
            }
            scale = Mathf.Sqrt(sumSqMag2 / sumSqMag1);

            var covarianceMatrix = new float3x3();
            for (int i = 0; i < centeredPoints1.Count; i++)
            {
                var p1 = (float3)centeredPoints1[i];
                var p2 = (float3)centeredPoints2[i];
                covarianceMatrix.c0 += p1 * p2.x;
                covarianceMatrix.c1 += p1 * p2.y;
                covarianceMatrix.c2 += p1 * p2.z;
            }
            
            Svd(covarianceMatrix, out float3x3 u, out float3 s, out float3x3 v);

            var rotationMatrix = math.mul(v, math.transpose(u));

            if (math.determinant(rotationMatrix) < 0)
            {
                v.c2 *= -1;
                rotationMatrix = math.mul(v, math.transpose(u));
            }
            quaternion q = new quaternion(rotationMatrix);
            rotation = q;

            translation = centroid2 - scale * (rotation * centroid1);
        }
        
        private static bool ArePointsCollinear(List<Vector3> points)
        {
            if (points.Count < 3) return true;
            Vector3 p1 = points[0];
            Vector3 p2 = points[1];
            Vector3 p3 = points[2];
            float area = Vector3.Cross(p2 - p1, p3 - p1).magnitude;
            return area < 0.0001f;
        }

        private static void Svd(float3x3 a, out float3x3 u, out float3 s, out float3x3 v)
        {
            u = float3x3.identity; v = float3x3.identity; s = float3.zero;
            float[] g = new float[3];
            float[] w = new float[3];
            float anorm = 0, c = 0, f = 0, h = 0, scale = 0, x = 0, y = 0, z = 0;
            for (int i = 0; i < 3; i++)
            {
                g[i] = 0;
                scale = 0;
                for (int k = 0; k < 3; k++) scale += math.abs(a[i][k]);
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
                        for (int k = 0; k < 3; k++) f += a[i][k] * a[j][k];
                        f /= h;
                        for (int k = 0; k < 3; k++) a[j][k] += f * a[i][k];
                    }
                    for (int k = 0; k < 3; k++) a[i][k] *= scale;
                }
            }
            for (int i = 0; i < 3; i++) w[i] = g[i];
            for (int i = 2; i >= 0; i--)
            {
                if (g[i] != 0)
                {
                    for (int j = i + 1; j < 3; j++)
                    {
                        float sum = 0;
                        for (int k = i; k < 3; k++) sum += a[k][i] * a[k][j];
                        sum /= (a[i][i] * g[i]);
                        for (int k = i; k < 3; k++) a[k][j] += sum * a[k][i];
                    }
                    for (int j = i; j < 3; j++) a[j][i] /= g[i];
                } else
                {
                    for (int j = i; j < 3; j++) a[j][i] = 0;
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
                        if (math.abs(g[l]) + anorm == anorm) { flag = false; break; }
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
                                    y = v[j][nm];
                                    z = v[j][i];
                                    v[j][nm] = y * c + z * s_val;
                                    v[j][i] = z * c - y * s_val;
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
                                for (int j = 0; j < 3; j++) v[j][k] = -v[j][k];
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
                            y *= c;
                            z = math.sqrt(f * f + h * h);
                            w[i] = z;
                            c = f / z;
                            s_val2 = h / z;
                            f = x * c + g[j] * s_val2;
                            g[j] = g[j] * c - x * s_val2;
                            h = y * s_val2;
                            y *= c;
                            for (int nm2 = 0; nm2 < 3; nm2++)
                            {
                                x = u[nm2][j];
                                z = u[nm2][i];
                                u[nm2][j] = x * c + z * s_val2;
                                u[nm2][i] = z * c - x * s_val2;
                            }
                            z = math.sqrt(f * f + h * h);
                            w[j] = z;
                            if (z != 0) { c = f / z; s_val2 = h / z; }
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
        }
    }
}


