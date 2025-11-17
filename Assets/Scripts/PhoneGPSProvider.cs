using UnityEngine;
using System;

/// <summary>
/// Location provider that uses the phone's built-in GPS.
/// </summary>
public class PhoneGPSProvider : ILocationProvider
{
    private ProviderState _currentState = ProviderState.Idle;
    private bool _isUpdating = false;

    public event Action<ProviderState> OnProviderStateChanged;
    public event Action<GeoCoordinate> OnLocationUpdate;

    public string ProviderName => "Phone GPS";

    public ProviderState CurrentState => _currentState;

    public void Start()
    {
        if (!Input.location.isEnabledByUser)
        {
            Debug.LogWarning("PhoneGPSProvider: Location services are not enabled by the user.");
            SetState(ProviderState.Error);
            return;
        }

        SetState(ProviderState.Starting);
        Input.location.Start(1f, 1f); // Update every 1 second, 1 meter accuracy
        _isUpdating = true;
    }

    public void Stop()
    {
        if (_isUpdating)
        {
            Input.location.Stop();
            _isUpdating = false;
        }
        SetState(ProviderState.Stopped);
    }

    public void Update()
    {
        if (!_isUpdating) return;

        if (Input.location.status == LocationServiceStatus.Initializing)
        {
            // Still initializing
            return;
        }

        if (Input.location.status == LocationServiceStatus.Failed)
        {
            Debug.LogError("PhoneGPSProvider: Location service failed.");
            SetState(ProviderState.Error);
            return;
        }

        if (Input.location.status == LocationServiceStatus.Running)
        {
            LocationInfo locationData = Input.location.lastData;

            GeoCoordinate coord = new GeoCoordinate
            {
                Latitude = locationData.latitude,
                Longitude = locationData.longitude,
                Altitude = locationData.altitude,
                Accuracy = locationData.horizontalAccuracy,
                Source = "Phone-GPS"
            };

            OnLocationUpdate?.Invoke(coord);

            if (_currentState != ProviderState.Active)
            {
                SetState(ProviderState.Active);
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
