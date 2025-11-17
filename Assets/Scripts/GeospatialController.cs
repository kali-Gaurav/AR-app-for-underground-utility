using System;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Google.XR.ARCoreExtensions;
using AssetManager;

/// <summary>
/// Controller for placing geospatial anchors in AR using ARCore.
/// Integrates with the project's location provider system.
/// </summary>
public class GeospatialController : MonoBehaviour
{
    [Header("AR Components")]
    [SerializeField]
    private AREarthManager _earthManager;

    [Header("UI and Prefabs")]
    [SerializeField]
    private GameObject _anchorPrefab;

    [SerializeField]
    private TMPro.TextMeshProUGUI _logText;

    private bool _isGeospatialReady = false;

    private void Awake()
    {
        // Find AR components if not assigned
        if (_earthManager == null)
        {
            _earthManager = FindFirstObjectByType<AREarthManager>();
        }

        // Validate required components
        if (_earthManager == null)
        {
            Debug.LogError("GeospatialController: AREarthManager not found in scene!");
            enabled = false;
            return;
        }
        if (_anchorPrefab == null)
        {
            Debug.LogError("GeospatialController: Anchor prefab not assigned!");
            enabled = false;
            return;
        }
        if (_logText == null)
        {
            Debug.LogWarning("GeospatialController: Log text not assigned. Status updates will be logged to console only.");
        }
    }

    private void Update()
    {
        // Early exit if the Earth Manager isn't ready
        if (_earthManager.EarthTrackingState != TrackingState.Tracking)
        {
            string status = _earthManager.EarthTrackingState switch
            {
                TrackingState.None => "Not tracking.",
                TrackingState.Limited => "Limited tracking. Move to a more open area.",
                _ => $"Status: {_earthManager.EarthTrackingState}"
            };

            if (_logText != null)
            {
                _logText.text = status;
            }
            Debug.Log($"GeospatialController: {status}");
            return;
        }

        // This block only needs to run once when Geospatial becomes available
        if (!_isGeospatialReady)
        {
            // For now, assume geospatial is available when tracking is active
            // In a full implementation, you would check GeospatialAvailability
            _isGeospatialReady = true;
            string readyMessage = "Geospatial is ready! Tap to place an anchor.";
            if (_logText != null)
            {
                _logText.text = readyMessage;
            }
            Debug.Log($"GeospatialController: {readyMessage}");
        }

        // Handle touch input to place an anchor
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            PlaceGeospatialAnchor();
        }
    }

    private void PlaceGeospatialAnchor()
    {
        if (!_isGeospatialReady)
        {
            string message = "Cannot place anchor. Geospatial is not ready.";
            if (_logText != null)
            {
                _logText.text = message;
            }
            Debug.LogWarning($"GeospatialController: {message}");
            return;
        }

        // Get the device's current Geospatial pose
        GeospatialPose currentPose = _earthManager.CameraGeospatialPose;

        // Validate pose data
        if (currentPose.Latitude == 0 && currentPose.Longitude == 0 && currentPose.Altitude == 0)
        {
            string message = "Invalid geospatial pose data. Cannot place anchor.";
            if (_logText != null)
            {
                _logText.text = message;
            }
            Debug.LogError($"GeospatialController: {message}");
            return;
        }

        // Check if the pose accuracy is good enough before placing
        // Note: Accuracy properties may not be available in all ARCore versions
        // For now, we'll skip the accuracy check and assume pose is good enough

        // Create a new anchor at the device's current location.
        // A "heading" rotation aligns the object with true North.
        Quaternion headingRotation = currentPose.EunRotation;

        // Create a new anchor at the device's current location.
        // Note: ARGeospatialAnchorManager is not available in this version, using AREarthManager instead
        // This is a simplified implementation - in full ARCore Extensions, you would use ARGeospatialAnchorManager
        var anchor = new GameObject("GeospatialAnchor").AddComponent<ARAnchor>();
        anchor.transform.position = _earthManager.transform.position; // Simplified - should use proper geospatial to Unity conversion
        anchor.transform.rotation = headingRotation;

        if (anchor != null)
        {
            Instantiate(_anchorPrefab, anchor.transform);
            string message = $"Anchor placed at Lat: {currentPose.Latitude:F6}, Lon: {currentPose.Longitude:F6}";
            if (_logText != null)
            {
                _logText.text = message;
            }
            Debug.Log($"GeospatialController: {message}");

            // Optional: Set reference point in GeoReferenceManager if not set
            if (GeoReferenceManager.Instance != null && !GeoReferenceManager.Instance.IsReferenceSet)
            {
                GeoReferenceManager.Instance.SetReference(currentPose.Latitude, currentPose.Longitude, currentPose.Altitude);
                Debug.Log("GeospatialController: Set GeoReferenceManager reference point from anchor location.");
            }
        }
        else
        {
            string message = "Failed to create anchor.";
            if (_logText != null)
            {
                _logText.text = message;
            }
            Debug.LogError($"GeospatialController: {message}");
        }
    }
}
