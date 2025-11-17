using UnityEngine;
using System.Collections;
using System;
using System.Linq;

public class AppManager : MonoBehaviour
{
    public static AppManager Instance { get; private set; }

    /// <summary>
    /// Defines the different phases of the alignment application.
    /// </summary>
    public enum AppState
    {
        Idle,
        Connecting,
        PointCapture, // New state: Ready to capture points.
        Aligning
    }

    private AppState _currentState = AppState.Idle;
    public AppState CurrentState
    {
        get => _currentState;
        private set
        {
            if (_currentState != value)
            {
                _currentState = value;
                OnStateChanged?.Invoke(_currentState);
            }
        }
    }

    public event Action<AppState> OnStateChanged;

    /// <summary>
    /// If true, post-alignment movement via joystick is disabled.
    /// </summary>
    public bool IsMovementLocked { get; set; } = false;

    [Header("Connection Settings")]
    [Tooltip("Time in seconds to wait for an RTK fix before timing out.")]
    [SerializeField]
    private float _connectionTimeout = 30.0f;

    // To keep track of the running timeout coroutine
    private Coroutine _connectionTimeoutCoroutine;

    private bool m_HasAlignedOnce = false;

    /// <summary>
    /// Event fired after an alignment attempt. The bool is true for success, false for failure.
    /// </summary>
    public event Action<bool> OnAlignmentComplete;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    private void Start()
    {
        // Ensure movement is not locked on startup for initial testing.
        IsMovementLocked = false;
    }

    /// <summary>
    /// This method should be called by your "HighAccuracyMode" UI button.
    /// </summary>
    public void EnterHighAccuracyMode()
    {
        if (CurrentState != AppState.Idle) return;

        // Reset the alignment flag when starting a new capture process.
        m_HasAlignedOnce = false;

        Debug.Log("Entering High Accuracy Mode...");
        CurrentState = AppState.Connecting;

        // Use the location provider manager to select the best available provider
        var providerManager = LocationProviderManager.Instance;
        if (providerManager == null)
        {
            Debug.LogError("LocationProviderManager not found in scene!");
            CurrentState = AppState.Idle;
            return;
        }

        // --- NEW: Start a timeout for the connection attempt ---
        _connectionTimeoutCoroutine = StartCoroutine(ConnectionTimeoutRoutine());

        // Subscribe to provider changes and location updates
        providerManager.OnProviderChanged += OnProviderChanged;
        providerManager.OnLocationUpdate += OnLocationUpdateForCapture;
    }

    /// <summary>
    /// Called when the provider changes. Updates status and transitions to PointCapture when ready.
    /// </summary>
    private void OnProviderChanged(ILocationProvider provider)
    {
        Debug.Log($"Provider changed to: {provider.ProviderName}");

        if (CurrentState == AppState.Connecting && provider.CurrentState == ProviderState.Active)
        {
            Debug.Log("Location provider active. Ready for point capture.");

            // --- NEW: Stop the timeout since we have an active provider ---
            if (_connectionTimeoutCoroutine != null)
            {
                StopCoroutine(_connectionTimeoutCoroutine);
                _connectionTimeoutCoroutine = null;
            }

            CurrentState = AppState.PointCapture;
        }
    }

    /// <summary>
    /// Called when location updates are received during capture phase.
    /// </summary>
    private void OnLocationUpdateForCapture(GeoCoordinate coordinate)
    {
        // Could use this for additional validation or logging
        Debug.Log($"Location update during capture: {coordinate.Source} - Accuracy: {coordinate.Accuracy}m");
    }

    /// <summary>
    /// Called by the 'Capture Point' UI button. Assigns the current location from the active provider
    /// to the next available ControlPoint.
    /// </summary>
    public void CaptureControlPoint()
    {
        if (CurrentState != AppState.PointCapture)
        {
            Debug.LogWarning("Cannot capture point. Not in PointCapture state.");
            return;
        }

        var providerManager = LocationProviderManager.Instance;
        if (providerManager == null || providerManager.CurrentProvider == null ||
            providerManager.CurrentProvider.CurrentState != ProviderState.Active)
        {
            Debug.LogWarning("Cannot capture point. No active location provider.");
            return;
        }

        var controlPoints = AlignmentManager.Instance.controlPoints;
        // Find the first control point that doesn't have a real-world pose yet.
        var nextPoint = controlPoints.FirstOrDefault(cp => cp.RealWorldPose.Latitude == 0 || cp.RealWorldPose.Longitude == 0);

        if (nextPoint == null)
        {
            Debug.Log("All control points have been captured.");
            return;
        }

        // Get current location from the active provider and assign it.
        // For now, we'll use the GNSS interface for backward compatibility,
        // but this should be updated to use the provider manager directly.
        GNSS_RTK_Interface.Instance.CaptureCurrentPoseToControlPoint(nextPoint);

        // Log the captured pose. We need to check if it was captured as UTM or Lat/Lon.
        if (nextPoint.inputSystem == ControlPoint.CoordinateSystem.UTM)
        {
            Debug.Log($"Captured pose for {nextPoint.name}: E {nextPoint.SurveyPose.Easting}, N {nextPoint.SurveyPose.Northing}");
        }
        else
        {
            Debug.Log($"Captured pose for {nextPoint.name}: Lat {nextPoint.RealWorldPose.Latitude}, Lon {nextPoint.RealWorldPose.Longitude}");
        }

        // Check if all points are now captured.
        int capturedCount = controlPoints.Count(cp => cp.RealWorldPose.Latitude != 0 && cp.RealWorldPose.Longitude != 0);
        if (capturedCount >= 3)
        {
            Debug.Log("All required points captured. Press 'Load & Align' to complete the alignment.");
            // Alignment is no longer automatic. User must press the 'Load & Align' button.
        }
    }

    /// <summary>
    /// Called by the 'Load Points & Align' UI button. This function assumes
    /// RealWorldPose has been pre-filled in the editor on the ControlPoint prefabs.
    /// It triggers an alignment immediately.
    /// </summary>
    public void LoadAndAlign()
    {
        // Allow alignment from Idle (for pre-loaded points) or after capturing points.
        if (CurrentState != AppState.Idle && CurrentState != AppState.PointCapture) return;
        
        Debug.Log("Attempting alignment with available control point data.");
        AlignModel();
    }

    /// <summary>
    /// Triggers the 3-point alignment process in the AlignmentManager.
    /// </summary>
    private void AlignModel()
    {
        if (AlignmentManager.Instance == null)
        {
            Debug.LogError("AlignmentManager not found!");
            return;
        }

        CurrentState = AppState.Aligning;
        bool success = AlignmentManager.Instance.AlignModel();
        if (success)
        {
            // --- NEW: Enable live correction after a successful alignment ---
            LiveAlignmentCorrection corrector = FindAnyObjectByType<LiveAlignmentCorrection>();
            if (corrector != null)
            {
                corrector.SetLiveCorrectionEnabled(true);
            }

            m_HasAlignedOnce = true; // Mark that an alignment has been performed.
        }

        OnAlignmentComplete?.Invoke(success); // Fire event for monitor
        CurrentState = AppState.Idle; // Reset state
    }


    /// <summary>
    /// Re-runs the alignment calculation. This should only be callable after an initial alignment.
    /// </summary>
    public void Recalibrate()
    {
        // Only allow recalibration if in Idle state AND an initial alignment has been done.
        if (CurrentState != AppState.Idle || !m_HasAlignedOnce)
        {
            Debug.LogWarning("Cannot recalibrate. Not in Idle state or no initial alignment performed.");
            return;
        }

        Debug.Log("Recalibrating model alignment...");
        AlignModel(); // Re-run the alignment.
    }
    /// <summary>
    /// Cancels the connection or point capture process and returns to the Idle state.
    /// This should be called by a "Back" or "Cancel" UI button.
    /// </summary>
    public void GoBackToIdle()
    {
        // Only allow going back if we are in a cancellable state.
        if (CurrentState != AppState.Connecting && CurrentState != AppState.PointCapture)
            return;

        Debug.Log("Cancelling connection/capture and returning to Idle state.");

        var providerManager = LocationProviderManager.Instance;
        if (providerManager != null)
        {
            // Unsubscribe from provider events
            providerManager.OnProviderChanged -= OnProviderChanged;
            providerManager.OnLocationUpdate -= OnLocationUpdateForCapture;
        }

        // --- NEW: Ensure any running timeout is stopped ---
        if (_connectionTimeoutCoroutine != null)
        {
            StopCoroutine(_connectionTimeoutCoroutine);
            _connectionTimeoutCoroutine = null;
        }

        // --- NEW: Disable live correction when we cancel ---
        LiveAlignmentCorrection corrector = FindAnyObjectByType<LiveAlignmentCorrection>();
        if (corrector != null)
        {
            corrector.SetLiveCorrectionEnabled(false);
        }

        CurrentState = AppState.Idle;
    }

    public AppState GetCurrentState()
    {
        return CurrentState;
    }

    /// <summary>
    /// A coroutine that waits for a specified duration. If the app is still
    /// in the Connecting state after the timeout, it cancels the operation.
    /// </summary>
    private IEnumerator ConnectionTimeoutRoutine()
    {
        yield return new WaitForSeconds(_connectionTimeout);

        // If we are still trying to connect after the timeout period...
        if (CurrentState == AppState.Connecting)
        {
            Debug.LogError($"Connection timed out after {_connectionTimeout} seconds. No RTK fix acquired.");
            // Here you would typically show a UI message to the user.
            GoBackToIdle(); // Reset the app state.
        }
    }
}