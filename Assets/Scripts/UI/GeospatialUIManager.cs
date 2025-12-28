using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System;
// Removed: using UnityEngine.UI; // No longer need Button references here

namespace GeospatialTesting
{
    public enum StatusType
    {
        Info,    // Default informational message (white)
        Success, // Operation successful (green)
        Error,   // Operation failed (red)
        Warning, // Important but non-critical info (yellow/orange)
        Processing // Operation in progress (white or light blue)
    }

    /// <summary>
    /// A structure to associate a model's name with its GameObject.
    /// </summary>
    [Serializable]
    public struct ModelEntry
    {
        public string modelName;
        public GameObject modelObject;
    }

    /// <summary>
    /// Manages UI status messages, object information display, and visibility of core UI elements
    /// based on application state. Does NOT manage buttons directly, as they are managed by GeospatialTestManager.
    /// </summary>
    public class GeospatialUIManager : MonoBehaviour
    {
        [Header("Status Display")]
        [Tooltip("Text component to display real-time status and connection info.")]
        [SerializeField] private TextMeshProUGUI statusText;
        [Tooltip("Color for informational status messages.")]
        [SerializeField] private Color infoColor = Color.white;
        [Tooltip("Color for success status messages.")]
        [SerializeField] private Color successColor = Color.green;
        [Tooltip("Color for error status messages.")]
        [SerializeField] private Color errorColor = Color.red;
        [Tooltip("Color for warning status messages.")]
        [SerializeField] private Color warningColor = Color.yellow;
        [Tooltip("Color for processing status messages.")]
        [SerializeField] private Color processingColor = Color.white;


        [Header("Object Info Display")]
        [Tooltip("Text component to display selected object information.")]
        [SerializeField] private TextMeshProUGUI objectInfoText;

        [Header("Realtime Coordinates Display")] // New Header
        [Tooltip("Text component to display real-time geographic coordinates.")]
        [SerializeField] private TextMeshProUGUI coordinatesText; // New field
        [Tooltip("Text component to display real-time accuracy information.")]
        [SerializeField] private TextMeshProUGUI accuracyText; // New field
        
        [Header("Timing Settings")]
        [Tooltip("How long to show temporary status messages (seconds).")]
        [SerializeField] private float statusMessageDuration = 3f;
        
        public static GeospatialUIManager Instance { get; private set; }

        private string _persistentStatusMessage = "";
        private StatusType _persistentStatusType = StatusType.Info;
        private Coroutine _statusCoroutine;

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

        void Start()
        {
            // Subscribe to app state changes via MessageBus
            MessageBus.Subscribe<GameStateChanged>(OnGameStateChanged);

            UpdateStatus("Ready to place model. Point camera at a flat surface.", StatusType.Info);
        }

        private void OnDestroy()
        {
            MessageBus.Unsubscribe<GameStateChanged>(OnGameStateChanged);
        }

        /// <summary>
        /// Updates the status text with a message and specified type.
        /// </summary>
        public void UpdateStatus(string message, StatusType type = StatusType.Info, bool isTemporary = false)
        {
            if (statusText != null)
            {
                statusText.text = message;
                statusText.color = GetColorForStatusType(type);
            }
            Debug.Log($"[GeospatialUIManager] Status ({type}): {message}");

            if (isTemporary)
            {
                if (_statusCoroutine != null)
                {
                    StopCoroutine(_statusCoroutine);
                }
                _statusCoroutine = StartCoroutine(ClearStatusAfterDelay());
            }
            else
            {
                _persistentStatusMessage = message;
                _persistentStatusType = type;
            }
        }

        /// <summary>
        /// Shows a temporary status message that clears after a duration.
        /// </summary>
        public void ShowQuickStatus(string message, StatusType type = StatusType.Info)
        {
            UpdateStatus(message, type, true);
        }

        public void UpdateObjectInfo(string objectName, string description = "", float distance = 0)
        {
            if (objectInfoText != null)
            {
                string info = objectName;
                if (!string.IsNullOrEmpty(description))
                {
                    info += $"\n{description}";
                }
                if (distance > 0)
                {
                    info += $"\nDistance: {distance:F2}m";
                }
                objectInfoText.text = info;
            }
            Debug.Log($"[GeospatialUIManager] Object Info: {objectName}");
        }

        public void ClearObjectInfo()
        {
            if (objectInfoText != null)
            {
                objectInfoText.text = "Tap on model objects to select them";
            }
        }

        public void SetObjectInfoTextComponent(TextMeshProUGUI textComponent)
        {
            objectInfoText = textComponent;
            if (objectInfoText == null)
            {
                Debug.LogWarning("[GeospatialUIManager] ObjectInfoText component was set to null.");
            }
        }

        /// <summary>
        /// Updates the UI with real-time geographic coordinates.
        /// </summary>
        public void UpdateRealtimeCoordinates(double latitude, double longitude, double altitude)
        {
            if (coordinatesText != null)
            {
                coordinatesText.text = $"Lat: {latitude:F6}\nLon: {longitude:F6}\nAlt: {altitude:F2}m";
            }
        }

        /// <summary>
        /// Updates the UI with real-time horizontal and vertical accuracy.
        /// </summary>
        public void UpdateRealtimeAccuracy(double horizontalAccuracy, double verticalAccuracy)
        {
            if (accuracyText != null)
            {
                accuracyText.text = $"H-Acc: {horizontalAccuracy:F2}m\nV-Acc: {verticalAccuracy:F2}m";
            }
        }

        private IEnumerator ClearStatusAfterDelay()
        {
            yield return new WaitForSeconds(statusMessageDuration);
            if (statusText != null)
            {
                statusText.text = _persistentStatusMessage;
                statusText.color = GetColorForStatusType(_persistentStatusType);
            }
            _statusCoroutine = null;
        }

        private Color GetColorForStatusType(StatusType type)
        {
            switch (type)
            {
                case StatusType.Info: return infoColor;
                case StatusType.Success: return successColor;
                case StatusType.Error: return errorColor;
                case StatusType.Warning: return warningColor;
                case StatusType.Processing: return processingColor;
                default: return infoColor;
            }
        }
        
        /// <summary>
        /// Handles application state changes and updates UI visibility.
        /// </summary>
        private void OnGameStateChanged(GameStateChanged message)
        {
            GameState newState = message.NewState;
            Debug.Log($"GeospatialUIManager: GameState changed to {newState}");
            // Control visibility of UI elements based on state
            bool inAlignmentMode = (newState == GameState.Alignment || newState == GameState.ProcessingAlignment);
            bool inModelPlacementMode = (newState == GameState.Testing); // In Testing mode, user is placing models

            // Clear object info when not in alignment/placement (adjust as needed)
            if (!inAlignmentMode && !inModelPlacementMode)
            {
                ClearObjectInfo();
            }

            // Update persistent status message based on state transitions if not currently temporary
            if (_statusCoroutine == null) // Only update if no temporary message is active
            {
                switch (newState)
                {
                    case GameState.Idle:
                        UpdateStatus("Application is idle. Select a model or begin placement.", StatusType.Info);
                        break;
                    case GameState.Testing: // This state implies model placement is happening or user is in testing mode
                        UpdateStatus("Model is selected. Find a plane to place.", StatusType.Info);
                        break;
                    case GameState.Alignment:
                        UpdateStatus("Alignment Mode active. Refine placement or use control buttons.", StatusType.Info);
                        break;
                case GameState.ProcessingAlignment:
                    UpdateStatus("Calculating alignment...", StatusType.Info);
                    break;
                case GameState.Error:
                    UpdateStatus("An unexpected error occurred.", StatusType.Error);
                    break;
                case GameState.TrackingLost:
                    UpdateStatus("AR tracking lost. Please move your device to re-establish tracking.", StatusType.Error);
                    break;
                case GameState.ConnectionFailed:
                    UpdateStatus("Failed to connect to a required service or component.", StatusType.Error);
                    break;
                case GameState.AlignmentFailed_NotEnoughPoints:
                    UpdateStatus("Alignment failed: Not enough survey points.", StatusType.Error);
                    break;
                case GameState.AlignmentFailed_CollinearPoints:
                    UpdateStatus("Alignment failed: Survey points are collinear.", StatusType.Error);
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Event for model selection changes.
    /// </summary>
    public class ModelSelectedEvent
    {
        public string SelectedModelName { get; }

        public ModelSelectedEvent(string selectedModelName)
        {
            SelectedModelName = selectedModelName;
        }
    }
}
