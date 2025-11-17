
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace GeospatialTesting
{
    public class GeospatialTestManager : MonoBehaviour
    {
    [Header("AR Components")]
    public AlignController alignController;
    public DroneController droneController;
    public GameObject modelToPlace;
    public GameObject testingModelPrefab; // Clean prefab for testing mode
    public GameObject alignmentModelPrefab; // Prefab with survey points for alignment
    public ARRaycastManager arRaycastManager;
    public Camera arCamera;

        [Header("UI Elements")]
        public Button alignButton;
        public GameObject joystickControls;
        public TMP_Text infoText;

    private bool isTestingMode = true;
    private bool isModelPlacedForTesting = false;
    private GameObject _lastSelectedObject = null;
    private float _infoTextLockTime = 0f;
    private bool _infoTextLocked = false;

    void Start()
    {
        if (alignButton != null)
        {
            alignButton.onClick.AddListener(OnAlignButtonPressed);
        }

        // Start in testing mode with model active and placed in front of camera
        EnterTestingModeWithModel();

        // Initialize info text
        if (infoText != null)
        {
            infoText.text = "Testing Mode: Model placed in front of camera. Use joystick to move.";
        }
    }

    void Update()
    {
        // Check if info text lock has expired
        if (_infoTextLocked && Time.time >= _infoTextLockTime)
        {
            _infoTextLocked = false;
        }

        // Handle object selection in both testing and alignment modes
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            Vector2 touchPosition = Touchscreen.current.primaryTouch.position.ReadValue();
            if (!EventSystem.current.IsPointerOverGameObject(Touchscreen.current.primaryTouch.touchId.ReadValue()))
            {
                HandleSubObjectSelection(touchPosition);
            }
        }
        // Support mouse input for testing in editor
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !EventSystem.current.IsPointerOverGameObject())
        {
            Vector2 mousePosition = Mouse.current.position.ReadValue();
            HandleSubObjectSelection(mousePosition);
        }
    }

        void PlaceModelOnSurface(Vector2 touchPosition)
        {
            var hits = new System.Collections.Generic.List<ARRaycastHit>();
            if (arRaycastManager.Raycast(touchPosition, hits, TrackableType.PlaneWithinPolygon))
            {
                var hitPose = hits[0].pose;

                // Use testing model prefab if available, otherwise use the assigned modelToPlace
                if (testingModelPrefab != null)
                {
                    // Destroy existing model if any
                    if (modelToPlace != null)
                    {
                        Destroy(modelToPlace);
                    }
                    // Instantiate clean testing model
                    modelToPlace = Instantiate(testingModelPrefab, hitPose.position, hitPose.rotation);
                }
                else
                {
                    // Fallback to existing behavior
                    modelToPlace.transform.position = hitPose.position;
                    modelToPlace.transform.rotation = hitPose.rotation;
                    modelToPlace.SetActive(true);
                }

                isModelPlacedForTesting = true;

                // Enable drone controller for testing
                if (droneController != null)
                {
                    // DroneController doesn't have IsControllable property, just enable the script
                    droneController.enabled = true;
                }

                // Update info text
                if (infoText != null)
                {
                    infoText.text = "TESTING MODE: Model placed. Use joystick to move. Tap Align when ready.";
                }

                // Clear any previous selection
                _lastSelectedObject = null;
            }
        }

        void EnterTestingMode()
        {
            isTestingMode = true;
            isModelPlacedForTesting = false;

            // Show joystick, hide model initially
            if (joystickControls != null)
            {
                joystickControls.SetActive(true);
            }
            if (modelToPlace != null)
            {
                modelToPlace.SetActive(false);
            }

            // Disable alignment controller
            if (alignController != null)
            {
                alignController.enabled = false;
            }

            // Disable drone controller until model is placed
            if (droneController != null)
            {
                // DroneController doesn't have IsControllable property, just disable the script
                droneController.enabled = false;
            }

            // Reset any previous alignment state
            if (alignController != null)
            {
                alignController.ResetAlignment();
            }

            // Update info text
            if (infoText != null)
            {
                infoText.text = "TESTING MODE: Tap to place model.";
            }

            // Clear any previous selection
            _lastSelectedObject = null;
        }

        void EnterTestingModeWithModel()
        {
            isTestingMode = true;
            isModelPlacedForTesting = true; // Model is already "placed"

            // Show joystick
            if (joystickControls != null)
            {
                joystickControls.SetActive(true);
            }

            // Place model in front of camera
            if (modelToPlace != null)
            {
                // Position model 2 units in front of camera
                Camera mainCamera = Camera.main;
                if (mainCamera != null)
                {
                    Vector3 cameraForward = mainCamera.transform.forward;
                    cameraForward.y = 0; // Keep it at ground level
                    cameraForward.Normalize();

                    modelToPlace.transform.position = mainCamera.transform.position + cameraForward * 2f;
                    modelToPlace.transform.rotation = Quaternion.Euler(0, mainCamera.transform.eulerAngles.y, 0);
                }
                modelToPlace.SetActive(true);
            }

            // Disable alignment controller
            if (alignController != null)
            {
                alignController.enabled = false;
            }

            // Enable drone controller immediately since model is placed
            if (droneController != null)
            {
                droneController.enabled = true;
            }

            // Reset any previous alignment state
            if (alignController != null)
            {
                alignController.ResetAlignment();
            }

            // Clear any previous selection
            _lastSelectedObject = null;
        }

        void EnterAlignmentMode()
        {
            isTestingMode = false;

            // Show joystick but disable model control during alignment
            if (joystickControls != null)
            {
                joystickControls.SetActive(true);
            }

            // Replace testing model with alignment model if available
            if (alignmentModelPrefab != null && modelToPlace != null)
            {
                Vector3 currentPosition = modelToPlace.transform.position;
                Quaternion currentRotation = modelToPlace.transform.rotation;

                // Destroy testing model
                Destroy(modelToPlace);

                // Instantiate alignment model with survey points
                modelToPlace = Instantiate(alignmentModelPrefab, currentPosition, currentRotation);

                // Update alignController to use the new model
                if (alignController != null)
                {
                    alignController.modelToAlign = modelToPlace.transform;
                    // Set up survey points from the new model
                    Transform[] surveyPoints = new Transform[3];
                    // Assuming the alignment prefab has children named "SurveyPoint1", "SurveyPoint2", "SurveyPoint3"
                    surveyPoints[0] = modelToPlace.transform.Find("SurveyPoint1");
                    surveyPoints[1] = modelToPlace.transform.Find("SurveyPoint2");
                    surveyPoints[2] = modelToPlace.transform.Find("SurveyPoint3");

                    if (surveyPoints[0] != null && surveyPoints[1] != null && surveyPoints[2] != null)
                    {
                        alignController.modelSurveyPoints = new System.Collections.Generic.List<Transform>(surveyPoints);
                    }
                }
            }

            // Enable alignment controller
            if (alignController != null)
            {
                alignController.enabled = true;
                // Don't reset here - let the alignment process handle it
            }

            // Disable drone controller during alignment - model should not be controllable by joystick
            if (droneController != null)
            {
                droneController.enabled = false;
            }

            // Update info text only if not locked
            if (infoText != null && !_infoTextLocked)
            {
                infoText.text = "ALIGNMENT MODE: Model will be positioned automatically. Press Back to return to testing.";
            }

            // Clear any previous selection
            _lastSelectedObject = null;
        }

        void OnAlignButtonPressed()
        {
            // Model is always "placed" in our new setup, so proceed directly
            EnterAlignmentMode();
        }

        void HandleSubObjectSelection(Vector2 touchPosition)
        {
            Ray ray = arCamera.ScreenPointToRay(touchPosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                // Check if tapping on the model itself in testing mode for selection
                if (isTestingMode && modelToPlace != null && (hit.collider.gameObject == modelToPlace || hit.collider.transform.IsChildOf(modelToPlace.transform)))
                {
                    // Handle model selection/deselection
                    if (modelToPlace == _lastSelectedObject)
                    {
                        // Deselect model
                        SelectableObjectInfo modelSelectable = modelToPlace.GetComponent<SelectableObjectInfo>();
                        if (modelSelectable != null)
                        {
                            modelSelectable.OnDeselect();
                        }
                        _lastSelectedObject = null;

                        // Update info text
                        if (infoText != null)
                        {
                            infoText.text = "TESTING MODE: Model deselected. Use joystick to move. Tap Align when ready.";
                        }
                    }
                    else
                    {
                        // Deselect previous selection
                        if (_lastSelectedObject != null)
                        {
                            SelectableObjectInfo prevSelectable = _lastSelectedObject.GetComponent<SelectableObjectInfo>();
                            if (prevSelectable != null)
                            {
                                prevSelectable.OnDeselect();
                            }
                        }

                        // Select model
                        SelectableObjectInfo modelSelectable = modelToPlace.GetComponent<SelectableObjectInfo>();
                        if (modelSelectable != null)
                        {
                            modelSelectable.OnSelect();
                        }
                        _lastSelectedObject = modelToPlace;

                        // Update info text with model info and lock for 10 seconds
                        if (infoText != null)
                        {
                            infoText.text = $"TESTING MODE: {modelSelectable?.GetInfoText() ?? "Model selected"}. Use joystick to move. Tap Align when ready.";
                            _infoTextLocked = true;
                            _infoTextLockTime = Time.time + 10f;
                        }
                    }

                    // Update centralized UI manager
                    if (GeospatialUIManager.Instance != null)
                    {
                        if (_lastSelectedObject != null)
                        {
                            SelectableObjectInfo modelSelectable = modelToPlace.GetComponent<SelectableObjectInfo>();
                            if (modelSelectable != null)
                            {
                                GeospatialUIManager.Instance.UpdateStatus($"Selected: {modelSelectable.objectName} - {modelSelectable.description}", false);
                            }
                        }
                        else
                        {
                            GeospatialUIManager.Instance.UpdateStatus("Tap on model or underground utilities to select them");
                        }
                    }
                }
                else
                {
                    // Handle other selectable objects
                    SelectableObjectInfo selectable = hit.collider.GetComponent<SelectableObjectInfo>();
                    if (selectable != null)
                    {
                        // Handle selection/deselection
                        if (selectable.gameObject == _lastSelectedObject)
                        {
                            // Deselect if clicking the same object
                            selectable.OnDeselect();
                            _lastSelectedObject = null;

                            // Update info text
                            if (infoText != null)
                            {
                                string modeText = isTestingMode ? "TESTING MODE" : "ALIGNMENT MODE";
                                infoText.text = $"{modeText}: Tap on model or underground utilities to select them.";
                            }
                        }
                        else
                        {
                            // Deselect previous selection
                            if (_lastSelectedObject != null)
                            {
                                SelectableObjectInfo prevSelectable = _lastSelectedObject.GetComponent<SelectableObjectInfo>();
                                if (prevSelectable != null)
                                {
                                    prevSelectable.OnDeselect();
                                }
                            }

                            // Select new object
                            selectable.OnSelect();
                            _lastSelectedObject = selectable.gameObject;

                            // Update info text with selected object info and lock for 10 seconds
                            if (infoText != null)
                            {
                                string modeText = isTestingMode ? "TESTING MODE" : "ALIGNMENT MODE";
                                infoText.text = $"{modeText}: {selectable.GetInfoText()}";
                                _infoTextLocked = true;
                                _infoTextLockTime = Time.time + 10f;
                            }
                        }

                        // Also update the centralized UI manager
                        if (GeospatialUIManager.Instance != null)
                        {
                            if (_lastSelectedObject != null)
                            {
                                GeospatialUIManager.Instance.UpdateStatus($"Selected: {selectable.objectName} - {selectable.description}", false);
                            }
                            else
                            {
                                GeospatialUIManager.Instance.UpdateStatus("Tap on model or underground utilities to select them");
                            }
                        }
                    }
                }
            }
        }
    }
}
