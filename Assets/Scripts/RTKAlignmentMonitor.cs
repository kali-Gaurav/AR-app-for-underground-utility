// New file: c:\Users\Gaurav Nagar\model2final\Assets\Scripts\Managers\AssetManager\RTKAlignmentMonitor.cs
using UnityEngine;
using System;
using System.Linq;
using AssetManager;
using System.Collections.Generic; // Added to support potential generic types

public class RTKAlignmentMonitor : MonoBehaviour
{
    public static RTKAlignmentMonitor Instance { get; private set; }

    [System.Serializable]
    public struct AlignmentStatus
    {
        public int CapturedPoints;
        public bool RTKFixAcquired;
        public float LastFixAccuracy;
        public float AverageResidualError;
        public string CurrentPhase;
    }

    [Tooltip("The current, publicly readable status of the alignment process.")]
    public AlignmentStatus CurrentStatus { get; private set; }

    /// <summary>
    /// Event fired whenever the alignment status is updated.
    /// </summary>
    public event Action<AlignmentStatus> OnStatusUpdated;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    private void Start()
    {
        // Attempt to subscribe to events at the start.
        // This is more robust if the monitor script initializes after the managers.
        SubscribeToEvents();

        // Initialize with default/current values
        UpdateAlignmentStatus();
    }

    private void OnEnable()
    {
        // Also subscribe on enable, in case this object was disabled and re-enabled.
        SubscribeToEvents();
    }

    private void OnDisable()
    {
        // Unsubscribe to prevent memory leaks and errors when the object is disabled.
        if (AppManager.Instance != null)
        {
            AppManager.Instance.OnAlignmentComplete -= HandleAlignmentComplete;
        }
        if (LocationProviderManager.Instance != null)
        {
            LocationProviderManager.Instance.OnProviderChanged -= HandleProviderChanged;
            LocationProviderManager.Instance.OnLocationUpdate -= HandleLocationUpdate;
        }
    }

    private void SubscribeToEvents()
    {
        if (AppManager.Instance != null)
        {
            AppManager.Instance.OnAlignmentComplete += HandleAlignmentComplete;
        }
        if (LocationProviderManager.Instance != null)
        {
            // Remove first to prevent double-subscription
            LocationProviderManager.Instance.OnProviderChanged -= HandleProviderChanged;
            LocationProviderManager.Instance.OnProviderChanged += HandleProviderChanged;
            LocationProviderManager.Instance.OnLocationUpdate -= HandleLocationUpdate;
            LocationProviderManager.Instance.OnLocationUpdate += HandleLocationUpdate;
        }
    }

    /// <summary>
    /// Updates the entire status structure and invokes the update event.
    /// This should be called whenever a state changes.
    /// </summary>
    private void UpdateAlignmentStatus()
    {
        var status = CurrentStatus;

        // Correctly count only the points that have valid, non-zero coordinates.
        status.CapturedPoints = AlignmentManager.Instance?.controlPoints.Count(cp => cp.RealWorldPose.Latitude != 0) ?? 0;

        // Get state directly from the AppManager.
        status.CurrentPhase = AppManager.Instance?.GetCurrentState().ToString() ?? "Initializing";

        // Get GNSS status directly from the GNSS interface.
        var gnss = GNSS_RTK_Interface.Instance;
        if (gnss != null)
        {
            status.RTKFixAcquired = gnss.HasRTKFix;

            // The HorizontalAccuracy property is overloaded: it's HDOP for RTK and meters for internal GPS.
            // This logic correctly interprets it.
            if (gnss.HasRTKFix)
            {
                // A simple estimation: HDOP * a baseline error factor (e.g., 5cm).
                // An HDOP of 1.0 would estimate to ~5cm accuracy.
                status.LastFixAccuracy = gnss.CurrentPose.HorizontalAccuracy * 0.05f;
            }
            else
            {
                // For internal GPS, the value is already in meters.
                status.LastFixAccuracy = gnss.CurrentPose.HorizontalAccuracy;
            }
        }
        else
        {
            status.RTKFixAcquired = false;
            status.LastFixAccuracy = 99f;
        }

        // Get residual error from the alignment manager if it exists
        var alignmentManager = AlignmentManager.Instance;
        status.AverageResidualError = alignmentManager != null ? alignmentManager.lastAlignmentError : -1f;

        CurrentStatus = status;
        OnStatusUpdated?.Invoke(CurrentStatus);
    }

    private void HandleAppStateChanged(AppManager.AppState newState)
    {
        // Update the UI status whenever the app's main state changes.
        UpdateAlignmentStatus();
    }

    private void HandleLocationUpdate(GeoCoordinate coordinate)
    {
        UpdateAlignmentStatus();
    }

    private void HandleProviderChanged(ILocationProvider provider)
    {
        // Update the UI status whenever the location provider changes.
        UpdateAlignmentStatus();
    }

    private void HandleAlignmentComplete(bool success)
    {
        Debug.Log($"[RTKAlignmentMonitor] Alignment complete (Success: {success}). Updating status.");
        UpdateAlignmentStatus();
    }

    private void HandleRTKFixChanged(bool hasFix)
    {
        // Update the UI status whenever the RTK fix status changes.
        UpdateAlignmentStatus();
    }
}