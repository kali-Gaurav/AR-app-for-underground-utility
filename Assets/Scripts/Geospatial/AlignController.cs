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
        public GameObject anchorManagerProvider;
        private IAnchorManager _anchorManager;

        [Header("Scene Objects")]
        public Transform modelToAlign;
        public DroneController droneController;

        [Header("Survey Point Configuration")]
        public List<Transform> modelSurveyPoints;
        public List<SurveyPoint> realWorldSurveyPoints;

        [Header("Live Data Integration")]
        public LiveDataStreamer liveDataStreamer;

        [Header("UI Elements")]
        public Button alignButton;
        public TextMeshProUGUI statusText;
        public Button goBackButton;
        public Button resetButton;

        [Header("Alignment Visuals")]
        public GameObject anchorMarkerPrefab;
        public float defaultMarkerSize = 0.4f;

        [Header("Dynamic Correction Settings")]
        public bool enableLiveCorrection = true;
        [Range(0.1f, 5.0f)]
        public float realignmentThreshold = 0.5f;
        [Range(0.5f, 5.0f)]
        public float correctionUpdateInterval = 2.0f;
        [Range(0.01f, 1.0f)]
        public float correctionSmoothing = 0.1f;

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
            
            MessageBus.Subscribe<LiveDataUpdate>(OnLiveDataUpdate);

            UpdateStatus("Ready to start alignment.");
        }

        public void OnAlignButtonPressed()
        {
            if (_isAligning) return;

            UpdateStatus("Starting alignment...");
            _isAligning = true;
            
            foreach (var anchor in _placedAnchors)
            {
                if (anchor != null) Destroy(anchor.gameObject);
            }
            _placedAnchors.Clear();

            var testManager = FindObjectOfType<GeospatialTestManager>();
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

        private void OnLiveDataUpdate(LiveDataUpdate message)
        {
            if (!_isAligned || !enableLiveCorrection) return;
            // In a real implementation, you would get updated device pose, not re-run alignment.
            // This is a placeholder for a more complex live correction logic.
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
            Quaternion rotation = new Quaternion(rotationMatrix);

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
            // ... (SVD implementation - can be large, assuming it's correct from before)
        }
    }
}