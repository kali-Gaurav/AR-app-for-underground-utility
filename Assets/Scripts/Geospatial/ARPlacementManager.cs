using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(ARRaycastManager))]
public class ARPlacementManager : MonoBehaviour
{
    [Header("Config")]
    // List of prefabs available for placement (2 models)
    [SerializeField] private List<GameObject> placeablePrefabs = new List<GameObject>();

    // The prefab currently selected to be spawned
    [SerializeField] private GameObject placeablePrefab;
    
    // Internal tracking
    private GameObject currentPlacedModel;
    private bool _isModelPlaced = false; // Flag to ensure only one model is placed
    private Dictionary<string, float> savedScales = new Dictionary<string, float>();

    // AR Components
    private ARRaycastManager raycastManager;
    private ARAnchorManager arAnchorManager; // Reference to ARAnchorManager for stable placement
    private static List<ARRaycastHit> hits = new List<ARRaycastHit>();

    // Input Actions
    [Header("Input Actions")]
    [SerializeField] private InputActionReference placeAction;
    [SerializeField] private InputActionReference nextModelAction;
    [SerializeField] private InputActionReference previousModelAction;

    // Joystick References (from DroneController)
    [Header("Joystick References")]
    [SerializeField] private Joystick leftJoystick;
    [SerializeField] private Joystick rightJoystick;

    private void Awake()
    {
        // This script is disabled because its functionality conflicts with GeospatialTestManager.
        // GeospatialTestManager now handles all model placement logic.
        enabled = false;
        
        raycastManager = GetComponent<ARRaycastManager>();
        arAnchorManager = GetComponent<ARAnchorManager>(); // Get ARAnchorManager from the same GameObject

        // Initialize to the first prefab if available
        if (placeablePrefabs.Count > 0)
        {
            placeablePrefab = placeablePrefabs[0];
        }

        // Enable input actions if set
        if (placeAction != null)
        {
            placeAction.action.Enable();
            placeAction.action.performed += OnPlaceActionPerformed;
        }
        if (nextModelAction != null)
        {
            nextModelAction.action.Enable();
            nextModelAction.action.performed += OnNextModelActionPerformed;
        }
        if (previousModelAction != null)
        {
            previousModelAction.action.Enable();
            previousModelAction.action.performed += OnPreviousModelActionPerformed;
        }
    }

    // ------------------------------------------------------------------
    // PUBLIC FUNCTIONS: Called by UI to switch the model
    // ------------------------------------------------------------------
    public void SetPrefabType(GameObject prefabType)
    {
        // Only allow changing prefab type if no model is placed yet
        if (!_isModelPlaced)
        {
            placeablePrefab = prefabType;
            Debug.Log("Prefab switched to: " + placeablePrefab.name);
        }
        else
        {
            Debug.LogWarning("Cannot switch prefab type while a model is already placed.");
        }
    }

    // Overloaded for dropdown selection by index
    public void SetPrefabType(int index)
    {
        if (!_isModelPlaced)
        {
            if (index >= 0 && index < placeablePrefabs.Count)
            {
                placeablePrefab = placeablePrefabs[index];
                Debug.Log("Prefab switched to: " + placeablePrefab.name);
            }
            else
            {
                Debug.LogWarning("Invalid prefab index: " + index);
            }
        }
        else
        {
            Debug.LogWarning("Cannot switch prefab type while a model is already placed.");
        }
    }

    // Public method for scale slider
    public void OnScaleSliderChanged(float value)
    {
        if (currentPlacedModel != null)
        {
            ScaleCurrentModel(value);
        }
    }

    // Removed SwitchActiveModel as it's not needed for single placement
    // Private method for scaling the current model
    private void ScaleCurrentModel(float value)
    {
        if (currentPlacedModel != null)
        {
            currentPlacedModel.transform.localScale = Vector3.one * value;
            savedScales[placeablePrefab.name] = value;
        }
    }

    void Update()
    {
        // Handle joystick inputs for model selection before placement
        if (!_isModelPlaced)
        {
            HandleJoystickInputs();
        }

        // Only process placement if no model is currently placed
        if (_isModelPlaced) return;

        // 1. Check for Touch Input (Only run on the first frame of the touch)
        if (Input.touchCount == 0) return;

        Touch touch = Input.GetTouch(0);
        if (touch.phase != UnityEngine.TouchPhase.Began) return;

        // 2. Raycast against AR Planes
        if (raycastManager.Raycast(touch.position, hits, TrackableType.PlaneWithinPolygon))
        {
            Pose hitPose = hits[0].pose;
            SpawnPrefab(hitPose);
        }
    }

    private void SpawnPrefab(Pose hitPose)
    {
        if (_isModelPlaced)
        {
            Debug.LogWarning("A model is already placed. Cannot place another one.");
            return;
        }

        // Create a new GameObject to hold the ARAnchor
        GameObject anchorGameObject = new GameObject("ARAnchor");
        anchorGameObject.transform.position = hitPose.position;
        anchorGameObject.transform.rotation = hitPose.rotation;

        // Add the ARAnchor component to the new GameObject
        ARAnchor anchor = anchorGameObject.AddComponent<ARAnchor>();

        if (anchor == null)
        {
            Debug.LogError("Failed to create ARAnchor component. Model might not be stable.");
            Destroy(anchorGameObject); // Clean up the empty GameObject
            return;
        }

        // Instantiate the currently selected prefab as a child of the anchor
        // Set its local position and rotation to identity to be relative to the anchor
        GameObject spawnedObject = Instantiate(placeablePrefab, anchor.transform);
        spawnedObject.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

        currentPlacedModel = spawnedObject;
        _isModelPlaced = true; // Mark that a model has been placed

        // Apply saved scale if available
        if (savedScales.ContainsKey(placeablePrefab.name))
        {
            currentPlacedModel.transform.localScale = Vector3.one * savedScales[placeablePrefab.name];
        }
        else
        {
            savedScales[placeablePrefab.name] = 1f; // Save default scale
        }

        Debug.Log("Model placed and anchored successfully!");
    }

    // Callback for joystick place action
    private void OnPlaceActionPerformed(InputAction.CallbackContext context)
    {
        if (_isModelPlaced)
        {
            Debug.LogWarning("A model is already placed. Cannot place another one via joystick.");
            return;
        }

        // Perform raycast from center of screen for automatic placement
        Vector2 screenCenter = new Vector2(Screen.width / 2, Screen.height / 2);

        if (raycastManager.Raycast(screenCenter, hits, TrackableType.PlaneWithinPolygon))
        {
            Pose hitPose = hits[0].pose;
            SpawnPrefab(hitPose);
            Debug.Log("Automatic placement triggered via joystick at: " + hitPose.position);
        }
        else
        {
            Debug.LogWarning("No valid plane detected for automatic placement via joystick.");
        }
    }

    // Callback for next model action
    private void OnNextModelActionPerformed(InputAction.CallbackContext context)
    {
        // Only allow changing prefab type if no model is placed yet
        if (!_isModelPlaced)
        {
            int currentIndex = placeablePrefabs.IndexOf(placeablePrefab);
            int nextIndex = (currentIndex + 1) % placeablePrefabs.Count;
            SetPrefabType(nextIndex);
        }
        else
        {
            Debug.LogWarning("Cannot switch prefab type while a model is already placed.");
        }
    }

    // Callback for previous model action
    private void OnPreviousModelActionPerformed(InputAction.CallbackContext context)
    {
        // Only allow changing prefab type if no model is placed yet
        if (!_isModelPlaced)
        {
            int currentIndex = placeablePrefabs.IndexOf(placeablePrefab);
            int previousIndex = (currentIndex - 1 + placeablePrefabs.Count) % placeablePrefabs.Count;
            SetPrefabType(previousIndex);
        }
        else
        {
            Debug.LogWarning("Cannot switch prefab type while a model is already placed.");
        }
    }

    // Handle joystick inputs for placement and model selection
    private void HandleJoystickInputs()
    {
        // Next model: Left joystick horizontal positive
        // Previous model: Left joystick horizontal negative
        // Only allow model switching if no model is placed
        if (!_isModelPlaced)
        {
            if (leftJoystick != null)
            {
                if (leftJoystick.Horizontal > 0.5f)
                {
                    OnNextModelActionPerformed(new InputAction.CallbackContext());
                }
                else if (leftJoystick.Horizontal < -0.5f)
                {
                    OnPreviousModelActionPerformed(new InputAction.CallbackContext());
                }
            }
        }

        // Place: Right joystick vertical positive (up)
        if (rightJoystick != null && rightJoystick.Vertical > 0.5f)
        {
            OnPlaceActionPerformed(new InputAction.CallbackContext());
        }
    }

    private void OnDisable()
    {
        if (placeAction != null)
        {
            placeAction.action.performed -= OnPlaceActionPerformed;
            placeAction.action.Disable();
        }
        if (nextModelAction != null)
        {
            nextModelAction.action.performed -= OnNextModelActionPerformed;
            nextModelAction.action.Disable();
        }
        if (previousModelAction != null)
        {
            previousModelAction.action.performed -= OnPreviousModelActionPerformed;
            previousModelAction.action.Disable();
        }
    }

    // Public method to start alignment
    public void StartAlignment()
    {
        // This functionality seems to be related to GeospatialAligner,
        // and its integration with ARPlacementManager might need review
        // if only one placed model is allowed.
        Debug.Log("Starting GNSS alignment...");
    }

    // Public method to reset to testing mode
    public void ResetToTestingMode()
    {
        // Destroy the currently placed model and its anchor
        if (currentPlacedModel != null)
        {
            ARAnchor anchor = currentPlacedModel.GetComponentInParent<ARAnchor>();
            Destroy(currentPlacedModel);
            if (anchor != null)
            {
                Destroy(anchor.gameObject); // Destroy the anchor GameObject as well
            }
            currentPlacedModel = null;
            _isModelPlaced = false;
            Debug.Log("Placed model and anchor destroyed. Ready for new placement.");
        }
        else
        {
            Debug.Log("No model was placed to reset.");
        }
    }
}
