using UnityEngine;

public class DroneController : MonoBehaviour
{
    [Header("Joystick References")]
    public Joystick leftJoystick;  // Drag your Left Joystick here
    public Joystick rightJoystick; // Drag your Right Joystick here

    [Header("Movement Settings")]
    public float moveSpeed = 5f;         // Speed for moving forward/back/left/right
    public float verticalSpeed = 3f;     // Speed for going up/down
    public float turnSpeed = 100f;       // Speed for rotating

    [Header("Smoothing Settings")]
    public float moveSmoothTime = 0.1f;  // Smooth time for movement damping
    public float rotationSmoothTime = 0.1f; // Smooth time for rotation damping

    [Header("Vertical Movement Limits")]
    public float minHeight = 0f;          // Minimum height limit
    public float maxHeight = 10f;         // Maximum height limit

    [Header("Sensitivity Settings")]
    [Range(0.1f, 10f)]
    public float movementSensitivity = 1f;
    [Range(0.1f, 10f)]
    public float rotationSensitivity = 1f;

    private Vector3 currentVelocity = Vector3.zero;

    private Vector3 targetPosition;
    private Quaternion targetRotation;

    void Start()
    {
        targetPosition = transform.position;
        targetRotation = transform.rotation;
    }

    void Update()
    {
        HandleInput();
        SmoothMove();
        SmoothRotate();
    }

    private void HandleInput()
    {
        // Calculate desired movement directions scaled by sensitivity
        Vector3 forwardMove = transform.forward * leftJoystick.Vertical * movementSensitivity;
        Vector3 strafeMove = transform.right * rightJoystick.Horizontal * movementSensitivity;
        Vector3 verticalMove = Vector3.up * rightJoystick.Vertical * movementSensitivity;

        // Combine movement
        Vector3 combinedMove = (forwardMove * moveSpeed) + (strafeMove * moveSpeed) + (verticalMove * verticalSpeed);

        // Update target position with clamped vertical limits
        Vector3 newPosition = targetPosition + combinedMove * Time.deltaTime;
        newPosition.y = Mathf.Clamp(newPosition.y, minHeight, maxHeight);
        targetPosition = newPosition;

        // Calculate target rotation (yaw) from left joystick horizontal input, scaled by sensitivity
        float turn = leftJoystick.Horizontal * turnSpeed * rotationSensitivity * Time.deltaTime;
        targetRotation = Quaternion.Euler(0f, targetRotation.eulerAngles.y + turn, 0f);
    }

    private void SmoothMove()
    {
        // Smoothly move towards target position
        transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref currentVelocity, moveSmoothTime);
    }

    private void SmoothRotate()
    {
        // Smoothly rotate towards target rotation using Slerp
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime / rotationSmoothTime);
    }
}
