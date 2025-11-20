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
        // LEFT JOYSTICK (Vertical): Controls Forward and Backward movement (Z axis)
        Vector3 forwardMove = transform.forward * leftJoystick.Vertical;

        // RIGHT JOYSTICK: Controls strafing Left/Right (X axis) and moving Up/Down (Y axis)
        Vector3 strafeMove = transform.right * rightJoystick.Horizontal;
        Vector3 verticalMove = Vector3.up * rightJoystick.Vertical;

        // Combine and apply movement
        Vector3 finalMove = (forwardMove * moveSpeed) + (strafeMove * moveSpeed) + (verticalMove * verticalSpeed);
        transform.Translate(finalMove * Time.deltaTime, Space.World);
    }

    void HandleRotation()
    {
        // LEFT JOYSTICK (Horizontal): Controls Rotation around the Y axis (Yaw)
        float turn = leftJoystick.Horizontal * turnSpeed * Time.deltaTime;
        transform.Rotate(0, turn, 0);
    }
}
