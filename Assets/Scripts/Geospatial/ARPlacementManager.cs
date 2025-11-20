using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(ARRaycastManager))]
public class ARPlacementManager : MonoBehaviour
{
    [Header("Config")]
    // List of prefabs available for placement
    [SerializeField] private List<GameObject> placeablePrefabs = new List<GameObject>();

    // The prefab currently selected to be spawned
    [SerializeField] private GameObject placeablePrefab;
    
    // Limit how many objects can be spawned
    [SerializeField] private int maxPrefabSpawnCount = 5;

    // Internal tracking
    private int placedPrefabCount = 0;
    private List<GameObject> placedPrefabList = new List<GameObject>();
    
    // AR Components
    private ARRaycastManager raycastManager;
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
        raycastManager = GetComponent<ARRaycastManager>();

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
        placeablePrefab = prefabType;
        Debug.Log("Prefab switched to: " + placeablePrefab.name);
    }

    // Overloaded for dropdown selection by index
    public void SetPrefabType(int index)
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

    void Update()
    {
        // Handle joystick inputs for placement and model selection
        HandleJoystickInputs();

        // 1. Check for Touch Input (Only run on the first frame of the touch)
        if (Input.touchCount == 0) return;

        Touch touch = Input.GetTouch(0);
        if (touch.phase != UnityEngine.TouchPhase.Began) return;

        // 2. Raycast against AR Planes
        if (raycastManager.Raycast(touch.position, hits, TrackableType.PlaneWithinPolygon))
        {
            Pose hitPose = hits[0].pose;

            // 3. Check if we have reached the spawn limit
            if (placedPrefabCount < maxPrefabSpawnCount)
            {
                SpawnPrefab(hitPose);
            }
        }
    }

    private void SpawnPrefab(Pose hitPose)
    {
        // Instantiate the currently selected prefab at the hit position
        GameObject spawnedObject = Instantiate(placeablePrefab, hitPose.position, hitPose.rotation);

        // Add to list and increment count
        placedPrefabList.Add(spawnedObject);
        placedPrefabCount++;
    }

    // Callback for joystick place action
    private void OnPlaceActionPerformed(InputAction.CallbackContext context)
    {
        // Perform raycast from center of screen for automatic placement
        Vector2 screenCenter = new Vector2(Screen.width / 2, Screen.height / 2);

        if (raycastManager.Raycast(screenCenter, hits, TrackableType.PlaneWithinPolygon))
        {
            Pose hitPose = hits[0].pose;

            // Check if we have reached the spawn limit
            if (placedPrefabCount < maxPrefabSpawnCount)
            {
                SpawnPrefab(hitPose);
                Debug.Log("Automatic placement triggered via joystick at: " + hitPose.position);
            }
            else
            {
                Debug.LogWarning("Max prefab spawn count reached.");
            }
        }
        else
        {
            Debug.LogWarning("No valid plane detected for automatic placement.");
        }
    }

    // Callback for next model action
    private void OnNextModelActionPerformed(InputAction.CallbackContext context)
    {
        int currentIndex = placeablePrefabs.IndexOf(placeablePrefab);
        int nextIndex = (currentIndex + 1) % placeablePrefabs.Count;
        SetPrefabType(nextIndex);
    }

    // Callback for previous model action
    private void OnPreviousModelActionPerformed(InputAction.CallbackContext context)
    {
        int currentIndex = placeablePrefabs.IndexOf(placeablePrefab);
        int previousIndex = (currentIndex - 1 + placeablePrefabs.Count) % placeablePrefabs.Count;
        SetPrefabType(previousIndex);
    }

    // Handle joystick inputs for placement and model selection
    private void HandleJoystickInputs()
    {
        // Next model: Left joystick horizontal positive
        if (leftJoystick != null && leftJoystick.Horizontal > 0.5f)
        {
            OnNextModelActionPerformed(new InputAction.CallbackContext());
        }

        // Previous model: Left joystick horizontal negative
        if (leftJoystick != null && leftJoystick.Horizontal < -0.5f)
        {
            OnPreviousModelActionPerformed(new InputAction.CallbackContext());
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
}
