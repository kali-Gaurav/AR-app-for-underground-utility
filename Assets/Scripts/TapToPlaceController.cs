using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Instantiates a prefab on a detected AR plane when the user taps the screen.
/// After the first placement, it disables itself and ensures the model can be
/// moved by the ModelMovementController.
/// </summary>
[RequireComponent(typeof(ARRaycastManager))]
public class TapToPlaceController : MonoBehaviour
{
    [Header("Placement Settings")]
    [Tooltip("The 3D model prefab to place in the scene.")]
    [SerializeField]
    private GameObject _modelToPlace;

    [Tooltip("The AlignmentManager that holds the reference to the model's parent transform.")]
    [SerializeField]
    private AlignmentManager _alignmentManager;

    private ARRaycastManager _raycastManager;
    private static List<ARRaycastHit> _hits = new List<ARRaycastHit>();

    private bool _modelPlaced = false;

    void Awake()
    {
        _raycastManager = GetComponent<ARRaycastManager>();

        if (_modelToPlace == null)
        {
            Debug.LogError("ModelToPlace prefab is not assigned in the TapToPlaceController.", this);
            enabled = false;
            return;
        }

        if (_alignmentManager == null)
        {
            Debug.LogError("AlignmentManager is not assigned in the TapToPlaceController.", this);
            enabled = false;
            return;
        }
    }

    void Update()
    {
        // Don't do anything if the model has already been placed.
        if (_modelPlaced) return;

        // Check if ARRaycastManager is available
        if (_raycastManager == null)
        {
            Debug.LogError("TapToPlaceController: ARRaycastManager is not assigned or found. Cannot perform raycasting.");
            enabled = false;
            return;
        }

        // Check for touch input.
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                // Perform a raycast from the touch position against detected planes.
                if (_raycastManager.Raycast(touch.position, _hits, TrackableType.PlaneWithinPolygon))
                {
                    // The object has not been placed yet, so instantiate it.
                    Pose hitPose = _hits[0].pose;
                    GameObject spawnedObject = Instantiate(_modelToPlace, hitPose.position, hitPose.rotation);

                    // Set the instantiated model as the one the AlignmentManager and ModelMovementController will use.
                    _alignmentManager.modelParent = spawnedObject.transform;
                    _modelPlaced = true;

                    Debug.Log("Model placed. Tap-to-place is now disabled. Use joystick to move.");
                }
                else
                {
                    Debug.LogWarning("TapToPlaceController: Raycast failed. No plane detected at touch position. Ensure AR camera is tracking and planes are visible.");
                }
            }
        }
    }
}