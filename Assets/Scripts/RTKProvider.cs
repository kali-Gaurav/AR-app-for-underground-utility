using UnityEngine;
using System;

/// <summary>
/// Location provider that wraps the existing GNSS_RTK_Interface.
/// Provides RTK coordinates when available, falls back to phone GPS.
/// </summary>
public class RTKProvider : ILocationProvider
{
    private GNSS_RTK_Interface _gnssInterface;
    private ProviderState _currentState = ProviderState.Idle;

    public event Action<ProviderState> OnProviderStateChanged;
    public event Action<GeoCoordinate> OnLocationUpdate;

    public string ProviderName => "RTK";

    public ProviderState CurrentState => _currentState;

    public RTKProvider()
    {
        _gnssInterface = GNSS_RTK_Interface.Instance;
        if (_gnssInterface != null)
        {
            _gnssInterface.OnPositionUpdate += OnGNSSPositionUpdate;
        }
    }

    public void Start()
    {
        if (_gnssInterface == null)
        {
            Debug.LogError("GNSS_RTK_Interface not found!");
            SetState(ProviderState.Error);
            return;
        }

        SetState(ProviderState.Starting);
        _gnssInterface.AttemptRTKConnection();
    }

    public void Stop()
    {
        if (_gnssInterface != null)
        {
            _gnssInterface.DisconnectFromDevice();
        }
        SetState(ProviderState.Stopped);
    }

    private void OnGNSSPositionUpdate(HighAccuracyPose pose)
    {
        GeoCoordinate coord = new GeoCoordinate
        {
            Latitude = pose.Latitude,
            Longitude = pose.Longitude,
            Altitude = pose.Altitude,
            Accuracy = pose.HorizontalAccuracy,
            Source = _gnssInterface.HasRTKFix ? "FLX100-RTK" : "Phone-GPS"
        };

        OnLocationUpdate?.Invoke(coord);

        if (_currentState != ProviderState.Active)
        {
            SetState(ProviderState.Active);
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
