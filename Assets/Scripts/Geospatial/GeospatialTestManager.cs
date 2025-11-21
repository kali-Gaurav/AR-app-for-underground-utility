using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.ARFoundation;
using System.Collections.Generic;
using System.Linq; // Added for Dictionary operations

namespace GeospatialTesting
{
    [System.Serializable]
    public struct ModelConfiguration
    {
        public string modelName;
        public GameObject modelPrefab;
    }

    public class GeospatialTestManager : MonoBehaviour
    {
        [Header("AR Components")]
        public ARRaycastManager arRaycastManager;
        public ARPlaneManager arPlaneManager;
        public Camera arCamera;
        public ARSession arSession;

        [Header("Model Management")]
        public List<ModelConfiguration> availableModels;
        // Changed from _currentModel to store multiple placed models
        private Dictionary<string, GameObject> _placedModels = new Dictionary<string, GameObject>();
        private string _selectedModelName; // Currently selected model name
        private string _activeModelKey; // Key of the currently active/manipulated model




        [Header("Scaling (Testing Mode Only)")]
        [SerializeField]
        private float initialScale = 0.5f;
        [SerializeField]
        private float minScale = 0.1f;
        [SerializeField]
        private float maxScale = 3.0f;
        // _currentScale now refers to the scale of the currently selected model
        private float _currentScale = 0.5f;

        [Header("UI Elements")]
        public Button alignButton;
        public Button backButton;
        public Button resetButton;
        public GameObject joystickControls;
        public TMP_Text infoText;
        public TMP_Dropdown modelSelectionDropdown;
        public Slider scaleSlider;
        public TextMeshProUGUI scaleValueText;


        private GameState _currentState;
        private List<ARRaycastHit> _hits = new List<ARRaycastHit>();
        // _isModelPlaced now refers to whether the _activeModelKey model has been placed
        private bool _activeModelPlaced = false;

        void Start()
        {
            if (arRaycastManager == null) Debug.LogWarning("[GeospatialTestManager] arRaycastManager is not assigned.");
            if (arPlaneManager == null) Debug.LogWarning("[GeospatialTestManager] arPlaneManager is not assigned.");
            if (availableModels == null || availableModels.Count == 0) Debug.LogError("[GeospatialTestManager] No models configured in availableModels list!");
            if (arCamera == null) arCamera = Camera.main;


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
            if (resetButton != null)
            {
                resetButton.onClick.AddListener(OnResetButtonPressed);
            }

            // --- Setup Testing Mode UI ---
            modelSelectionDropdown.ClearOptions();
            modelSelectionDropdown.AddOptions(availableModels.Select(m => m.modelName).ToList());

            modelSelectionDropdown.onValueChanged.AddListener(OnModelSelectionChanged);
            
            // Configure scale slider
            scaleSlider.minValue = minScale;
            scaleSlider.maxValue = maxScale;
            scaleSlider.onValueChanged.AddListener(OnScaleSliderChanged);

            MessageBus.Subscribe<GameStateChanged>(OnGameStateChanged);

            // Initialize with the first model selected
            if (modelSelectionDropdown.options.Count > 0)
            {
                OnModelSelectionChanged(modelSelectionDropdown.value);
            }

            ChangeState(GameState.Testing);
        }

        void Update()
        {
            if (UnityEngine.InputSystem.Touchscreen.current == null || !UnityEngine.InputSystem.Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                return; // No tap, do nothing.
            }
            
            // A tap occurred, check if it was on an existing model object first.
            Ray ray = arCamera.ScreenPointToRay(UnityEngine.InputSystem.Touchscreen.current.primaryTouch.position.ReadValue());
            if (Physics.Raycast(ray, out _, 100.0f, LayerMask.GetMask("Model")))
            {
                // The tap hit an existing model part. The ObjectInteractionManager will handle it.
                // We do nothing here to prevent re-placing the model.
                return;
            }

            // If the tap was not on a model, proceed with placement logic.
            if (_currentState == GameState.Testing && _activeModelPlaced)
            {
                PlaceModelOnSurface(UnityEngine.InputSystem.Touchscreen.current.primaryTouch.position.ReadValue());
            }
            else if (_currentState == GameState.Alignment)
            {
                PlaceModelOnSurface(UnityEngine.InputSystem.Touchscreen.current.primaryTouch.position.ReadValue());
            }
        }

        private void OnModelSelectionChanged(int selectionIndex)
        {
            if (selectionIndex < 0 || selectionIndex >= availableModels.Count) return;

            string newlySelectedModelName = availableModels[selectionIndex].modelName;

            // If there was a previously active model, deactivate it
            if (!string.IsNullOrEmpty(_activeModelKey) && _placedModels.ContainsKey(_activeModelKey) && _placedModels[_activeModelKey] != null)
            {
                _placedModels[_activeModelKey].SetActive(false);
            }

            _selectedModelName = newlySelectedModelName;
            _activeModelKey = newlySelectedModelName; // Set the newly selected model as active

            // Now, either activate an existing instance or create a new one
            if (_placedModels.ContainsKey(_activeModelKey))
            {
                _currentScale = GetSavedScale(); // Load scale for the existing model
                _placedModels[_activeModelKey].transform.localScale = Vector3.one * _currentScale;
                _placedModels[_activeModelKey].SetActive(true);
                // Mark as placed if we're switching to an already placed model
                _activeModelPlaced = true;
            }
            else
            {
                // New model, mark as not yet placed in the scene
                _activeModelPlaced = false;
                // _currentScale will be initialScale when GetSavedScale is called if not found
                _currentScale = GetSavedScale();
                 TryAutoPlaceModel(); // Attempt to place the new model immediately
            }

            // Update the slider to reflect the saved scale for this model
            scaleSlider.value = _currentScale;
            UpdateScaleValueText(_currentScale);

            Debug.Log($"GeospatialTestManager: Selected model: {newlySelectedModelName}");
            infoText.text = $"TESTING MODE: Selected '{newlySelectedModelName}'. Look for a surface to place it.";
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
            // Use _activeModelKey for PlayerPrefs key
            if (string.IsNullOrEmpty(_activeModelKey)) return initialScale;
            return PlayerPrefs.GetFloat($"ModelScale_{_activeModelKey}", initialScale);
        }

        public void UpdateScale(float newScale)
        {
            _currentScale = newScale;
            if (_placedModels.ContainsKey(_activeModelKey) && _placedModels[_activeModelKey] != null)
            {
                _placedModels[_activeModelKey].transform.localScale = Vector3.one * newScale;
                // Save the new scale to PlayerPrefs for the active model
                PlayerPrefs.SetFloat($"ModelScale_{_activeModelKey}", newScale);
            }
        }


        private void TryAutoPlaceModel()
        {
            // Only auto-place the active model if it hasn't been placed yet
            if (arRaycastManager == null || arPlaneManager == null || _placedModels.ContainsKey(_activeModelKey)) return;

            GameObject prefabToUse = GetPrefabForSelectedModel();
            if (prefabToUse == null) return;

            Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);

            if (arRaycastManager.Raycast(screenCenter, _hits, UnityEngine.XR.ARSubsystems.TrackableType.PlaneWithinPolygon))
            {
                var hitPose = _hits[0].pose;
                PlaceModelAt(hitPose.position, hitPose.rotation, prefabToUse);
                infoText.text = $"TESTING MODE: '{_activeModelKey}' automatically placed. Tap to move.";
                _activeModelPlaced = true;
            }
        }

        private void PlaceModelOnSurface(Vector2 touchPosition)
        {
            GameObject prefabToUse = GetPrefabForSelectedModel();
            if (arRaycastManager.Raycast(touchPosition, _hits, UnityEngine.XR.ARSubsystems.TrackableType.PlaneWithinPolygon))
            {
                var hitPose = _hits[0].pose;
                PlaceModelAt(hitPose.position, hitPose.rotation, prefabToUse);
                infoText.text = $"TESTING MODE: '{_activeModelKey}' placed. Tap to move.";
                _activeModelPlaced = true;
            }
        }

        private GameObject GetPrefabForSelectedModel()
        {
            return GetPrefabForSelectedModel(_activeModelKey);
        }

        private GameObject GetPrefabForSelectedModel(string modelKey)
        {
            if (string.IsNullOrEmpty(modelKey)) return null;
            
            foreach (var modelConfig in availableModels)
            {
                if (modelConfig.modelName == modelKey)
                {
                    return modelConfig.modelPrefab;
                }
            }
            Debug.LogWarning($"[GeospatialTestManager] No prefab found for model name: {modelKey}");
            return null;
        }

        private void PlaceModelAt(Vector3 position, Quaternion rotation, GameObject prefabToUse)
        {
            GameObject modelInstance;
            if (_placedModels.ContainsKey(_activeModelKey))
            {
                modelInstance = _placedModels[_activeModelKey];
                modelInstance.transform.SetPositionAndRotation(position, rotation);
            }
            else
            {
                modelInstance = Instantiate(prefabToUse, position, rotation);
                _placedModels.Add(_activeModelKey, modelInstance);
                // Set layer for the new instance and all its children
                SetLayerRecursively(modelInstance, LayerMask.NameToLayer("Model"));
            }

            modelInstance.transform.localScale = Vector3.one * _currentScale;
            modelInstance.SetActive(true);
        }

        private void SetLayerRecursively(GameObject obj, int newLayer)
        {
            if (obj == null) return;
            
            obj.layer = newLayer;

            foreach (Transform child in obj.transform)
            {
                if (child == null) continue;
                SetLayerRecursively(child.gameObject, newLayer);
            }
        }

        private void OnDestroy()
        {
            MessageBus.Unsubscribe<GameStateChanged>(OnGameStateChanged);
            // Clean up all placed models when the manager is destroyed
            foreach (var modelEntry in _placedModels)
            {
                if (modelEntry.Value != null)
                {
                    Destroy(modelEntry.Value);
                }
            }
            _placedModels.Clear();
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
            // When entering testing mode, ensure the currently active model (if any) is visible
            // and all others are hidden.
            foreach (var modelEntry in _placedModels)
            {
                modelEntry.Value.SetActive(modelEntry.Key == _activeModelKey);
            }

            joystickControls.SetActive(true);
            infoText.text = $"TESTING MODE: Selected '{_activeModelKey}'. Look for surface to place it.";

            // Save alignment when exiting to Testing mode
            SaveAlignment();

            // Activate AR Camera and AR components for testing mode
            if (arCamera != null) arCamera.gameObject.SetActive(true);
            if (arRaycastManager != null) arRaycastManager.enabled = true;
            if (arPlaneManager != null) arPlaneManager.enabled = true;
            if (arSession != null) arSession.enabled = true;
        }

        void EnterAlignmentMode()
        {
            infoText.text = "ALIGNMENT MODE: Aligning model to real-world coordinates.";
            // In alignment mode, always use the "Model Root (Main Building)" model
            string alignmentModelKey = "Model Root (Main Building)";

            // Set active model key for alignment operations
            _activeModelKey = alignmentModelKey;

            // Ensure the alignment model is instantiated if not already
            if (!_placedModels.ContainsKey(alignmentModelKey))
            {
                GameObject prefabToUse = GetPrefabForSelectedModel(alignmentModelKey);
                if (prefabToUse != null)
                {
                    GameObject modelInstance = Instantiate(prefabToUse, Vector3.zero, Quaternion.identity);
                    _placedModels.Add(alignmentModelKey, modelInstance);
                    _currentScale = GetSavedScale();
                    modelInstance.transform.localScale = Vector3.one * _currentScale;
                }
            }
            else
            {
                _currentScale = GetSavedScale();
            }

            // Activate only the alignment model
            foreach (var modelEntry in _placedModels)
            {
                modelEntry.Value.SetActive(modelEntry.Key == alignmentModelKey);
            }

            // Update UI for the alignment model
            scaleSlider.value = _currentScale;
            UpdateScaleValueText(_currentScale);

            // Ensure AR Camera is active and enable AR components for alignment
            if (arCamera != null) arCamera.gameObject.SetActive(true);
            if (arRaycastManager != null) arRaycastManager.enabled = true;
            if (arPlaneManager != null) arPlaneManager.enabled = true;
            if (arSession != null) arSession.enabled = true;
        }

        // Renamed and modified from previous SelectModel. This method will now handle
        // activating/deactivating models and setting the current scale.
        private void SelectModelInternal(string modelName)
        {
            // Hide the previously active model, if any
            if (!string.IsNullOrEmpty(_activeModelKey) && _placedModels.ContainsKey(_activeModelKey))
            {
                _placedModels[_activeModelKey].SetActive(false);
            }

            _selectedModelName = modelName;
            _activeModelKey = modelName; // Set the newly selected model as active

            // Now, either activate an existing instance or instantiate a new one
            if (_placedModels.ContainsKey(_activeModelKey))
            {
                // If already placed, load its scale and activate
                _currentScale = GetSavedScale();
                _placedModels[_activeModelKey].transform.localScale = Vector3.one * _currentScale;
                _placedModels[_activeModelKey].SetActive(true);
                _activeModelPlaced = true; // Mark as placed
            }
            else
            {
                // If not placed, ensure scale is loaded and mark as not yet placed
                _currentScale = GetSavedScale(); // This will load initialScale if not saved
                _activeModelPlaced = false; // Mark as not yet placed
            }

            // Update UI elements based on the newly selected model's scale
            scaleSlider.value = _currentScale;
            UpdateScaleValueText(_currentScale);

            Debug.Log($"[GeospatialTestManager] Selected model: {modelName}");
            infoText.text = $"TESTING MODE: Selected '{modelName}'. Look for a surface to place it.";
        }

        /// <summary>
        /// Scales the currently active model (only works in testing mode).
        /// </summary>
        public void ScaleModel(float newScale)
        {
            if (_currentState != GameState.Testing) return;

            _currentScale = Mathf.Clamp(newScale, minScale, maxScale);

            if (_placedModels.ContainsKey(_activeModelKey) && _placedModels[_activeModelKey] != null)
            {
                _placedModels[_activeModelKey].transform.localScale = Vector3.one * _currentScale;
                // Save the new scale to PlayerPrefs for the active model
                PlayerPrefs.SetFloat($"ModelScale_{_activeModelKey}", _currentScale);
            }

            Debug.Log($"[GeospatialTestManager] Model scaled to {_currentScale:F3}");
        }

        /// <summary>
        /// Gets the current scale of the active model.
        /// </summary>
        public float GetCurrentScale()
        {
            return _currentScale;
        }

        public void DisableAllModels()
        {
            foreach (var modelEntry in _placedModels)
            {
                if (modelEntry.Value != null)
                {
                    modelEntry.Value.SetActive(false);
                }
            }
        }

        void OnAlignButtonPressed()
        {
            // Save current alignment before switching to Alignment mode
            SaveAlignment();
            ChangeState(GameState.Alignment);
        }

        void OnResetButtonPressed()
        {
            // Load saved alignment without saving current
            LoadAlignment();
            infoText.text = "ALIGNMENT MODE: Realigned to saved position.";
        }

        private void SaveAlignment()
        {
            if (string.IsNullOrEmpty(_activeModelKey) || !_placedModels.ContainsKey(_activeModelKey)) return;

            GameObject model = _placedModels[_activeModelKey];
            if (model == null) return;

            // Save position
            PlayerPrefs.SetFloat($"AlignmentPosX_{_activeModelKey}", model.transform.position.x);
            PlayerPrefs.SetFloat($"AlignmentPosY_{_activeModelKey}", model.transform.position.y);
            PlayerPrefs.SetFloat($"AlignmentPosZ_{_activeModelKey}", model.transform.position.z);

            // Save rotation
            PlayerPrefs.SetFloat($"AlignmentRotX_{_activeModelKey}", model.transform.rotation.x);
            PlayerPrefs.SetFloat($"AlignmentRotY_{_activeModelKey}", model.transform.rotation.y);
            PlayerPrefs.SetFloat($"AlignmentRotZ_{_activeModelKey}", model.transform.rotation.z);
            PlayerPrefs.SetFloat($"AlignmentRotW_{_activeModelKey}", model.transform.rotation.w);

            // Save scale
            PlayerPrefs.SetFloat($"AlignmentScale_{_activeModelKey}", model.transform.localScale.x); // Assuming uniform scale

            PlayerPrefs.Save();
            Debug.Log($"[GeospatialTestManager] Alignment saved for {_activeModelKey}");
        }

        private void LoadAlignment()
        {
            if (string.IsNullOrEmpty(_activeModelKey) || !_placedModels.ContainsKey(_activeModelKey)) return;

            GameObject model = _placedModels[_activeModelKey];
            if (model == null) return;

            // Load position
            Vector3 pos = new Vector3(
                PlayerPrefs.GetFloat($"AlignmentPosX_{_activeModelKey}", model.transform.position.x),
                PlayerPrefs.GetFloat($"AlignmentPosY_{_activeModelKey}", model.transform.position.y),
                PlayerPrefs.GetFloat($"AlignmentPosZ_{_activeModelKey}", model.transform.position.z)
            );

            // Load rotation
            Quaternion rot = new Quaternion(
                PlayerPrefs.GetFloat($"AlignmentRotX_{_activeModelKey}", model.transform.rotation.x),
                PlayerPrefs.GetFloat($"AlignmentRotY_{_activeModelKey}", model.transform.rotation.y),
                PlayerPrefs.GetFloat($"AlignmentRotZ_{_activeModelKey}", model.transform.rotation.z),
                PlayerPrefs.GetFloat($"AlignmentRotW_{_activeModelKey}", model.transform.rotation.w)
            );

            // Load scale
            float scale = PlayerPrefs.GetFloat($"AlignmentScale_{_activeModelKey}", model.transform.localScale.x);

            model.transform.SetPositionAndRotation(pos, rot);
            model.transform.localScale = Vector3.one * scale;

            // Update current scale
            _currentScale = scale;
            scaleSlider.value = _currentScale;
            UpdateScaleValueText(_currentScale);

            Debug.Log($"[GeospatialTestManager] Alignment loaded for {_activeModelKey}");
        }
    }
}
