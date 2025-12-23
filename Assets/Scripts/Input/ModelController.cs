using UnityEngine;

public class ModelController : MonoBehaviour
{
    [Header("References to the Models")]
    public GameObject modelRoot;
    public GameObject floorPrefab;

    [Header("Joystick References")]
    public Joystick leftJoystick;  // Controls rotation (yaw, pitch)
    public Joystick rightJoystick; // Controls translation (horizontal and vertical movement)

    [Header("Movement Settings")]
    public float moveSpeed = 1.0f;       // Speed multiplier for translation
    public float rotationSpeed = 100.0f; // Speed multiplier for rotation

    [Header("Movement Limits")]
    public float minY = 0.0f;   // Minimum height for vertical movement (floor level)
    public float maxY = 10.0f;  // Maximum height for vertical movement

    [Header("Scale Settings")]
    [Range(0.01f, 10f)]
    public float minScale = 0.01f;
    [Range(0.1f, 10f)]
    public float maxScale = 2.0f;

    public float scaleStep = 0.1f; // Step for scaling per input (optional, can be updated via UI)

    private Vector3 targetPositionRoot;
    private Vector3 targetPositionFloor;
    private Quaternion targetRotationRoot;
    private Quaternion targetRotationFloor;

    private float currentScale = 1.0f;

    void Start()
    {
        if (modelRoot == null)
        {
            Debug.LogWarning("ModelRoot reference not assigned.");
        }
        if (floorPrefab == null)
        {
            Debug.LogWarning("FloorPrefab reference not assigned.");
        }

        // Initialize targets with current transforms
        if (modelRoot != null)
        {
            targetPositionRoot = modelRoot.transform.position;
            targetRotationRoot = modelRoot.transform.rotation;
        }
        if (floorPrefab != null)
        {
            targetPositionFloor = floorPrefab.transform.position;
            targetRotationFloor = floorPrefab.transform.rotation;
        }
        currentScale = modelRoot != null ? modelRoot.transform.localScale.x : 1f;
    }

    void Update()
    {
        if (modelRoot == null || floorPrefab == null || leftJoystick == null || rightJoystick == null)
        {
            return;
        }

        HandleTranslation();
        HandleRotation();

        ApplyTransforms();
    }

    private void HandleTranslation()
    {
        // Right joystick controls horizontal (left-right) and vertical (up-down) movement
        float moveX = rightJoystick.Horizontal * moveSpeed * Time.deltaTime;
        float moveY = rightJoystick.Vertical * moveSpeed * Time.deltaTime;

        // Move modelRoot and floorPrefab horizontally (x and z) and vertically (y)
        Vector3 horizontalMove = modelRoot.transform.right * moveX;
        Vector3 verticalMove = Vector3.up * moveY;

        targetPositionRoot += horizontalMove + verticalMove;
        targetPositionFloor += horizontalMove + verticalMove;

        // Clamp vertical height
        targetPositionRoot.y = Mathf.Clamp(targetPositionRoot.y, minY, maxY);
        targetPositionFloor.y = Mathf.Clamp(targetPositionFloor.y, minY, maxY);
    }

    private void HandleRotation()
    {
        // Left joystick controls rotation:
        // Horizontal axis: yaw (around y-axis)
        // Vertical axis: pitch (around x-axis)
        float yaw = leftJoystick.Horizontal * rotationSpeed * Time.deltaTime;
        float pitch = -leftJoystick.Vertical * rotationSpeed * Time.deltaTime; // invert pitch for intuitive control

        // Update rotations
        targetRotationRoot = Quaternion.Euler(pitch, yaw, 0f) * targetRotationRoot;
        targetRotationFloor = Quaternion.Euler(pitch, yaw, 0f) * targetRotationFloor;
    }

    private void ApplyTransforms()
    {
        modelRoot.transform.position = targetPositionRoot;
        floorPrefab.transform.position = targetPositionFloor;

        modelRoot.transform.rotation = targetRotationRoot;
        floorPrefab.transform.rotation = targetRotationFloor;

        Vector3 newScale = Vector3.one * currentScale;
        modelRoot.transform.localScale = newScale;
        floorPrefab.transform.localScale = newScale;
    }

    public void ScaleModels(float scaleDelta)
    {
        currentScale = Mathf.Clamp(currentScale + scaleDelta, minScale, maxScale);

        Vector3 newScale = Vector3.one * currentScale;
        if (modelRoot != null) modelRoot.transform.localScale = newScale;
        if (floorPrefab != null) floorPrefab.transform.localScale = newScale;
    }

    /// <summary>
    /// Sets the absolute scale of the model based on a normalized (0-1) value from a slider.
    /// </summary>
    /// <param name="scale">The normalized scale value (0.0 to 1.0).</param>
    public void SetScale(float scale)
    {
        currentScale = Mathf.Lerp(minScale, maxScale, Mathf.Clamp01(scale));

        Vector3 newScale = Vector3.one * currentScale;
        if (modelRoot != null) modelRoot.transform.localScale = newScale;
        if (floorPrefab != null) floorPrefab.transform.localScale = newScale;
    }
}
