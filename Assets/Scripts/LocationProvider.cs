using UnityEngine;
using System;

/// <summary>
/// Represents a high-accuracy pose from any location provider.
/// </summary>
public struct GeoCoordinate
{
    public double Latitude;  // In Decimal Degrees
    public double Longitude; // In Decimal Degrees
    public double Altitude;  // In Meters (WGS84)
    public float Accuracy;   // In meters
    public string Source;    // e.g., "FLX100-RTK", "Phone-GPS", "ARCore-Geospatial"
}

/// <summary>
/// Indicates the state of a location provider.
/// </summary>
public enum ProviderState
{
    Idle,
    Starting,
    Active,
    Error,
    Stopped
}

/// <summary>
/// A common interface for any service that can provide location data.
/// This is the core of the Strategy Pattern.
/// </summary>
public interface ILocationProvider
{
    /// <summary>
    /// A flow that emits the current state of the provider.
    /// The UI will use this to show status like "Connecting," "Connected," etc.
    /// </summary>
    event Action<ProviderState> OnProviderStateChanged;

    /// <summary>
    /// Event fired whenever a new coordinate is successfully received.
    /// </summary>
    event Action<GeoCoordinate> OnLocationUpdate;

    /// <summary>
    /// Starts the provider (e.g., connects to Bluetooth, starts GPS listeners).
    /// </summary>
    void Start();

    /// <summary>
    /// Stops the provider to save resources.
    /// </summary>
    void Stop();

    /// <summary>
    /// Gets the current state of the provider.
    /// </summary>
    ProviderState CurrentState { get; }

    /// <summary>
    /// Gets the name of this provider.
    /// </summary>
    string ProviderName { get; }
}
