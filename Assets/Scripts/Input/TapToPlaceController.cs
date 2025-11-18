using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GeospatialTesting
{
    /// <summary>
    /// Handles initial model placement on detected planes using tap input.
    /// After placement, enables joystick control for model interaction.
    /// </summary>
    public class TapToPlaceController : MonoBehaviour
    {
        [Header("AR Components")]
        [Tooltip("AR Raycast Manager for plane detection.")]
        public ARRaycastManager raycastManager;

        [Tooltip("AR Plane Manager for plane visualization.")]
        public ARPlaneManager planeManager;

        [Header("Model Setup")]
        [Tooltip("The 3D model prefab to place.")]
        public GameObject modelPrefab;

        [Tooltip("The instantiated model instance.")]
        public GameObject placedModel;

        [Header("Placement Settings")]
        [Tooltip("Offset from the plane surface.")]
        public float placementOffset = 0.1f;

        [Header("Control Systems")]
        [Tooltip("Reference to the joystick controller.")]
        public DroneController joystickController;

        [Tooltip("Reference to the interactive model component.")]
        public InteractiveModel interactiveModel;

        [Header("UI Elements")]
        [Tooltip("Status text for feedback.")]
        public TMPro.TextMeshProUGUI statusText;

        private bool _isModelPlaced = false;
        private Camera _arCamera;

        private void Start()
        {
            if (_arCamera == null)
            {
                var renderingConfigurator = FindObjectOfType<RenderingConfigurator>();
                if (renderingConfigurator != null)
                {
                    _arCamera = renderingConfigurator.arCamera;
                }
                else
                {
                    _arCamera = Camera.main;
                }
            }

            if (_arCamera == null)
            {
                Debug.LogError("[TapToPlaceController] No camera found!");
                enabled = false;
                return;
            }

            // Note: Joystick controls are now handled by the main Canvas, not a separate canvas

            UpdateStatus("Point your camera at a flat surface and tap to place the model.");

            if (raycastManager == null) Debug.LogWarning("[TapToPlaceController] raycastManager is not assigned.");
            if (planeManager == null) Debug.LogWarning("[TapToPlaceController] planeManager is not assigned.");
            if (modelPrefab == null) Debug.LogWarning("[TapToPlaceController] modelPrefab is not assigned.");
            if (joystickController == null) Debug.LogWarning("[TapToPlaceController] joystickController is not assigned.");
            if (interactiveModel == null) Debug.LogWarning("[TapToPlaceController] interactiveModel is not assigned.");
            if (statusText == null) Debug.LogWarning("[TapToPlaceController] statusText is not assigned.");
        }

        private void Update()
        {
            if (_isModelPlaced) return;

            HandleTapPlacement();
        }

        /// <summary>
        /// Handles touch input for model placement.
        /// </summary>
        private void HandleTapPlacement()
        {
            // Use Input System for touch input
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                Vector2 touchPosition = Touchscreen.current.primaryTouch.position.ReadValue();

                // Check if touch is over UI
                if (EventSystem.current.IsPointerOverGameObject(Touchscreen.current.primaryTouch.touchId.ReadValue()))
                {
                    return;
                }

                TryPlaceModel(touchPosition);
            }
            // Support mouse input for testing in editor
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !EventSystem.current.IsPointerOverGameObject())
            {
                TryPlaceModel(Mouse.current.position.ReadValue());
            }
        }

        /// <summary>
        /// Attempts to place the model at the tapped position.
        /// </summary>
        private void TryPlaceModel(Vector3 screenPosition)
        {
            // Perform AR raycast to find planes
            var hits = new System.Collections.Generic.List<ARRaycastHit>();
            if (raycastManager.Raycast(screenPosition, hits, TrackableType.PlaneWithinPolygon))
            {
                var hitPose = hits[0].pose;

                // Place model at hit position with offset
                Vector3 placementPosition = hitPose.position + Vector3.up * placementOffset;

                if (placedModel == null && modelPrefab != null)
                {
                    placedModel = Instantiate(modelPrefab, placementPosition, hitPose.rotation);
                }
                else if (placedModel != null)
                {
                    placedModel.transform.position = placementPosition;
                    placedModel.transform.rotation = hitPose.rotation;
                    placedModel.SetActive(true);
                }

                // Model successfully placed
                OnModelPlaced();
            }
        }

        /// <summary>
        /// Called when the model is successfully placed.
        /// Enables joystick control and interactive features.
        /// </summary>
        private void OnModelPlaced()
        {
            _isModelPlaced = true;

            // Enable joystick controls
            if (joystickController != null)
            {
                // DroneController doesn't have IsControllable property, just enable the script
                joystickController.enabled = true;
                joystickController.gameObject.SetActive(true);
            }

            // Note: Joystick UI is now handled by the main Canvas, not a separate canvas

            // Enable interactive model features
            if (interactiveModel != null)
            {
                interactiveModel.SetInteractionEnabled(true);
            }

            // Hide plane visualization if desired
            if (planeManager != null)
            {
                planeManager.enabled = false;
                foreach (var plane in planeManager.trackables)
                {
                    plane.gameObject.SetActive(false);
                }
            }

            UpdateStatus("Model placed successfully! Use joystick to move and rotate the model.");
            Debug.Log("[TapToPlaceController] Model placed. Tap-to-place is now disabled. Use joystick to move.");
        }

        /// <summary>
        /// Updates the status text.
        /// </summary>
        private void UpdateStatus(string message)
        {
            if (statusText != null)
            {
                statusText.text = message;
            }
            Debug.Log($"[TapToPlaceController] {message}");

            // Also update the centralized UI manager
            if (GeospatialUIManager.Instance != null)
            {
                GeospatialUIManager.Instance.UpdateStatus(message);
            }
        }

        /// <summary>
        /// Resets the placement system.
        /// </summary>
        public void ResetPlacement()
        {
            _isModelPlaced = false;

            if (placedModel != null)
            {
                placedModel.SetActive(false);
            }

            if (joystickController != null)
            {
                // DroneController doesn't have IsControllable property, just disable the script
                joystickController.enabled = false;
            }

            // Note: Joystick canvas is no longer used - joysticks are in main Canvas

            if (planeManager != null)
            {
                planeManager.enabled = true;
                foreach (var plane in planeManager.trackables)
                {
                    plane.gameObject.SetActive(true);
                }
            }

            UpdateStatus("Placement reset. Tap to place model again.");
        }

        /// <summary>
        /// Gets the currently placed model.
        /// </summary>
        public GameObject GetPlacedModel()
        {
            return placedModel;
        }

        /// <summary>
        /// Checks if the model has been placed.
        /// </summary>
        public bool IsModelPlaced()
        {
            return _isModelPlaced;
        }
    }
}
