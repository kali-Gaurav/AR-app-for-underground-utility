using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System;
using Unity.XR.CoreUtils;
using Google.XR.ARCoreExtensions;

/// <summary>
/// Location provider that uses ARCore's Geospatial API for high-accuracy positioning.
/// Requires ARCore Extensions package.
/// </summary>
public class ARCoreGeospatialProvider : ILocationProvider
{
    private XROrigin _arSessionOrigin;
    private AREarthManager _earthManager;
    private ProviderState _currentState = ProviderState.Idle;
    private bool _isUpdating = false;

    public event Action<ProviderState> OnProviderStateChanged;
    public event Action<GeoCoordinate> OnLocationUpdate;

    public string ProviderName => "ARCore Geospatial";

    public ProviderState CurrentState => _currentState;

    public ARCoreGeospatialProvider()
    {
        // Find AR components in scene
        _arSessionOrigin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
        _earthManager = UnityEngine.Object.FindFirstObjectByType<AREarthManager>();
    }

    public void Start()
    {
        if (_earthManager == null)
        {
            Debug.LogError("ARCoreGeospatialProvider: AREarthManager not found in scene!");
            SetState(ProviderState.Error);
            return;
        }

        if (_arSessionOrigin == null)
        {
            Debug.LogError("ARCoreGeospatialProvider: ARSessionOrigin not found in scene!");
            SetState(ProviderState.Error);
            return;
        }

        SetState(ProviderState.Starting);
        _isUpdating = true;
    }

    public void Stop()
    {
        _isUpdating = false;
        SetState(ProviderState.Stopped);
    }

    public void Update()
    {
        if (!_isUpdating || _earthManager == null) return;

        // Check if Earth tracking is available and tracking
        if (_earthManager.EarthTrackingState != TrackingState.Tracking)
        {
            if (_currentState != ProviderState.Error)
            {
                Debug.LogWarning($"ARCoreGeospatialProvider: Earth tracking state: {_earthManager.EarthTrackingState}");
                SetState(ProviderState.Error);
            }
            return;
        }

        // Get camera's geospatial pose
        GeospatialPose cameraPose = _earthManager.CameraGeospatialPose;

        // Validate the camera pose data
        if (cameraPose.Latitude == 0 && cameraPose.Longitude == 0 && cameraPose.Altitude == 0)
        {
            if (_currentState != ProviderState.Error)
            {
                Debug.LogWarning("ARCoreGeospatialProvider: Invalid camera geospatial pose (all zeros). Camera may not be tracking properly.");
                SetState(ProviderState.Error);
            }
            return;
        }

        if (_earthManager.EarthTrackingState == TrackingState.Tracking)
        {
            GeoCoordinate coord = new GeoCoordinate
            {
                Latitude = cameraPose.Latitude,
                Longitude = cameraPose.Longitude,
                Altitude = (float)cameraPose.Altitude,
                Accuracy = (float)cameraPose.HorizontalAccuracy,
                Source = "ARCore-Geospatial"
            };

            OnLocationUpdate?.Invoke(coord);

            if (_currentState != ProviderState.Active)
            {
                SetState(ProviderState.Active);
            }
        }
        else
        {
            if (_currentState != ProviderState.Error)
            {
                Debug.LogWarning("ARCoreGeospatialProvider: Failed to get camera geospatial pose.");
                SetState(ProviderState.Error);
            }
        }
    }

    private void SetState(ProviderState newState)
    {
        if (_currentState != newState)
        {
            _currentState = newState;
            OnProviderStateChanged?.Invoke(newState);
        }
    }
}
