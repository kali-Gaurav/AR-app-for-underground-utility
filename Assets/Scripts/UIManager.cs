using UnityEngine;
using UnityEngine.UI; // Required for UI components like Button, Slider, etc.
using TMPro; // Required for TextMeshPro components
using System.Linq; // Required for LINQ extension methods like Count() with a predicate

/// <summary>
/// Manages the user interface, subscribing to the RTKAlignmentMonitor to display
/// real-time status information to the user.
/// </summary>
public class UIManager : MonoBehaviour
{
    [Header("Status Display Fields")]
    [Tooltip("Text field to show the current application phase (e.g., Idle, Aligning).")]
    public TextMeshProUGUI currentPhaseText;

    [Tooltip("Text field to show the number of captured control points.")]
    public TextMeshProUGUI capturedPointsText;

    [Tooltip("Text field to show the location provider status (e.g., 'Provider: RTK Fixed').")]
    public TextMeshProUGUI providerStatusText;

    [Tooltip("Text field to show the current GNSS accuracy in meters.")]
    public TextMeshProUGUI accuracyText;

    [Tooltip("Text field to show the average residual error after alignment.")]
    public TextMeshProUGUI residualErrorText;

    [Header("Status Messages")]
    [Tooltip("Text field to show coordinate status (e.g., 'Coordinates loaded' or 'Please capture points').")]
    public TextMeshProUGUI coordinateStatusText;

    [Header("UI Buttons")]
    [Tooltip("The button used to capture a control point. Will be shown only during the PointCapture phase.")]
    public GameObject capturePointButton;

    [Tooltip("The button used to load pre-defined points and align. Will be shown only during the Idle phase.")]
    public GameObject loadAndAlignButton;

    [Tooltip("The button to start the high accuracy connection. Will be shown only during the Idle phase.")]
    public GameObject highAccuracyButton;

    [Tooltip("The button to go back to the Idle state from Connecting or PointCapture.")]
    public GameObject backButton;

    [Tooltip("The toggle/checkbox to lock model movement post-alignment.")]
    public GameObject lockMovementToggle;

    [Tooltip("The button to re-run the alignment calculation. Appears only after a successful alignment.")]
    public GameObject recalibrateButton;



    private void OnEnable()
    {
        // Subscribe to the status update event when this component is enabled.
        // This ensures we get updates if the UI is ever disabled and re-enabled.
        if (RTKAlignmentMonitor.Instance != null)
        {
            RTKAlignmentMonitor.Instance.OnStatusUpdated += UpdateUI;
        }
    }

    private void OnDisable()
    {
        // Unsubscribe to prevent errors and memory leaks when this component is disabled or destroyed.
        if (RTKAlignmentMonitor.Instance != null)
        {
            RTKAlignmentMonitor.Instance.OnStatusUpdated -= UpdateUI;
        }
    }

    private void Start()
    {
        // When the UI starts, immediately update it with the current status.
        // This handles the initial state before any events have been fired.
        if (RTKAlignmentMonitor.Instance != null)
        {
            UpdateUI(RTKAlignmentMonitor.Instance.CurrentStatus);
        }
        else
        {
            // If the monitor isn't ready, display a waiting message.
            // OnEnable will handle the subscription when the monitor becomes available.
            if (currentPhaseText != null) currentPhaseText.text = "Status: Initializing...";
            Debug.LogWarning("UIManager: RTKAlignmentMonitor not found on Start. Waiting for it to initialize.");
        }


    }

    /// <summary>
    /// Callback method that receives status updates and updates the UI text fields.
    /// </summary>
    /// <param name="status">The latest alignment status from the monitor.</param>
    private void UpdateUI(RTKAlignmentMonitor.AlignmentStatus status)
    {
        // Update Current Phase
        if (currentPhaseText != null)
        {
            currentPhaseText.text = $"Status: {status.CurrentPhase}";
        }

        // --- New UI Visibility Logic ---
        bool isIdle = status.CurrentPhase == nameof(AppManager.AppState.Idle);
        bool isConnecting = status.CurrentPhase == nameof(AppManager.AppState.Connecting);
        bool isCapturing = status.CurrentPhase == nameof(AppManager.AppState.PointCapture);

        // --- Recalibrated Button Visibility ---
        // High Accuracy button is only visible when Idle.
        if (highAccuracyButton != null) highAccuracyButton.SetActive(isIdle);
        // Back button is visible when connecting or capturing.
        if (backButton != null) backButton.SetActive(isConnecting || isCapturing);
        // Capture, Load/Align, and the Lock toggle are only visible during the PointCapture phase.
        if (capturePointButton != null) capturePointButton.SetActive(isCapturing);
        if (loadAndAlignButton != null) loadAndAlignButton.SetActive(isCapturing);
        if (lockMovementToggle != null) lockMovementToggle.SetActive(isCapturing);

        // Recalibrate button is only visible in Idle state AND after an alignment has been done.
        if (recalibrateButton != null)
        {
            // We check the residual error to see if an alignment has happened.
            bool hasAligned = status.AverageResidualError >= 0;
            recalibrateButton.SetActive(isIdle && hasAligned);
        }

        // Control the coordinate status message
        if (coordinateStatusText != null)
        {
            if (isCapturing)
            {
                coordinateStatusText.gameObject.SetActive(true);
                int validPoints = 0;
                if (AlignmentManager.Instance != null)
                {
                    validPoints = AlignmentManager.Instance.controlPoints.Count(p => p.RealWorldPose.Latitude != 0);
                }

                if (validPoints >= 3)
                {
                    coordinateStatusText.text = "All survey coordinates are assigned. Ready to align.";
                    coordinateStatusText.color = Color.green;
                }
                else
                {
                    coordinateStatusText.text = "Real-world coordinates are not assigned. Please capture points.";
                    coordinateStatusText.color = Color.red;
                }
            }
            else
            {
                // Hide the status text when not in the capture phase
                coordinateStatusText.gameObject.SetActive(false);
            }
        }

        // Update Captured Points
        if (capturedPointsText != null)
        {
            capturedPointsText.text = $"Points: {status.CapturedPoints}";
        }

        // Update Provider Status
        if (providerStatusText != null)
        {
            string currentProviderName = LocationProviderManager.Instance?.CurrentProviderName ?? "None";
            string providerStatus = status.RTKFixAcquired ? "RTK Fixed" : "GPS";
            providerStatusText.text = $"Provider: {currentProviderName} ({providerStatus})";
            // Optionally change color based on status
            providerStatusText.color = status.RTKFixAcquired ? Color.green : Color.yellow;
        }

        // Update Accuracy
        if (accuracyText != null)
        {
            // Display accuracy in centimeters for better readability if it's small
            string accuracyString = status.LastFixAccuracy < 1.0f ?
                $"Accuracy: {(status.LastFixAccuracy * 100):F1} cm" :
                $"Accuracy: {status.LastFixAccuracy:F2} m";
            accuracyText.text = accuracyString;

            // Change color based on accuracy value.
            // These thresholds can be adjusted to your needs.
            if (status.LastFixAccuracy <= 0.05f) // Good accuracy (e.g., <= 5cm)
            {
                accuracyText.color = Color.green;
            }
            else if (status.LastFixAccuracy <= 0.5f) // Medium accuracy (e.g., <= 50cm)
            {
                accuracyText.color = Color.yellow;
            }
            else // Poor accuracy
            {
                accuracyText.color = Color.red;
            }
        }

        // Update Residual Error (only show if an alignment has been performed)
        if (residualErrorText != null)
        {
            residualErrorText.text = status.AverageResidualError >= 0 ?
                $"Alignment Error: {(status.AverageResidualError * 100):F1} cm" : "Alignment Error: N/A";

            // Change color based on the alignment error value.
            if (status.AverageResidualError < 0) // Case for "N/A"
            {
                residualErrorText.color = Color.white;
            }
            else if (status.AverageResidualError <= 0.05f) // Excellent alignment (<= 5cm)
            {
                residualErrorText.color = Color.green;
            }
            else if (status.AverageResidualError <= 0.15f) // Acceptable alignment (<= 15cm)
            {
                residualErrorText.color = Color.yellow;
            }
            else // Poor alignment
            {
                residualErrorText.color = Color.red;
            }
        }
    }

    /// <summary>
    /// Public method to be called by a UI Button's OnClick event.
    /// This will trigger the high accuracy connection process in the AppManager.
    /// </summary>
    public void OnHighAccuracyButtonPress()
    {
        Debug.Log("UI: High Accuracy Button Pressed.");
        if (AppManager.Instance != null)
            AppManager.Instance.EnterHighAccuracyMode();
    }

    /// <summary>
    /// Public method to be called by a 'Capture Point' UI Button's OnClick event.
    /// </summary>
    public void OnCapturePointButtonPress()
    {
        Debug.Log("UI: Capture Point Button Pressed.");
        if (AppManager.Instance != null)
        {
            AppManager.Instance.CaptureControlPoint();
        }
    }

    /// <summary>
    /// Public method to be called by a 'Load & Align' UI Button's OnClick event.
    /// </summary>
    public void OnLoadAndAlignButtonPress()
    {
        Debug.Log("UI: Load & Align Button Pressed.");
        if (AppManager.Instance != null)
            AppManager.Instance.LoadAndAlign();
    }

    /// <summary>
    /// Public method to be called by a 'Back' UI Button's OnClick event.
    /// </summary>
    public void OnBackButtonPress()
    {
        Debug.Log("UI: Back Button Pressed.");
        if (AppManager.Instance != null)
            AppManager.Instance.GoBackToIdle();
    }

    /// <summary>
    /// Public method to be called by a UI Toggle's OnValueChanged event.
    /// Sets the movement lock state in the AppManager.
    /// </summary>
    /// <param name="isLocked">The new state of the toggle.</param>
    public void OnLockMovementToggleChanged(bool isLocked)
    {
        if (AppManager.Instance != null)
            AppManager.Instance.IsMovementLocked = isLocked;
    }

    /// <summary>
    /// Public method to be called by a 'Recalibrate' UI Button's OnClick event.
    /// </summary>
    public void OnRecalibrateButtonPress()
    {
        Debug.Log("UI: Recalibrate Button Pressed.");
        if (AppManager.Instance != null)
            AppManager.Instance.Recalibrate();
    }


}
