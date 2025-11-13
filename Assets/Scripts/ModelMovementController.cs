using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles post-alignment movement of the model using joystick input.
/// This script should be placed on the same GameObject as the AlignmentManager.
/// </summary>
public class ModelMovementController : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("The action that provides the Vector2 movement input from the joystick.")]
    public InputActionReference moveAction;

    [Tooltip("The speed at which the model moves horizontally.")]
    public float moveSpeed = 1.0f; // meters per second

    private Transform _modelParent;

    private void OnEnable()
    {
        if (moveAction != null)
            moveAction.action.Enable();
    }

    private void OnDisable()
    {
        if (moveAction != null)
            moveAction.action.Disable();
    }

    private void Start()
    {
        // Get the model parent from the AlignmentManager.
        var alignmentManager = FindFirstObjectByType<AlignmentManager>();
        if (alignmentManager != null)
        {
            _modelParent = alignmentManager.modelParent;
        }
    }

    private void Update()
    {
        // Do not allow movement if the movement is locked or if the model parent is not set.
        if (AppManager.Instance == null || AppManager.Instance.IsMovementLocked || _modelParent == null)
            return;

        Vector2 moveInput = moveAction.action.ReadValue<Vector2>();

        // Convert 2D input to 3D movement in the XZ plane.
        Vector3 movement = new Vector3(moveInput.x, 0, moveInput.y) * (moveSpeed * Time.deltaTime);
        _modelParent.Translate(movement, Space.World);
    }
}