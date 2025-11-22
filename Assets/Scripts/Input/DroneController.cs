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

    [Header("Model References")]
    public GameObject modelRoot;
    public GameObject floorPrefab;

    private Vector3 currentVelocity = Vector3.zero;

    private Vector3 targetPosition;
    private Quaternion targetRotation;

    void Start()
    {
        if (modelRoot != null && floorPrefab != null)
        {
            targetPosition = modelRoot.transform.position;
            targetRotation = modelRoot.transform.rotation;
        }
        else
        {
            targetPosition = transform.position;
            targetRotation = transform.rotation;
        }
    }

    void Update()
    {
        HandleInput();
        SmoothMove();
        SmoothRotate();
    }

    private void HandleInput()
    {
        if (modelRoot == null || floorPrefab == null)
            return;

        // Calculate desired movement directions scaled by sensitivity
        // Right joystick controls horizontal (left-right) and vertical (up-down) movement
        Vector3 horizontalMove = modelRoot.transform.right * rightJoystick.Horizontal * movementSensitivity;
        Vector3 verticalMove = Vector3.up * rightJoystick.Vertical * movementSensitivity;

        Vector3 combinedMove = (horizontalMove * moveSpeed) + (verticalMove * verticalSpeed);

        // Update target positions for both models
        Vector3 newPosition = targetPosition + combinedMove * Time.deltaTime;
        newPosition.y = Mathf.Clamp(newPosition.y, minHeight, maxHeight);

        targetPosition = newPosition;

        // Calculate target rotation (yaw and pitch) from left joystick input, scaled by sensitivity
        float yaw = leftJoystick.Horizontal * turnSpeed * rotationSensitivity * Time.deltaTime;
        float pitch = -leftJoystick.Vertical * turnSpeed * rotationSensitivity * Time.deltaTime; // invert pitch for intuitive control

        Quaternion yawRotation = Quaternion.Euler(0f, yaw, 0f);
        Quaternion pitchRotation = Quaternion.Euler(pitch, 0f, 0f);

        // Compose combined rotation (yaw then pitch)
        Quaternion combinedRotation = yawRotation * pitchRotation;

        targetRotation = combinedRotation * targetRotation;
    }

    private void SmoothMove()
    {
        // Smoothly move both models towards target position
        if (modelRoot != null)
            modelRoot.transform.position = Vector3.SmoothDamp(modelRoot.transform.position, targetPosition, ref currentVelocity, moveSmoothTime);
        if (floorPrefab != null)
            floorPrefab.transform.position = Vector3.SmoothDamp(floorPrefab.transform.position, targetPosition, ref currentVelocity, moveSmoothTime);
    }

    private void SmoothRotate()
    {
        // Smoothly rotate both models towards target rotation using Slerp
        if (modelRoot != null)
            modelRoot.transform.rotation = Quaternion.Slerp(modelRoot.transform.rotation, targetRotation, Time.deltaTime / rotationSmoothTime);
        if (floorPrefab != null)
            floorPrefab.transform.rotation = Quaternion.Slerp(floorPrefab.transform.rotation, targetRotation, Time.deltaTime / rotationSmoothTime);
    }

    public void ScaleModels(float newScale)
    {
        if (modelRoot == null || floorPrefab == null)
            return;

        float clampedScale = Mathf.Clamp(newScale, 0.01f, 2.0f);
        Vector3 scaleVector = Vector3.one * clampedScale;
        modelRoot.transform.localScale = scaleVector;
        floorPrefab.transform.localScale = scaleVector;
    }
}
