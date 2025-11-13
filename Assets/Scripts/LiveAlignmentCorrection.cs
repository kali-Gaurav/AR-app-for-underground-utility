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

    private void OnEnable()
    {
        // Subscribe to live position updates from the GNSS device
        if (GNSS_RTK_Interface.Instance != null)
        {
            GNSS_RTK_Interface.Instance.OnPositionUpdate += HandlePositionUpdate;
        }
    }

    private void OnDisable()
    {
        // Unsubscribe to prevent memory leaks
        if (GNSS_RTK_Interface.Instance != null)
        {
            GNSS_RTK_Interface.Instance.OnPositionUpdate -= HandlePositionUpdate;
        }
    }

    /// <summary>
    /// Called every time the GNSS device reports a new position.
    /// </summary>
    private void HandlePositionUpdate(HighAccuracyPose newPose)
    {
        if (!isEnabled || !GeoReferenceManager.Instance.IsReferenceSet)
            return;

        // 1. Get the device's REAL-WORLD position from GNSS, converted to local ENU coordinates.
        Vector3d realWorldEnu;
        if (GNSS_RTK_Interface.Instance.LastSentenceType == NmeaSentenceType.PGRTM)
        {
            // The pose is in UTM (Easting/Northing)
            realWorldEnu = GeoReferenceManager.Instance.UtmToEnu(newPose.Longitude, newPose.Latitude, newPose.Altitude);
        }
        else
        {
            // The pose is in WGS84 (Lat/Lon)
            realWorldEnu = GeoReferenceManager.Instance.Wgs84ToEnu(newPose.Latitude, newPose.Longitude, newPose.Altitude);
        }

        // Convert to Unity's coordinate system (X, Y, Z) -> (East, Up, North)
        Vector3 realWorldUnityPosition = new Vector3((float)realWorldEnu.x, (float)realWorldEnu.z, (float)realWorldEnu.y);

        // 2. Get the device's VIRTUAL (AR-tracked) position in the Unity world.
        Vector3 arTrackedUnityPosition = arCamera.transform.position;

        // 3. Calculate the drift error. This is the difference between where the GNSS says we are
        //    and where the AR system thinks we are.
        Vector3 driftError = realWorldUnityPosition - arTrackedUnityPosition;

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