using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Google.XR.ARCoreExtensions;
using UnityEngine.XR.ARFoundation;
using Unity.XR.CoreUtils;
// using CesiumForUnity; // Removed - Cesium not needed for ARCore functionality

namespace GeospatialTesting
{
    /// <summary>
    /// Main orchestrator for the high-accuracy geospatial AR scene.
    /// Manages all components, scene setup, and coordinates between different systems.
    /// </summary>
    public class HighAccuracySceneManager : MonoBehaviour
    {
        [Header("AR Core Components")]
        [Tooltip("AR Session Origin for the scene.")]
        public XROrigin sessionOrigin;

        [Tooltip("AR Geospatial Creator Origin.")]
        public GameObject geospatialOrigin;

        [Tooltip("AR Earth Manager for geospatial tracking.")]
        public AREarthManager earthManager;

        [Tooltip("AR Anchor Manager for placing anchors.")]
        public ARAnchorManager anchorManager;

        [Header("Model and Alignment")]
        [Tooltip("The 3D model to be aligned.")]
        public Transform modelToAlign;

        [Tooltip("The three survey point transforms in the model.")]
        public Transform[] modelSurveyPoints;

        [Header("UI Canvas")]
        [Tooltip("The main UI canvas.")]
        public Canvas mainCanvas;

        [Tooltip("The alignment start button.")]
        public Button alignButton;

        [Tooltip("Status text for feedback.")]
        public TextMeshProUGUI statusText;

        [Header("Component References")]
        [Tooltip("Reference to the LiveDataStreamer component.")]
        public LiveDataStreamer liveDataStreamer;

        [Tooltip("Reference to the AlignController component.")]
        public AlignController alignController;

        [Tooltip("Reference to the InteractiveModel component.")]
        public InteractiveModel interactiveModel;

        [Tooltip("Reference to the DynamicUI component.")]
        public DynamicUI dynamicUI;

        [Tooltip("Reference to the TapToPlaceController component.")]
        public TapToPlaceController tapToPlaceController;

        [Tooltip("Reference to the DroneController component.")]
        public DroneController droneController;

        [Tooltip("Reference to the RenderingConfigurator component.")]
        public RenderingConfigurator renderingConfigurator;

        [Header("Configuration")]
        [Tooltip("Google Maps API Key for geospatial services.")]
        public string googleMapsApiKey = "YOUR_API_KEY_HERE";

        [Tooltip("Enable debug logging.")]
        public bool enableDebugLogging = true;

        private bool _isInitialized = false;
        private Coroutine _initializationCoroutine;

        private void Awake()
        {
            // Start initialization process
            _initializationCoroutine = StartCoroutine(InitializeScene());
        }

        private void OnDestroy()
        {
            // Clean up coroutines
            if (_initializationCoroutine != null)
            {
                StopCoroutine(_initializationCoroutine);
            }
        }

        /// <summary>
        /// Coroutine that initializes all scene components in the correct order.
        /// </summary>
        private IEnumerator InitializeScene()
        {
            Debug.Log("[HighAccuracySceneManager] Starting scene initialization...");

            // Check for API key
            if (googleMapsApiKey == "YOUR_API_KEY_HERE" || string.IsNullOrEmpty(googleMapsApiKey))
            {
                Debug.LogWarning("[HighAccuracySceneManager] Google Maps API Key is not set. Geospatial features may not work correctly.");
            }

            // Step 1: Configure rendering first
            yield return StartCoroutine(ConfigureRendering());

            // Step 2: Set up AR components
            yield return StartCoroutine(SetupARComponents());

            // Step 3: Initialize UI
            yield return StartCoroutine(SetupUI());

            // Step 4: Configure model interaction
            yield return StartCoroutine(SetupModelInteraction());

            // Step 5: Initialize live data streaming
            yield return StartCoroutine(SetupLiveDataStreaming());

            // Step 6: Set up alignment system
            yield return StartCoroutine(SetupAlignmentSystem());

            // Step 7: Final validation
            yield return StartCoroutine(ValidateSetup());

            _isInitialized = true;
            Debug.Log("[HighAccuracySceneManager] Scene initialization complete!");
        }

        /// <summary>
        /// Configures rendering settings.
        /// </summary>
        private IEnumerator ConfigureRendering()
        {
            if (renderingConfigurator == null)
            {
                renderingConfigurator = FindObjectOfType<RenderingConfigurator>();
                if (renderingConfigurator == null)
                {
                    renderingConfigurator = gameObject.AddComponent<RenderingConfigurator>();
                }
            }

            if (renderingConfigurator.settings == null)
            {
                var allSettings = Resources.FindObjectsOfTypeAll<RenderingSettings>();
                if (allSettings.Length > 0)
                {
                    renderingConfigurator.settings = allSettings[0];
                }
                else
                {
                    Debug.LogError("[HighAccuracySceneManager] RenderingSettings asset not found!");
                }
            }

            // Wait a frame for component to initialize
            yield return null;

            UpdateStatus("Rendering configured for AR");
        }

        /// <summary>
        /// Sets up AR components and geospatial services.
        /// </summary>
        private IEnumerator SetupARComponents()
        {
            UpdateStatus("Setting up AR components...");

            // Validate required AR components
            if (sessionOrigin == null)
            {
                Debug.LogError("[HighAccuracySceneManager] AR Session Origin not assigned!");
                yield break;
            }

            if (earthManager == null)
            {
                earthManager = FindFirstObjectByType<AREarthManager>();
                if (earthManager == null)
                {
                    Debug.LogWarning("[HighAccuracySceneManager] AREarthManager not found! Adding one to the session origin.");
                    earthManager = sessionOrigin.gameObject.AddComponent<AREarthManager>();
                }
            }

            if (anchorManager == null)
            {
                anchorManager = FindFirstObjectByType<ARAnchorManager>();
                if (anchorManager == null)
                {
                    Debug.LogWarning("[HighAccuracySceneManager] ARAnchorManager not found! Adding one to the session origin.");
                    anchorManager = sessionOrigin.gameObject.AddComponent<ARAnchorManager>();
                }
            }
            // Configure geospatial origin - Cesium removed, using ARCore only
            if (geospatialOrigin != null)
            {
                // Note: Cesium georeference removed. Using ARCore's built-in geospatial features
                Debug.Log("[HighAccuracySceneManager] Using ARCore geospatial features only");
            }

            UpdateStatus("AR components ready");
            yield return null;
        }

        /// <summary>
        /// Sets up the UI system.
        /// </summary>
        private IEnumerator SetupUI()
        {
            UpdateStatus("Setting up UI...");

            // Create canvas if not assigned
            if (mainCanvas == null)
            {
                GameObject canvasObj = new GameObject("MainCanvas");
                mainCanvas = canvasObj.AddComponent<Canvas>();
                mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasObj.AddComponent<CanvasScaler>();
                canvasObj.AddComponent<GraphicRaycaster>();
            }

            // Create align button if not assigned
            if (alignButton == null)
            {
                GameObject buttonObj = new GameObject("AlignButton");
                buttonObj.transform.SetParent(mainCanvas.transform);
                alignButton = buttonObj.AddComponent<Button>();
                var buttonRect = buttonObj.AddComponent<RectTransform>();
                buttonRect.sizeDelta = new Vector2(200, 60);
                buttonRect.anchoredPosition = new Vector2(0, -100);

                // Add text to button
                GameObject textObj = new GameObject("ButtonText");
                textObj.transform.SetParent(buttonObj.transform);
                var buttonText = textObj.AddComponent<TextMeshProUGUI>();
                buttonText.text = "Start Alignment";
                buttonText.fontSize = 24;
                buttonText.alignment = TextAlignmentOptions.Center;
                var textRect = textObj.GetComponent<RectTransform>();
                textRect.sizeDelta = buttonRect.sizeDelta;
                textRect.anchoredPosition = Vector2.zero;
            }

            // Create status text if not assigned
            if (statusText == null)
            {
                GameObject statusObj = new GameObject("StatusText");
                statusObj.transform.SetParent(mainCanvas.transform);
                statusText = statusObj.AddComponent<TextMeshProUGUI>();
                var statusRect = statusObj.GetComponent<RectTransform>();
                statusRect.sizeDelta = new Vector2(400, 100);
                statusRect.anchoredPosition = new Vector2(0, 100);
                statusText.fontSize = 18;
                statusText.alignment = TextAlignmentOptions.Center;
            }

            // Note: Guide text removed as requested - keeping only status and object info

            // Note: Coordinate text should be assigned manually in the scene to GeospatialUIManager

            // Initialize DynamicUI component
            if (dynamicUI == null)
            {
                dynamicUI = gameObject.AddComponent<DynamicUI>();
                dynamicUI.statusText = statusText;
                // Additional UI elements can be assigned here
            }

            UpdateStatus("UI setup complete");
            yield return null;
        }

        /// <summary>
        /// Sets up model interaction components.
        /// </summary>
        private IEnumerator SetupModelInteraction()
        {
            UpdateStatus("Setting up model interaction...");

            if (interactiveModel == null)
            {
                interactiveModel = gameObject.AddComponent<InteractiveModel>();
            }

            // Configure interactive model
            if (modelToAlign != null && renderingConfigurator != null)
            {
                interactiveModel.arCamera = renderingConfigurator.arCamera;
                // Additional configuration can be done here
            }

            UpdateStatus("Model interaction ready");
            yield return null;
        }

        /// <summary>
        /// Sets up live data streaming from FLX100.
        /// </summary>
        private IEnumerator SetupLiveDataStreaming()
        {
            UpdateStatus("Setting up live data streaming...");

            if (liveDataStreamer == null)
            {
                liveDataStreamer = gameObject.AddComponent<LiveDataStreamer>();
            }

            // Note: LiveDataStreamer UI fields removed - UI handled by GeospatialUIManager

            UpdateStatus("Live data streaming configured");
            yield return null;
        }

        /// <summary>
        /// Sets up the alignment and placement systems.
        /// </summary>
        private IEnumerator SetupAlignmentSystem()
        {
            UpdateStatus("Setting up alignment and placement systems...");

            // Set up Tap-to-Place Controller
            if (tapToPlaceController == null)
            {
                tapToPlaceController = gameObject.AddComponent<TapToPlaceController>();
            }

            // Configure tap-to-place controller
            tapToPlaceController.raycastManager = FindFirstObjectByType<ARRaycastManager>();
            tapToPlaceController.planeManager = FindFirstObjectByType<ARPlaneManager>();
            tapToPlaceController.modelPrefab = modelToAlign != null ? modelToAlign.gameObject : null;
            tapToPlaceController.statusText = statusText;

            // Set up Drone Controller
            if (droneController == null)
            {
                droneController = gameObject.AddComponent<DroneController>();
            }

            // Configure drone controller
            tapToPlaceController.joystickController = droneController;
            tapToPlaceController.interactiveModel = interactiveModel;

            // Set up Align Controller (for high-accuracy alignment)
            if (alignController == null)
            {
                alignController = gameObject.AddComponent<AlignController>();
            }

            // Configure align controller
            alignController.anchorManager = anchorManager;
            alignController.modelToAlign = modelToAlign;
            alignController.modelSurveyPoints = new System.Collections.Generic.List<Transform>(modelSurveyPoints);
            alignController.alignButton = alignButton;
            alignController.statusText = statusText;
            alignController.liveDataStreamer = liveDataStreamer;
            alignController.droneController = droneController;

            // Connect button event
            if (alignButton != null && alignController != null)
            {
                alignButton.onClick.AddListener(() => alignController.OnAlignButtonPressed());
            }

            UpdateStatus("Alignment and placement systems ready");
            yield return null;
        }

        /// <summary>
        /// Validates the complete setup.
        /// </summary>
        private IEnumerator ValidateSetup()
        {
            UpdateStatus("Validating setup...");

            // Check critical components
            bool isValid = true;
            string errorMessage = "";

            if (earthManager == null)
            {
                isValid = false;
                errorMessage += "AREarthManager missing. ";
            }

            if (anchorManager == null)
            {
                isValid = false;
                errorMessage += "ARAnchorManager missing. ";
            }

            if (modelToAlign == null)
            {
                // For tap-to-place mode, model can be instantiated later
                UpdateStatus("Warning: Model to align not assigned. Will use tap-to-place mode.");
            }

            if (modelSurveyPoints == null || modelSurveyPoints.Length != 3)
            {
                // Survey points are optional for basic tap-to-place
                UpdateStatus("Warning: Survey points not configured. High-accuracy alignment unavailable.");
            }

            if (!isValid)
            {
                UpdateStatus($"Setup validation failed: {errorMessage}", true);
                Debug.LogError($"[HighAccuracySceneManager] {errorMessage}");
                yield break;
            }

            UpdateStatus("Setup validation passed. Ready for tap-to-place and joystick control!");
            yield return null;
        }

        /// <summary>
        /// Creates a UI text element at the specified position.
        /// </summary>
        private TextMeshProUGUI CreateUIText(string name, Vector2 position)
        {
            if (mainCanvas == null) return null;

            GameObject textObj = new GameObject(name);
            textObj.transform.SetParent(mainCanvas.transform);
            var textComponent = textObj.AddComponent<TextMeshProUGUI>();
            var rectTransform = textObj.GetComponent<RectTransform>();
            rectTransform.sizeDelta = new Vector2(300, 100);
            rectTransform.anchoredPosition = position;
            textComponent.fontSize = 16;
            textComponent.alignment = TextAlignmentOptions.Center;

            return textComponent;
        }

        /// <summary>
        /// Updates the status text.
        /// </summary>
        private void UpdateStatus(string message, bool isError = false)
        {
            if (dynamicUI != null)
            {
                dynamicUI.UpdateStatus(message, isError);
            }
            else if (statusText != null)
            {
                statusText.text = message;
                statusText.color = isError ? Color.red : Color.white;
            }

            if (enableDebugLogging)
            {
                Debug.Log($"[HighAccuracySceneManager] {message}");
            }
        }

        /// <summary>
        /// Public method to reset the entire system.
        /// </summary>
        public void ResetSystem()
        {
            UpdateStatus("Resetting system...");

            // Reset alignment
            if (alignController != null)
            {
                alignController.ResetAlignment();
            }

            // Clear selections
            if (interactiveModel != null)
            {
                interactiveModel.ClearSelection();
            }

            // Note: Progress and spinner reset removed as these methods no longer exist in DynamicUI

            UpdateStatus("System reset complete");
        }

        /// <summary>
        /// Gets the initialization status.
        /// </summary>
        public bool IsInitialized()
        {
            return _isInitialized;
        }
    }
}

