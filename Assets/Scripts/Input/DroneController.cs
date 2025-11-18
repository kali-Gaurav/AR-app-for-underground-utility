using UnityEngine;

namespace GeospatialTesting
{
    public class DroneController : MonoBehaviour
    {
    [Header("Joystick References")]
    public Joystick leftJoystick;  // Drag your Left Joystick here
    public Joystick rightJoystick; // Drag your Right Joystick here

    [Header("Movement Settings")]
    public float moveSpeed = 5f;      // Speed for moving forward/back/left/right
    public float verticalSpeed = 3f;  // Speed for going up/down
    public float turnSpeed = 100f;    // Speed for rotating
    public float pitchSpeed = 50f;     // Speed for pitching up/down
    public float smoothing = 0.1f;    // Input smoothing factor

    private Vector3 _velocity;
    private float _pitch;

    void Start()
    {
        MessageBus.Subscribe<GameStateChanged>(OnGameStateChanged);
    }

    void OnDestroy()
    {
        MessageBus.Unsubscribe<GameStateChanged>(OnGameStateChanged);
    }

    private void OnGameStateChanged(GameStateChanged message)
    {
        if (message.NewState == GameState.Testing)
        {
            enabled = true;
        }
        else
        {
            enabled = false;
        }
    }

    void Update()
    {
        if (leftJoystick == null || rightJoystick == null)
        {
            Debug.LogWarning("[DroneController] Joysticks are not assigned.");
            return;
        }

        // Get input from joysticks
        float horizontal = leftJoystick.Horizontal;
        float vertical = leftJoystick.Vertical;
        float rightHorizontal = rightJoystick.Horizontal;
        float rightVertical = rightJoystick.Vertical;

        // Calculate movement vector
        Vector3 targetVelocity = (transform.forward * vertical + transform.right * horizontal) * moveSpeed;
        targetVelocity.y = rightVertical * verticalSpeed;

        // Apply smoothing to movement
        _velocity = Vector3.Lerp(_velocity, targetVelocity, smoothing);

        // Apply movement
        transform.Translate(_velocity * Time.deltaTime, Space.World);

        // Calculate rotation
        float yaw = rightHorizontal * turnSpeed * Time.deltaTime;
        _pitch -= rightVertical * pitchSpeed * Time.deltaTime;
        _pitch = Mathf.Clamp(_pitch, -80f, 80f);

        // Apply rotation
        transform.Rotate(0, yaw, 0);
        transform.localEulerAngles = new Vector3(_pitch, transform.localEulerAngles.y, 0);
    }
    }
}
