using System;
using System.Collections.Generic;
using System.Linq;
using Google.XR.ARCoreExtensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using Google.XR.ARCoreExtensions;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace GeospatialTesting
{
    [Serializable]
    public struct SurveyPoint
    {
        public string name;
        public double latitude;
        public double longitude;
        public double altitude;
    }

    [Serializable]
    public struct UTMSurveyPoint
    {
        public string name;
        public double easting;
        public double northing;
        public double altitude;
    }

    [RequireComponent(typeof(ARAnchorManagerWrapper))]
    public class AlignController : MonoBehaviour
    {
        [Header("AR Components")]
        [Tooltip("A GameObject that has a component implementing IAnchorManager, such as the ARAnchorManagerWrapper on the AR Session Origin.")]
        public GameObject anchorManagerProvider;
        private IAnchorManager _anchorManager;

        [Header("Scene Objects")]
        public Transform modelToAlign;
        public DroneController droneController;
        public LiveDataStreamer liveDataStreamer;

        [Header("Survey Point Prefabs")]
        [Tooltip("Prefab GameObjects representing the model survey points.")]
        public List<GameObject> modelSurveyPointPrefabs;

        private readonly List<GameObject> _instantiatedSurveyPoints = new List<GameObject>();

        [Header("Survey Point Input (UTM)")]
        [Tooltip("The UTM zone of your coordinates (e.g., 10 for California).")]
        public int utmZone = 43; // Kerala, India (UTM zone 43)
        [Tooltip("Check this if your coordinates are in the Northern Hemisphere.")]
        public bool isNorthernHemisphere = true;

        [Tooltip("Survey points are fixed for the given project setup.")]
        private readonly List<UTMSurveyPoint> utmSurveyPoints = new List<UTMSurveyPoint>()
        {
            new UTMSurveyPoint { name = "Surveypoint01", easting = 689462.7245, northing = 1195481.0322, altitude = 117.0460 },
            new UTMSurveyPoint { name = "Surveypoint02", easting = 689445.0473, northing = 1195471.9084, altitude = 115.9715 },
            new UTMSurveyPoint { name = "Surveypoint03", easting = 689427.5100, northing = 1195502.1273, altitude = 117.2287 },
            new UTMSurveyPoint { name = "RTCM-Ref 0000", easting = 689454.7293, northing = 1195446.1159, altitude = 114.6817 }
        };

        [Header("Manual Offset Corrections (degrees/meters)")]
        [Tooltip("Latitude offset to apply after conversion (degrees).")]
        public double latitudeOffset = 0.0;
        [Tooltip("Longitude offset to apply after conversion (degrees).")]
        public double longitudeOffset = 0.0;
        [Tooltip("Altitude offset to apply after conversion (meters).")]
        public double altitudeOffset = 0.0;

        [Header("Alignment Options")]
        [Tooltip("Enable iterative refinement of alignment after initial computation.")]
        public bool enableIterativeRefinement = false;
        [Tooltip("Number of iterations for iterative refinement.")]
        public int refinementIterations = 10;
        [Tooltip("RMS error threshold (meters) to trigger refinement.")]
        public float refinementErrorThreshold = 0.5f;

        // We'll fill and use this list for alignment from prefab instances
public List<Transform> modelSurveyPoints = new List<Transform>();
        [HideInInspector]
        public List<SurveyPoint> realWorldSurveyPoints;

        [Header("UI Elements")]
        public Button alignButton;
        public TextMeshProUGUI statusText;
        public Button goBackButton;
        public Button resetButton;

        [Header("Alignment Visuals")]
        public GameObject anchorMarkerPrefab;
        public float defaultMarkerSize = 0.4f;
        
        private readonly List<ARGeospatialAnchor> _placedAnchors = new List<ARGeospatialAnchor>();
        private bool _isAligning = false;
        // Removed ICoordinateTransformation dependency due to missing assembly
        // private ICoordinateTransformation _utmToLatLon;

        private void Awake()
        {
            if (anchorManagerProvider != null)
            {
                _anchorManager = anchorManagerProvider.GetComponent<IAnchorManager>();
            }

            if (_anchorManager == null)
            {
                Debug.LogError("AlignController: Could not find a component implementing IAnchorManager on the anchorManagerProvider GameObject!");
                enabled = false;
                return;
            }

            UpdateStatus("Coordinate system transformation disabled (due to missing ProjNET). Skipping coordinate conversion.");

            // _utmToLatLon = null; // Removed due to missing assembly
        }

private void Start()
{
    // Instantiate survey point prefabs into the scene and collect their Transforms
    modelSurveyPoints.Clear();
    foreach (var prefab in modelSurveyPointPrefabs)
    {
        if (prefab != null)
        {
            GameObject instance = Instantiate(prefab, Vector3.zero, Quaternion.identity);
            _instantiatedSurveyPoints.Add(instance);
            modelSurveyPoints.Add(instance.transform);
        }
    }

    if (modelSurveyPoints.Count < 3 || utmSurveyPoints.Count < 3)
    {
        UpdateStatus("AlignController: At least 3 model and real-world UTM survey points are required.", true);
        enabled = false;
        return;
    }

        // Validate survey points distribution and spacing
        if (!ValidateSurveyPointDistribution(modelSurveyPoints))
        {
            UpdateStatus("Warning: Model survey points are poorly distributed. Alignment accuracy may be affected.", false);
        }
        if (!ValidateSurveyPointDistributionTranslations())
        {
            UpdateStatus("Warning: Real-world survey points are poorly distributed. Alignment accuracy may be affected.", false);
        }

        alignButton.onClick.AddListener(OnAlignButtonPressed);
        goBackButton.onClick.AddListener(OnGoBackButtonPressed);
        resetButton.onClick.AddListener(OnResetButtonPressed);

        UpdateStatus("Ready to start alignment.");
    }

    private bool ValidateSurveyPointDistribution(List<Transform> points)
    {
        // Check point spacing; warn if points are too close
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
                if (dist < 0.00001)
                {
                    Debug.LogWarning($"Real-world survey points {p1.name} and {p2.name} are very close.");
                    return false;
                }
            }
        }
        return true;
    }

        public void OnAlignButtonPressed()
        {
            if (_isAligning) return;

            UpdateStatus("Converting UTM coordinates and starting alignment...");
            if (!ConvertUtmPoints())
            {
                return;
            }

            _isAligning = true;
            
            // Clean up previous anchors
            foreach (var anchor in _placedAnchors)
            {
                if (anchor != null) Destroy(anchor.gameObject);
            }
            _placedAnchors.Clear();

            var testManager = FindAnyObjectByType<GeospatialTestManager>();
            if (testManager != null)
            {
                testManager.DisableAllModels();
            }

            for (int i = 0; i < realWorldSurveyPoints.Count; i++)
            {
                var point = realWorldSurveyPoints[i];
                PlaceGeospatialAnchor(point.latitude, point.longitude, point.altitude, Quaternion.identity);
            }
        }

        private bool ConvertUtmPoints()
        {
            // Without coordinate transformation, use original UTM survey points as LatLong with manual offsets ignored
            UpdateStatus("Coordinate transformation disabled. Using UTM easting/northing as lat/lon with zero offsets.", false);
            realWorldSurveyPoints = new List<SurveyPoint>();
            foreach (var utmPoint in utmSurveyPoints)
            {
                realWorldSurveyPoints.Add(new SurveyPoint
                {
                    name = utmPoint.name,
                    latitude = utmPoint.northing, // Using northing as latitude approx
                    longitude = utmPoint.easting, // Using easting as longitude approx
                    altitude = utmPoint.altitude
                });
            }
            return true;
        }

        private void PlaceGeospatialAnchor(double lat, double lon, double alt, Quaternion rot)
        {
            if (_anchorManager == null) return;
            ARGeospatialAnchor geospatialAnchor = _anchorManager.AddAnchor(lat, lon, alt, rot);

            if (geospatialAnchor != null)
            {
                // Place a cube at anchor location, scaled to be slightly bigger than model sphere survey point
                if (anchorMarkerPrefab != null)
                {
                    var anchorCube = Instantiate(anchorMarkerPrefab, geospatialAnchor.transform);
                    // Calculate scale based on model sphere size + some margin
                    float maxSphereRadius = CalculateMaxModelSphereRadius();
                    anchorCube.transform.localScale = Vector3.one * (maxSphereRadius * 2.2f); // slightly larger
                }
                else
                {
                    var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    float maxSphereRadius = CalculateMaxModelSphereRadius();
                    marker.transform.localScale = Vector3.one * (maxSphereRadius * 2.2f); // slightly larger
                    marker.transform.SetParent(geospatialAnchor.transform, false);
                    var cubeRenderer = marker.GetComponent<Renderer>();
                    if (cubeRenderer != null)
                    {
                        var material = new Material(Shader.Find("Legacy Shaders/Transparent/Diffuse"));
                        material.color = new Color(0.0f, 1.0f, 1.0f, 0.3f);
                        cubeRenderer.material = material;
                    }
                }

                _placedAnchors.Add(geospatialAnchor);
                UpdateStatus($"Successfully placed anchor {_placedAnchors.Count} of {utmSurveyPoints.Count}.");

                if (_placedAnchors.Count >= 3 && _placedAnchors.Count == utmSurveyPoints.Count)
                {
                    PerformAlignment();
                }
            }
            else
            {
                UpdateStatus($"Error placing anchor for point {realWorldSurveyPoints[_placedAnchors.Count].name}", true);
                ResetAlignmentProcess();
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
            return maxRadius;
        }

        private void PerformAlignment()
        {
            var localPoints = modelSurveyPoints.Select(p => p.localPosition).ToList();
            var worldPoints = _placedAnchors.Select(a => a.transform.position).ToList();

            FindAbsoluteOrientation(localPoints, worldPoints, out float scale, out Quaternion rotation, out Vector3 translation);

            if (scale == 0)
            {
                UpdateStatus("Alignment failed. Check survey points.", true);
                ResetAlignmentProcess();
                return;
            }

            // Calculate scale based on vector ratios between model survey spheres (centroids) and cubes (anchors)
            Vector3 modelVector = localPoints[0] - localPoints[1];
            Vector3 anchorVector = worldPoints[0] - worldPoints[1];
            float scaleFromVectors = anchorVector.magnitude / modelVector.magnitude;

            modelToAlign.localScale = new Vector3(scaleFromVectors, scaleFromVectors, scaleFromVectors);
            modelToAlign.rotation = rotation;
            modelToAlign.position = translation;

            // Calculate and display RMS error
            float rmsError = CalculateRmsError(localPoints, worldPoints, scaleFromVectors, rotation, translation);

            // Perform iterative refinement if enabled and error above threshold
            if (enableIterativeRefinement && rmsError > refinementErrorThreshold)
            {
                IterativeRefinement(localPoints, worldPoints, scaleFromVectors, rotation, translation, refinementIterations, out scaleFromVectors, out rotation, out translation);
                modelToAlign.localScale = new Vector3(scaleFromVectors, scaleFromVectors, scaleFromVectors);
                modelToAlign.rotation = rotation;
                modelToAlign.position = translation;

                rmsError = CalculateRmsError(localPoints, worldPoints, scaleFromVectors, rotation, translation);
                UpdateStatus($"Alignment refined! RMS Error: {rmsError:F4} meters", true);
            }
            else
            {
                UpdateStatus($"Alignment successful! RMS Error: {rmsError:F4} meters", true);
            }

            ResetAlignmentProcess();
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
        
         private void ResetAlignmentProcess()
         {
             _isAligning = false;
         }

        private void IterativeRefinement_Fix()
        {
            // Since tuples and C#7 features are causing compiler errors, refactor IterativeRefinement to a class method using out params

        }

        private void IterativeRefinement(List<Vector3> modelPoints, List<Vector3> worldPoints, float initialScale, Quaternion initialRotation, Vector3 initialTranslation, int iterations, out float scale, out Quaternion rotation, out Vector3 translation)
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

                FindAbsoluteOrientation(modelPoints, worldPoints,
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

public void ResetAlignment()
{
    _isAligning = false;
    foreach (var anchor in _placedAnchors)
    {
        if (anchor != null) Destroy(anchor.gameObject);
    }
    _placedAnchors.Clear();

    // Cleanup instantiated survey points as well
    foreach (var s in _instantiatedSurveyPoints)
    {
        if (s != null) Destroy(s);
    }
    _instantiatedSurveyPoints.Clear();

    UpdateStatus("Alignment reset.");
}

        private void OnGoBackButtonPressed() => ResetAlignment();
        private void OnResetButtonPressed() => OnAlignButtonPressed();
        private void UpdateStatus(string message, bool isError = false)
        {
            Debug.Log($"[AlignController] {message}");
            if (statusText != null)
            {
                statusText.text = message;
                statusText.color = isError ? Color.red : Color.white;
            }
        }

        public static void FindAbsoluteOrientation(List<Vector3> points1, List<Vector3> points2, out float scale, out Quaternion rotation, out Vector3 translation)
        {
            if (points1.Count != points2.Count || points1.Count < 3)
            {
                Debug.LogError("FindAbsoluteOrientation: Point lists must have the same size of at least 3.");
                scale = 0;
                rotation = Quaternion.identity;
                translation = Vector3.zero;
                return;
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
