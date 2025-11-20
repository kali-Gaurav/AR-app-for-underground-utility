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

        [Header("Model Management")]
        public GameObject modelRootPrefab; // Main building model
        public GameObject floorUtilitiesPrefab; // Floor and wall utilities for testing
        private GameObject _currentModel;
        private string _selectedModelName = "Model Root (Main Building)";
        private Dictionary<int, string> _testingModelRegistry = new Dictionary<int, string>();


        [Header("Scaling (Testing Mode Only)")]
        [SerializeField]
        private float initialScale = 0.1f;
        [SerializeField]
        private float minScale = 0.05f;
        [SerializeField]
        private float maxScale = 2.0f;
        private float _currentScale = 0.1f;

        [Header("UI Elements")]
        public Button alignButton;
        public GameObject joystickControls;
        public TMP_Text infoText;
        public TMP_Dropdown modelSelectionDropdown;
        public Slider scaleSlider;
        public TextMeshProUGUI scaleValueText;


        private GameState _currentState;
        private List<ARRaycastHit> _hits = new List<ARRaycastHit>();
        private bool _isModelPlaced = false;

        void Start()
        {
            if (arRaycastManager == null) Debug.LogWarning("[GeospatialTestManager] arRaycastManager is not assigned.");
            if (arPlaneManager == null) Debug.LogWarning("[GeospatialTestManager] arPlaneManager is not assigned.");
            if (modelRootPrefab == null) Debug.LogWarning("[GeospatialTestManager] modelRootPrefab is not assigned.");
            if (floorUtilitiesPrefab == null) Debug.LogWarning("[GeospatialTestManager] floorUtilitiesPrefab is not assigned.");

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

            // --- Setup Testing Mode UI ---
            _testingModelRegistry[0] = "Model Root (Main Building)";
            _testingModelRegistry[1] = "Floor Utilities (Walls & Floor)";

            modelSelectionDropdown.ClearOptions();
            modelSelectionDropdown.AddOptions(new List<string> { "Model Root (Main Building)", "Floor Utilities (Walls & Floor)" });

            modelSelectionDropdown.onValueChanged.AddListener(OnModelSelectionChanged);
            scaleSlider.onValueChanged.AddListener(OnScaleSliderChanged);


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

        private void OnModelSelectionChanged(int selectionIndex)
        {
            if (!_testingModelRegistry.ContainsKey(selectionIndex)) return;

            string selectedModelName = _testingModelRegistry[selectionIndex];
            SelectModel(selectedModelName);

            // Update the slider to reflect the saved scale for this model
            float savedScale = GetSavedScale();
            scaleSlider.value = savedScale;
            UpdateScaleValueText(savedScale);

            Debug.Log($"GeospatialTestManager: Set model to {selectedModelName}");
        }

        private void OnScaleSliderChanged(float newScale)
        {
            UpdateScale(newScale);
            UpdateScaleValueText(newScale);
        }

        private void UpdateScaleValueText(float scale)
        {
            if (scaleValueText != null)
            {
                scaleValueText.text = $"Scale: {scale:F2}";
            }
        }

        public float GetSavedScale()
        {
            if (string.IsNullOrEmpty(_selectedModelName)) return initialScale;
            // Use the prefab's name as a unique key for PlayerPrefs
            return PlayerPrefs.GetFloat($"ModelScale_{_selectedModelName}", initialScale);
        }

        public void UpdateScale(float newScale)
        {
            _currentScale = newScale;
            if (_currentModel != null)
            {
                _currentModel.transform.localScale = Vector3.one * newScale;
                // Save the new scale to PlayerPrefs
                PlayerPrefs.SetFloat($"ModelScale_{_selectedModelName}", newScale);
            }
        }


        private void TryAutoPlaceModel()
        {
            if (arRaycastManager == null || arPlaneManager == null || _currentModel == null) return;

            // Attempt to raycast from the center of the screen
            Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);

            if (arRaycastManager.Raycast(screenCenter, _hits, UnityEngine.XR.ARSubsystems.TrackableType.PlaneWithinPolygon))
            {
                var hitPose = _hits[0].pose;
                PlaceModelAt(hitPose.position, hitPose.rotation);
                infoText.text = $"TESTING MODE: {_selectedModelName} automatically placed. Tap to move.";
                _isModelPlaced = true;
            }
        }

        private void PlaceModelOnSurface(Vector2 touchPosition)
        {
            if (arRaycastManager.Raycast(touchPosition, _hits, UnityEngine.XR.ARSubsystems.TrackableType.PlaneWithinPolygon))
            {
                var hitPose = _hits[0].pose;
                PlaceModelAt(hitPose.position, hitPose.rotation);
                infoText.text = $"TESTING MODE: {_selectedModelName} placed. Tap to move.";
            }
        }

        private void PlaceModelAt(Vector3 position, Quaternion rotation)
        {
            if (_currentModel != null)
            {
                _currentModel.transform.position = position;
                _currentModel.transform.rotation = rotation;
                _currentModel.transform.localScale = Vector3.one * _currentScale;
                _currentModel.SetActive(true);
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
            infoText.text = $"TESTING MODE: Select model and look for surface to place {_selectedModelName}...";

            if (_currentModel != null)
            {
                _currentModel.SetActive(false); // Hide model until placed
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
            if (_currentModel != null)
            {
                _currentModel.SetActive(false);
            }
            // Ensure AR Camera is active and disable AR components not needed for alignment
            if (arCamera != null) arCamera.gameObject.SetActive(true);
            if (arRaycastManager != null) arRaycastManager.enabled = true;
            if (arPlaneManager != null) arPlaneManager.enabled = true;
            if (arSession != null) arSession.enabled = true;
        }

        private void SelectModel(string modelName)
        {
            // Clean up previous model
            if (_currentModel != null)
            {
                Destroy(_currentModel);
                _currentModel = null;
            }

            _selectedModelName = modelName;
            _currentScale = GetSavedScale();

            GameObject prefabToUse = null;
            if (modelName == "Model Root (Main Building)")
            {
                prefabToUse = modelRootPrefab;
            }
            else if (modelName == "Floor Utilities (Walls & Floor)")
            {
                prefabToUse = floorUtilitiesPrefab;
            }

            if (prefabToUse != null)
            {
                _currentModel = Instantiate(prefabToUse);
                _currentModel.transform.localScale = Vector3.one * _currentScale;
                _currentModel.SetActive(false);
                Debug.Log($"[GeospatialTestManager] Selected model: {modelName}");
            }
            else
            {
                Debug.LogError($"[GeospatialTestManager] No prefab found for model: {modelName}");
            }
        }

        /// <summary>
        /// Scales the current model (only works in testing mode).
        /// </summary>
        public void ScaleModel(float newScale)
        {
            if (_currentState != GameState.Testing) return;

            _currentScale = Mathf.Clamp(newScale, minScale, maxScale);

            if (_currentModel != null)
            {
                _currentModel.transform.localScale = Vector3.one * _currentScale;
            }

            Debug.Log($"[GeospatialTestManager] Model scaled to {_currentScale:F3}");
        }

        /// <summary>
        /// Gets the current model scale.
        /// </summary>
        public float GetCurrentScale()
        {
            return _currentScale;
        }

        void OnAlignButtonPressed()
        {
            ChangeState(GameState.Alignment);
        }
    }
}
