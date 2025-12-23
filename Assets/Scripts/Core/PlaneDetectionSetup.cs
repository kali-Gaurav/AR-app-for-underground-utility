using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// This script ensures that the ARPlaneManager is configured to detect both
/// horizontal and vertical planes. Add this component to any active GameObject
/// in your AR scene.
/// </summary>
public class PlaneDetectionSetup : MonoBehaviour
{
    void Awake()
    {
        ARPlaneManager planeManager = FindFirstObjectByType<ARPlaneManager>();
        if (planeManager != null)
        {
            if (planeManager.requestedDetectionMode != (PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical))
            {
                planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
                Debug.Log("[PlaneDetectionSetup] ARPlaneManager detection mode set to 'Horizontal and Vertical'.");
            }
        }
        else
        {
            Debug.LogError("[PlaneDetectionSetup] Could not find an ARPlaneManager in the scene.");
        }
    }
}
