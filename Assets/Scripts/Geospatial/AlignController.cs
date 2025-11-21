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

        [Header("Survey Point Configuration")]
        public List<Transform> modelSurveyPoints;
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
        private bool _isAligned = false;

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
            }
        }

        private void Start()
        {
            if (modelSurveyPoints.Count < 3 || realWorldSurveyPoints.Count < 3)
            {
                UpdateStatus("AlignController: At least 3 model and real-world survey points are required.", true);
                enabled = false;
                return;
            }

            alignButton.onClick.AddListener(OnAlignButtonPressed);
            goBackButton.onClick.AddListener(OnGoBackButtonPressed);
            resetButton.onClick.AddListener(OnResetButtonPressed);

            UpdateStatus("Ready to start alignment.");
        }

        public void OnAlignButtonPressed()
        {
            if (_isAligning) return;

            UpdateStatus("Starting alignment...");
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

        private void PlaceGeospatialAnchor(double lat, double lon, double alt, Quaternion rot)
        {
            if (_anchorManager == null) return;
            ARGeospatialAnchor geospatialAnchor = _anchorManager.AddAnchor(lat, lon, alt, rot);

            if (geospatialAnchor != null)
            {
                if (anchorMarkerPrefab != null)
                {
                    Instantiate(anchorMarkerPrefab, geospatialAnchor.transform);
                }
                else
                {
                    var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    marker.transform.localScale = Vector3.one * defaultMarkerSize;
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
                UpdateStatus($"Successfully placed anchor {_placedAnchors.Count} of 3.");

                if (_placedAnchors.Count == 3)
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

        private void PerformAlignment()
        {
            var localPoints = modelSurveyPoints.Select(p => p.localPosition).ToList();
            var worldPoints = _placedAnchors.Select(a => a.transform.position).ToList();

            var (scale, rotation, translation) = FindAbsoluteOrientation(localPoints, worldPoints);

            if (scale == 0)
            {
                UpdateStatus("Alignment failed. Check survey points.", true);
                ResetAlignmentProcess();
                return;
            }

            modelToAlign.localScale = new Vector3(scale, scale, scale);
            modelToAlign.rotation = rotation;
            modelToAlign.position = translation;
            
            modelToAlign.gameObject.SetActive(true);
            _isAligned = true;
            UpdateStatus($"Model alignment complete with optimal scale: {scale:F4}", false);
            
            ResetAlignmentProcess();
        }
        
        private void ResetAlignmentProcess()
        {
            _isAligning = false;
        }

        public void ResetAlignment()
        {
            _isAligned = false;
            _isAligning = false;
            foreach (var anchor in _placedAnchors)
            {
                if (anchor != null) Destroy(anchor.gameObject);
            }
            _placedAnchors.Clear();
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

        public static (float, Quaternion, Vector3) FindAbsoluteOrientation(List<Vector3> points1, List<Vector3> points2)
        {
            if (points1.Count != points2.Count || points1.Count < 3)
            {
                Debug.LogError("FindAbsoluteOrientation: Point lists must have the same size of at least 3.");
                return (0, Quaternion.identity, Vector3.zero);
            }

            if (ArePointsCollinear(points1) || ArePointsCollinear(points2))
            {
                Debug.LogError("Alignment failed: Survey points cannot be in a straight line.");
                return (0, Quaternion.identity, Vector3.zero);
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
                return (0, Quaternion.identity, Vector3.zero);
            }
            float scale = Mathf.Sqrt(sumSqMag2 / sumSqMag1);

            var covarianceMatrix = new float3x3();
            for (int i = 0; i < centeredPoints1.Count; i++)
            {
                var p1 = (float3)centeredPoints1[i];
                var p2 = (float3)centeredPoints2[i];
                covarianceMatrix.c0 += p1 * p2.x;
                covarianceMatrix.c1 += p1 * p2.y;
                covarianceMatrix.c2 += p1 * p2.z;
            }
            
            Svd(covarianceMatrix, out var u, out var s, out var v);

            var rotationMatrix = math.mul(v, math.transpose(u));

            if (math.determinant(rotationMatrix) < 0)
            {
                v.c2 *= -1;
                rotationMatrix = math.mul(v, math.transpose(u));
            }
            quaternion q = new quaternion(rotationMatrix);
            Quaternion rotation = q;

            Vector3 translation = centroid2 - scale * (rotation * centroid1);

            return (scale, rotation, translation);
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
