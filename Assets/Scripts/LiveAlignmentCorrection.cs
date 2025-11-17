using UnityEngine;
using AssetManager;

/// <summary>
/// This component provides continuous, small adjustments to the model's alignment
/// to counteract AR tracking drift after an initial alignment has been performed.
/// </summary>
public class LiveAlignmentCorrection : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The parent object of the model that gets aligned.")]
    public Transform modelParent;

    [Tooltip("The AR Camera representing the user's device.")]
    public Camera arCamera;

    [Header("Correction Settings")]
    [Tooltip("Enable or disable the live correction logic.")]
    public bool isEnabled = false;

    [Tooltip("How quickly the model corrects its position. A smaller value is smoother.")]
    [Range(0.01f, 1.0f)]
    public float correctionSpeed = 0.1f;

    [Tooltip("The maximum distance (in meters) the model can be corrected in a single update. Prevents large jumps from GNSS errors.")]
    public float maxCorrectionDistance = 0.5f;


    private void OnEnable()
    {
        // Subscribe to live position updates from the location provider manager
        if (LocationProviderManager.Instance != null)
        {
            LocationProviderManager.Instance.OnLocationUpdate += HandlePositionUpdate;
        }
    }

    private void OnDisable()
    {
        // Unsubscribe to prevent memory leaks
        if (LocationProviderManager.Instance != null)
        {
            LocationProviderManager.Instance.OnLocationUpdate -= HandlePositionUpdate;
        }
    }

    /// <summary>
    /// Called every time a location provider reports a new position.
    /// </summary>
    private void HandlePositionUpdate(GeoCoordinate coordinate)
    {
        if (!isEnabled || !GeoReferenceManager.Instance.IsReferenceSet)
            return;

        // Check if arCamera is assigned
        if (arCamera == null)
        {
            Debug.LogError("LiveAlignmentCorrection: arCamera is not assigned. Cannot perform alignment correction.");
            return;
        }

        // 1. Get the device's REAL-WORLD position from the coordinate, converted to local ENU coordinates.
        Vector3d realWorldEnu = GeoReferenceManager.Instance.Wgs84ToEnu(coordinate.Latitude, coordinate.Longitude, coordinate.Altitude);

        // Convert to Unity's coordinate system (X, Y, Z) -> (East, Up, North)
        Vector3 realWorldUnityPosition = new Vector3((float)realWorldEnu.x, (float)realWorldEnu.z, (float)realWorldEnu.y);

        // 2. Get the device's VIRTUAL (AR-tracked) position in the Unity world.
        Vector3 arTrackedUnityPosition = arCamera.transform.position;

        // 3. Calculate the drift error. This is the difference between where the location provider says we are
        //    and where the AR system thinks we are.
        Vector3 driftError = realWorldUnityPosition - arTrackedUnityPosition;

        // --- NEW: Clamp the drift error to prevent massive jumps ---
        if (driftError.magnitude > maxCorrectionDistance)
        {
            driftError = Vector3.ClampMagnitude(driftError, maxCorrectionDistance);
        }

        // 4. The model's correct position should be its current position plus the drift error.
        //    We use Lerp to move it smoothly instead of instantly snapping it, which can be jarring.
        Vector3 targetModelPosition = modelParent.position + driftError;

        modelParent.position = Vector3.Lerp(modelParent.position, targetModelPosition, correctionSpeed);
    }

    /// <summary>
    /// Call this to enable or disable the live correction.
    /// </summary>
    public void SetLiveCorrectionEnabled(bool enabled)
    {
        Debug.Log($"Live Alignment Correction has been {(enabled ? "ENABLED" : "DISABLED")}.");
        isEnabled = enabled;
    }
}
