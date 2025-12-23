using UnityEngine;

public class DroneController : MonoBehaviour
{
    [Header("Joystick References")]
    public Joystick leftJoystick;  // Drag your Left Joystick here
    public Joystick rightJoystick; // Drag your Right Joystick here

    [Header("Movement Settings")]
    public float moveSpeed = 5f;      // Speed for moving forward/back/left/right
    public float verticalSpeed = 3f;  // Speed for going up/down
    public float turnSpeed = 100f;    // Speed for rotating

    void Update()
    {
        HandleMovement();
        HandleRotation();
    }

    void HandleMovement()
    {
        // RIGHT JOYSTICK: Controls strafing Left/Right (X axis) and moving Up/Down (Y axis)
        Vector3 strafeMove = transform.right * rightJoystick.Horizontal;
        Vector3 verticalMove = Vector3.up * rightJoystick.Vertical;

        // Combine and apply movement from the right joystick only
        Vector3 finalMove = (strafeMove * moveSpeed) + (verticalMove * verticalSpeed);
        transform.Translate(finalMove * Time.deltaTime, Space.World);
    }

    void HandleRotation()
    {
        // LEFT JOYSTICK: Controls Rotation
        // Horizontal axis for Yaw (around World Y-axis)
        float yaw = leftJoystick.Horizontal * turnSpeed * Time.deltaTime;
        transform.Rotate(Vector3.up, yaw, Space.World);

        // Vertical axis for Pitch (around local X-axis)
        float pitch = -leftJoystick.Vertical * turnSpeed * Time.deltaTime; // Inverted for intuitive up/down rotation
        transform.Rotate(Vector3.right, pitch, Space.Self);
    }
}