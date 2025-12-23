using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Google.XR.ARCoreExtensions;
using System.Collections.Generic;
using System.Linq;
using GeospatialTesting.Core;
using GeospatialTesting.Core.Interfaces;
using BTP.Data; // Added for BTP.Data.LogType

namespace GeospatialTesting
{
    public class GeospatialTestManager : MonoBehaviour, IGeospatialManager, IAlignmentUI, ILogManager
    {
        [Header("AR Components")]
        public ARRaycastManager arRaycastManager;
        public ARPlaneManager arPlaneManager;
        public ARAnchorManager arLocalAnchorManager;
        public AREarthManager arEarthManager;
        public ARAnchorManager arGeospatialAnchorManager;
        public Camera arCamera;

        [Header("Model Management")]
        public List<ModelConfiguration> availableModels;
        private Dictionary<string, ARAnchor> _placedModelAnchors = new Dictionary<string, ARAnchor>();
        private int _activeModelIndex = -1;
        private Vector3 _initialModelScale = Vector3.one;
        public Transform ActiveModel => _activeModelIndex != -1 && availableModels.Count > _activeModelIndex ? availableModels[_activeModelIndex].instantiatedObject.transform : null;

        [Header("Ground Plane Placement")]
        public GroundPlaneModelDropper groundPlaneModelDropper;

        [Header("UI Elements")]
        public Button alignButton;
        public Button backButton;
        public Button resetButton;
        public Button dropButton;
        public TMP_Dropdown modelSelectionDropdown;
        public TMP_Text infoText;
        public GameObject joystickControls;
        public Slider scaleSlider;
        public ConfirmationDialog confirmationDialog;

        private GameState _currentState = GameState.Idle;
        public AlignController _alignController; // Make sure this is assigned in Inspector

        void Start()
        {
            if (!RunDiagnostics()) 
            {
                this.enabled = false;
                return;
            }

            // Removed: _alignController = new AlignController(this, this);

            if (arEarthManager.EarthTrackingState == TrackingState.None || arEarthManager.EarthTrackingState == TrackingState.Limited)
            {
                GeospatialUIManager.Instance.UpdateStatus("Geospatial tracking not available. Falling back to ground-plane only mode.", StatusType.Warning, true);
                if (alignButton != null) alignButton.gameObject.SetActive(false);
            }

            InstantiateAndDisableModels();
            WireUpUI();
            InitializeDropdown();
            
            MessageBus.Subscribe<GameStateChanged>(OnGameStateChangedInternal);
            ChangeState(GameState.Testing);

#if UNITY_ANDROID
            if (AndroidMockLocationChecker.IsMockLocationEnabled())
            {
                GeospatialUIManager.Instance.UpdateStatus("WARNING: Mock Locations are enabled. This may cause inaccurate alignment.", StatusType.Warning, true);
            }
#endif
        }
        
        private void WireUpUI()
        {
            alignButton?.onClick.AddListener(OnAlignButtonPressed);
            resetButton?.onClick.AddListener(OnResetButtonPressed);
            dropButton?.onClick.AddListener(OnDropButtonPressed);
            backButton?.onClick.AddListener(OnBackButtonPressed);
            scaleSlider?.onValueChanged.AddListener(OnScaleSliderChanged);
        }

        private bool RunDiagnostics()
        {
            var missingFields = new List<string>();
            if (arRaycastManager == null) missingFields.Add("AR Raycast Manager");
            if (arPlaneManager == null) missingFields.Add("AR Plane Manager");
            if (arLocalAnchorManager == null) missingFields.Add("AR Local Anchor Manager");
            if (arEarthManager == null) missingFields.Add("AR Earth Manager");
            if (arGeospatialAnchorManager == null) missingFields.Add("AR Geospatial Anchor Manager");
            if (groundPlaneModelDropper == null) missingFields.Add("Ground Plane Model Dropper");
            if (alignButton == null) missingFields.Add("Align Button");
            if (backButton == null) missingFields.Add("Back Button");
            if (resetButton == null) missingFields.Add("Reset Button");
            if (dropButton == null) missingFields.Add("Drop Button");
            if (modelSelectionDropdown == null) missingFields.Add("Model Selection Dropdown");
            if (joystickControls == null) missingFields.Add("Joystick Controls");
            if (scaleSlider == null) missingFields.Add("Scale Slider");
            if (confirmationDialog == null) missingFields.Add("Confirmation Dialog");
            if (_alignController == null) missingFields.Add("Align Controller (Assign in Inspector)");

            if (GeospatialUIManager.Instance == null)
            {
                Debug.LogError("CRITICAL: GeospatialUIManager instance is not found. Cannot display errors.");
                CreateEmergencyErrorDisplay("CRITICAL: GeospatialUIManager not found.");
                return false;
            }

            if (missingFields.Count > 0)
            {
                string errorMessage = "CONFIGURATION ERROR: Missing fields in GeospatialTestManager:\n- " + string.Join("\n- ", missingFields);
                GeospatialUIManager.Instance.UpdateStatus(errorMessage, StatusType.Error);
                Debug.LogError(errorMessage);
                return false;
            }
            return true;
        }

        private void CreateEmergencyErrorDisplay(string message)
        {
            var canvasGo = new GameObject("EmergencyErrorCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

            var textGo = new GameObject("EmergencyErrorText");
            textGo.transform.SetParent(canvasGo.transform);
            var textComponent = textGo.AddComponent<TextMeshProUGUI>();
            textComponent.text = message;
            textComponent.color = Color.red;
            textComponent.fontSize = 24;
            textComponent.alignment = TextAlignmentOptions.Center;
            
            var rectTransform = textComponent.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0.1f, 0.1f);
            rectTransform.anchorMax = new Vector2(0.9f, 0.9f);
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }

        private void InstantiateAndDisableModels()
        {
            if (availableModels == null) return;
            foreach (var config in availableModels)
            {
                if (config.modelPrefab != null)
                {
                    config.instantiatedObject = Instantiate(config.modelPrefab, transform);
                    _initialModelScale = config.instantiatedObject.transform.localScale;
                    config.instantiatedObject.SetActive(false);
                }
                else
                {
                    Debug.LogError($"ModelConfiguration '{config.modelName}' has no prefab assigned.");
                }
            }
        }

        private void InitializeDropdown()
        {
            modelSelectionDropdown.ClearOptions();
            modelSelectionDropdown.AddOptions(new List<string> { "None" });

            if (availableModels != null && availableModels.Any())
            {
                modelSelectionDropdown.AddOptions(availableModels.Select(m => m.modelName).ToList());
                modelSelectionDropdown.onValueChanged.AddListener(OnModelSelectionChanged);
                modelSelectionDropdown.value = 1;
                OnModelSelectionChanged(1);
            }
            else
            {
                modelSelectionDropdown.onValueChanged.AddListener(OnModelSelectionChanged);
                OnModelSelectionChanged(0);
            }
        }

        private void OnGameStateChangedInternal(GameStateChanged message)
        {
            _currentState = message.NewState;
            UpdateUIButtonVisibility(message.NewState);

            switch (message.NewState)
            {
                case GameState.Testing:
                    EnterTestingMode();
                    break;
                case GameState.Alignment:
                    EnterAlignmentMode();
                    break;
                case GameState.ProcessingAlignment:
                case GameState.Idle:
                case GameState.Error:
                case GameState.TrackingLost:
                case GameState.ConnectionFailed:
                case GameState.AlignmentFailed_NotEnoughPoints:
                case GameState.AlignmentFailed_CollinearPoints:
                    DisableGroundPlanePlacement();
                    break;
            }
        }

        private void UpdateUIButtonVisibility(GameState newState)
        {
            bool isTesting = (newState == GameState.Testing);
            bool isAlignment = (newState == GameState.Alignment);
            bool isProcessing = (newState == GameState.ProcessingAlignment);
            bool modelIsSelected = _activeModelIndex != -1;
            bool modelIsPlaced = modelIsSelected && _placedModelAnchors.ContainsKey(availableModels[_activeModelIndex].modelName);

            alignButton.interactable = isTesting && modelIsPlaced;
            backButton.interactable = isAlignment || isProcessing;
            resetButton.interactable = (isTesting && modelIsPlaced) || isAlignment || (isTesting && modelSelectionDropdown.value == 0);
            dropButton.interactable = isTesting && modelIsSelected;
            modelSelectionDropdown.interactable = !isAlignment && !isProcessing;
            scaleSlider.interactable = isTesting && modelIsPlaced;
            joystickControls.SetActive(isTesting && modelIsPlaced);

            alignButton.gameObject.SetActive(true);
            backButton.gameObject.SetActive(true);
            resetButton.gameObject.SetActive(true);
            dropButton.gameObject.SetActive(true);
            scaleSlider.gameObject.SetActive(isTesting);
        }

        void OnGroundPlaneDropButtonPressed()
        {
            if (_activeModelIndex == -1)
            {
                GeospatialUIManager.Instance.UpdateStatus("Please select a model from the dropdown first.", StatusType.Warning);
                return;
            }
            
            if (groundPlaneModelDropper.TryGetPlacementPose(out Pose placementPose))
            {
                PlaceAndAnchorModel(placementPose);
                GeospatialUIManager.Instance.UpdateStatus($"'{availableModels[_activeModelIndex].modelName}' placed. Press 'Align' to proceed.", StatusType.Success);
            }
        }
        
        void OnDropButtonPressed()
        {
            if (_currentState == GameState.Testing)
            {
                OnGroundPlaneDropButtonPressed();
            }
            else if (_currentState == GameState.Alignment)
            {
                _alignController?.OnDropButtonPressed();
            }
        }

        private void PlaceAndAnchorModel(Pose pose)
        {
            if (_activeModelIndex == -1) return;
            string modelName = availableModels[_activeModelIndex].modelName;
            GameObject modelInstance = availableModels[_activeModelIndex].instantiatedObject;

            if (_placedModelAnchors.TryGetValue(modelName, out ARAnchor oldAnchor) && oldAnchor != null)
            {
                Destroy(oldAnchor.gameObject);
            }

            GameObject anchorGo = new GameObject($"{modelName}_Anchor");
            anchorGo.transform.SetPositionAndRotation(pose.position, pose.rotation);
            ARAnchor newAnchor = anchorGo.AddComponent<ARAnchor>();

            if (newAnchor == null)
            {
                Debug.LogError("Failed to create ARAnchor.");
                Destroy(anchorGo);
                return;
            }

            _placedModelAnchors[modelName] = newAnchor;
            modelInstance.transform.SetParent(newAnchor.transform, false);
            
            scaleSlider.value = 1;
            modelInstance.transform.localScale = _initialModelScale;
            AdjustModelToGround(modelInstance, _initialModelScale);
        }

        private void OnModelSelectionChanged(int dropdownIndex)
        {
            _activeModelIndex = dropdownIndex - 1;

            foreach (var config in availableModels)
            {
                if(config.instantiatedObject != null) config.instantiatedObject.SetActive(false);
            }

            if (_activeModelIndex != -1)
            {
                var selectedConfig = availableModels[_activeModelIndex];
                selectedConfig.instantiatedObject.SetActive(true);

                if (_placedModelAnchors.TryGetValue(selectedConfig.modelName, out ARAnchor anchor) && anchor != null)
                {
                    selectedConfig.instantiatedObject.transform.SetParent(anchor.transform, false);
                    selectedConfig.instantiatedObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                }
                else
                {
                    selectedConfig.instantiatedObject.transform.SetParent(transform, false);
                    selectedConfig.instantiatedObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                }
                
                GeospatialUIManager.Instance.UpdateStatus($"Selected '{selectedConfig.modelName}'. Find a surface to place it.", StatusType.Info);
                groundPlaneModelDropper?.EnablePlaneDetection();
            }
            else
            {
                GeospatialUIManager.Instance.UpdateStatus("Select a model from the dropdown.", StatusType.Info);
                groundPlaneModelDropper?.DisablePlaneDetection();
            }
            
            UpdateUIButtonVisibility(_currentState);
        }
        
        private void OnDestroy()
        {
            MessageBus.Unsubscribe<GameStateChanged>(OnGameStateChangedInternal);
            foreach (var config in availableModels)
                if(config.instantiatedObject != null) Destroy(config.instantiatedObject);
            
            foreach (var anchor in _placedModelAnchors.Values)
                if (anchor != null) Destroy(anchor.gameObject);
        }

        private void ChangeState(GameState newState)
        {
            MessageBus.Publish(new GameStateChanged(newState)); 
        }

        void EnterTestingMode()
        {
            if (_activeModelIndex != -1)
            {
                availableModels[_activeModelIndex].instantiatedObject.SetActive(true);
            }
            groundPlaneModelDropper?.EnablePlaneDetection();
            if(arPlaneManager != null) arPlaneManager.enabled = true;
            scaleSlider.value = 1;
        }

        void EnterAlignmentMode()
        {
            if (_activeModelIndex == -1 || !_placedModelAnchors.ContainsKey(availableModels[_activeModelIndex].modelName))
            {
                GeospatialUIManager.Instance.UpdateStatus("A model must be placed before alignment.", StatusType.Warning);
                ChangeState(GameState.Testing);
                return;
            }

            GameObject modelToAlign = availableModels[_activeModelIndex].instantiatedObject;
            
            if (_alignController != null)
            {
                _alignController.modelToAlign = modelToAlign.transform;
                _alignController.OnAlignButtonPressed();
            }
            else
            {
                GeospatialUIManager.Instance.UpdateStatus("AlignController not found in scene!", StatusType.Error);
                ChangeState(GameState.ConnectionFailed);
            }
            
            DisableGroundPlanePlacement();
        }

        private void DisableGroundPlanePlacement()
        {
            groundPlaneModelDropper?.DisablePlaneDetection();
            if(arPlaneManager != null) arPlaneManager.enabled = false;
        }

        void OnAlignButtonPressed()
        {
            if (_activeModelIndex != -1)
            {
                _initialModelScale = availableModels[_activeModelIndex].instantiatedObject.transform.localScale;
            }
            ChangeState(GameState.Alignment);
        }

        void OnBackButtonPressed()
        {
            if (_currentState == GameState.Alignment || _currentState == GameState.ProcessingAlignment)
            {
                if (_alignController != null)
                {
                    _alignController.OnGoBackButtonPressed();
                } 
                else 
                {
                    ChangeState(GameState.Testing);
                }
                 if (_activeModelIndex != -1)
                {
                    availableModels[_activeModelIndex].instantiatedObject.transform.localScale = _initialModelScale;
                }
            }
        }

        void OnResetButtonPressed()
        {
            if (confirmationDialog == null) 
            {
                Debug.LogError("Confirmation Dialog is not assigned in the Inspector!");
                return;
            }

            if (_currentState == GameState.Testing && modelSelectionDropdown.value == 0)
            {
                confirmationDialog.Show("This will reset all alignment data and points. Are you sure?", () =>
                {
                    Debug.Log("Triggering full recalibration.");
                    _alignController?.OnResetButtonPressed();
                    GeospatialUIManager.Instance.UpdateStatus("Recalibrating alignment process.", StatusType.Info);
                });
            }
            else if (_currentState == GameState.Testing && _activeModelIndex != -1 && _placedModelAnchors.ContainsKey(availableModels[_activeModelIndex].modelName))
            {
                string modelName = availableModels[_activeModelIndex].modelName;
                confirmationDialog.Show($"Are you sure you want to reset the placed model '{modelName}'?", () =>
                {
                    if (_placedModelAnchors.TryGetValue(modelName, out ARAnchor anchorToReset) && anchorToReset != null)
                    {
                        Destroy(anchorToReset.gameObject);
                        _placedModelAnchors.Remove(modelName);
                    }
                    
                    GameObject modelInstance = availableModels[_activeModelIndex].instantiatedObject;
                    modelInstance.transform.SetParent(transform, false);
                    modelInstance.SetActive(false);

                    modelSelectionDropdown.value = 0;
                    OnModelSelectionChanged(0);
                    
                    GeospatialUIManager.Instance.UpdateStatus($"Model '{modelName}' reset.", StatusType.Info);
                });
            }
            else if (_currentState == GameState.Alignment)
            {
                confirmationDialog.Show("Are you sure you want to discard all current alignment points?", () =>
                {
                    Debug.Log("Resetting alignment points.");
                    _alignController?.OnResetButtonPressed();
                });
            }
        }
        
        public Vector3 CalculateUnityOffsetFromGeoPoseDelta(GeoPose fromGeoPose, GeoPose toGeoPose)
        {
            if (arEarthManager == null || arGeospatialAnchorManager == null || arEarthManager.EarthTrackingState != TrackingState.Tracking)
            {
                Debug.LogWarning("AREarthManager not tracking, cannot calculate accurate GeoPose offset.");
                return Vector3.zero;
            }

            ARGeospatialAnchor fromAnchor = arGeospatialAnchorManager.AddAnchor(fromGeoPose.latitude, fromGeoPose.longitude, fromGeoPose.altitude, Quaternion.identity);
            ARGeospatialAnchor toAnchor = arGeospatialAnchorManager.AddAnchor(toGeoPose.latitude, toGeoPose.longitude, toGeoPose.altitude, Quaternion.identity);

            Vector3 offset = Vector3.zero;
            if (fromAnchor != null && toAnchor != null)
            {
                offset = toAnchor.transform.position - fromAnchor.transform.position;
                Destroy(fromAnchor.gameObject);
                Destroy(toAnchor.gameObject);
            }
            else
            {
                Debug.LogWarning($"Failed to create temporary anchors for offset calculation.");
            }
            return offset;
        }

        void OnScaleSliderChanged(float value)
        {
            if (ActiveModel != null)
            {
                Vector3 newScale = _initialModelScale * value;
                ActiveModel.localScale = newScale;
                AdjustModelToGround(ActiveModel.gameObject, newScale);
            }
        }

        private void AdjustModelToGround(GameObject modelInstance, Vector3 currentScale)
        {
            Renderer modelRenderer = modelInstance.GetComponentInChildren<Renderer>();
            if (modelRenderer != null)
            {
                float localYOffset = -modelRenderer.localBounds.min.y;
                modelInstance.transform.localPosition = new Vector3(0, localYOffset * currentScale.y, 0);
            }
            else
            {
                Debug.LogWarning($"No Renderer found on model {modelInstance.name} or its children to adjust to ground.");
            }
        }
        
        // IAlignmentUI and ILogManager implementations
        public void Log(string message, LogType logType = LogType.Info)
        {
            if (LogManager.Instance != null) LogManager.Instance.Log(message, logType);
            else Debug.Log($"[{logType}] {message}");
        }

        public void UpdateStatus(string message, StatusType type) => GeospatialUIManager.Instance.UpdateStatus(message, type);

        public void EndAlignmentProcess(GameState state) => ChangeState(state);

        public void SetAnchorColor(int anchorIndex, Color color)
        {
            if (_alignController != null && anchorIndex < _alignController._placedAnchors.Count)
            {
                var anchorRenderer = _alignController._placedAnchors[anchorIndex].GetComponent<Renderer>();
                if (anchorRenderer != null) anchorRenderer.material.color = color;
            }
        }
    }
}