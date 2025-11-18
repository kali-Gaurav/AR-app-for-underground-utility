using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.ARFoundation;
using System.Collections.Generic;

namespace GeospatialTesting
{
    public class GeospatialTestManager : MonoBehaviour
    {
        [Header("AR Components")]
        public ARRaycastManager arRaycastManager;
        public ARPlaneManager arPlaneManager;
        public Camera arCamera;
        public ARSession arSession;
        public GameObject modelPrefab;
        private GameObject _instantiatedModel;

        [Header("UI Elements")]
        public Button alignButton;
        public GameObject joystickControls;
        public TMP_Text infoText;

        private GameState _currentState;
        private List<ARRaycastHit> _hits = new List<ARRaycastHit>();
        private bool _isModelPlaced = false;

        void Start()
        {
            if (arRaycastManager == null) Debug.LogWarning("[GeospatialTestManager] arRaycastManager is not assigned.");
            if (arPlaneManager == null) Debug.LogWarning("[GeospatialTestManager] arPlaneManager is not assigned.");
            if (modelPrefab == null) Debug.LogWarning("[GeospatialTestManager] modelPrefab is not assigned.");
            else
            {
                _instantiatedModel = Instantiate(modelPrefab);
                _instantiatedModel.SetActive(false); // Start inactive
            }

            if (alignButton == null) Debug.LogWarning("[GeospatialTestManager] alignButton is not assigned.");
            if (joystickControls == null) Debug.LogWarning("[GeospatialTestManager] joystickControls is not assigned.");
            if (infoText == null) Debug.LogWarning("[GeospatialTestManager] infoText is not assigned.");
            if (arSession == null) Debug.LogWarning("[GeospatialTestManager] arSession is not assigned.");

            if (arPlaneManager != null)
            {
                arPlaneManager.requestedDetectionMode = UnityEngine.XR.ARSubsystems.PlaneDetectionMode.Horizontal | UnityEngine.XR.ARSubsystems.PlaneDetectionMode.Vertical;
            }

            if (alignButton != null)
            {
                alignButton.onClick.AddListener(OnAlignButtonPressed);
            }

            MessageBus.Subscribe<GameStateChanged>(OnGameStateChanged);

            ChangeState(GameState.Testing);
        }

        void Update()
        {
            if (_currentState == GameState.Testing)
            {
                if (!_isModelPlaced)
                {
                    TryAutoPlaceModel();
                }
                else if (UnityEngine.InputSystem.Touchscreen.current != null && UnityEngine.InputSystem.Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                {
                    PlaceModelOnSurface(UnityEngine.InputSystem.Touchscreen.current.primaryTouch.position.ReadValue());
                }
            }
        }

        private void TryAutoPlaceModel()
        {
            if (arRaycastManager == null || arPlaneManager == null) return;

            // Attempt to raycast from the center of the screen
            Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);

            if (arRaycastManager.Raycast(screenCenter, _hits, UnityEngine.XR.ARSubsystems.TrackableType.PlaneWithinPolygon))
            {
                var hitPose = _hits[0].pose;
                if (_instantiatedModel != null)
                {
                    _instantiatedModel.transform.position = hitPose.position;
                    _instantiatedModel.transform.rotation = hitPose.rotation;
                    _instantiatedModel.SetActive(true);
                    infoText.text = "TESTING MODE: Model automatically placed. Tap to move.";
                    _isModelPlaced = true; // Model is placed
                }
            }
        }

        private void PlaceModelOnSurface(Vector2 touchPosition)
        {
            if (arRaycastManager.Raycast(touchPosition, _hits, UnityEngine.XR.ARSubsystems.TrackableType.PlaneWithinPolygon))
            {
                var hitPose = _hits[0].pose;
                if (_instantiatedModel != null)
                {
                    _instantiatedModel.transform.position = hitPose.position;
                    _instantiatedModel.transform.rotation = hitPose.rotation;
                    _instantiatedModel.SetActive(true);
                    infoText.text = "TESTING MODE: Model placed. Tap to move.";
                }
            }
        }

        private void OnDestroy()
        {
            MessageBus.Unsubscribe<GameStateChanged>(OnGameStateChanged);
        }

        private void OnGameStateChanged(GameStateChanged message)
        {
            _currentState = message.NewState;

            switch (_currentState)
            {
                case GameState.Testing:
                    EnterTestingMode();
                    break;
                case GameState.Alignment:
                    EnterAlignmentMode();
                    break;
            }
        }

        private void ChangeState(GameState newState)
        {
            MessageBus.Publish(new GameStateChanged(newState));
        }

        void EnterTestingMode()
        {
            _isModelPlaced = false; // Reset for auto-placement
            joystickControls.SetActive(true);
            infoText.text = "TESTING MODE: Looking for surface to place model...";
            if (_instantiatedModel != null) // Keep null check for safety in case instantiation failed or object was destroyed
            {
                _instantiatedModel.SetActive(false); // Hide model until placed
            }
            // Activate AR Camera and AR components for testing mode
            if (arCamera != null) arCamera.gameObject.SetActive(true);
            if (arRaycastManager != null) arRaycastManager.enabled = true;
            if (arPlaneManager != null) arPlaneManager.enabled = true;
            if (arSession != null) arSession.enabled = true;
        }

        void EnterAlignmentMode()
        {
            infoText.text = "ALIGNMENT MODE: Aligning model to real-world coordinates.";
            if (_instantiatedModel != null)
            {
                _instantiatedModel.SetActive(false);
            }
            // Ensure AR Camera is active and disable AR components not needed for alignment
            if (arCamera != null) arCamera.gameObject.SetActive(true);
            if (arRaycastManager != null) arRaycastManager.enabled = true;
            if (arPlaneManager != null) arPlaneManager.enabled = true;
            if (arSession != null) arSession.enabled = true;
        }

        void OnAlignButtonPressed()
        {
            ChangeState(GameState.Alignment);
        }
    }
}
