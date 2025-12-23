using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System.Collections.Generic;
using GeospatialTesting;

/// <summary>
/// This script is a utility that performs a raycast to find a valid pose
/// on a detected horizontal ground plane when requested.
/// </summary>
public class GroundPlaneModelDropper : MonoBehaviour
{
    [Header("AR Managers")]
    [Tooltip("The ARRaycastManager to use for finding planes.")]
    public ARRaycastManager raycastManager;
    [Tooltip("The ARPlaneManager to control plane detection.")]
    public ARPlaneManager planeManager;

    private static List<ARRaycastHit> _hits = new List<ARRaycastHit>();

    void Start()
    {
        if (raycastManager == null) 
        {
            Debug.LogError("GroundPlaneModelDropper: raycastManager is not set.");
            GeospatialUIManager.Instance?.UpdateStatus("ERROR: AR Raycast Manager not configured.", StatusType.Error);
            enabled = false;
        }
        if (planeManager == null) 
        {
            Debug.LogError("GroundPlaneModelDropper: planeManager is not set.");
            GeospatialUIManager.Instance?.UpdateStatus("ERROR: AR Plane Manager not configured.", StatusType.Error);
            enabled = false;
        }
    }

    /// <summary>
    /// Performs a raycast from the center of the screen to find a valid placement pose on a horizontal plane.
    /// </summary>
    /// <param name="placementPose">The pose where the model can be placed.</param>
    /// <returns>True if a valid pose was found, otherwise false.</returns>
    public bool TryGetPlacementPose(out Pose placementPose)
    {
        Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);

        if (raycastManager.Raycast(screenCenter, _hits, TrackableType.PlaneWithinPolygon))
        {
            // Raycast hits are sorted by distance, so the first hit is the closest.
            placementPose = _hits[0].pose;
            GeospatialUIManager.Instance?.UpdateStatus("Valid surface found. Placing model...", StatusType.Processing);
            return true;
        }
        
        placementPose = default;
        GeospatialUIManager.Instance?.UpdateStatus("No valid surface found at the center of the screen.", StatusType.Warning);
        return false;
    }

    /// <summary>
    /// Enables plane detection and makes existing planes visible.
    /// </summary>
    public void EnablePlaneDetection()
    {
        if (planeManager == null) return;

        planeManager.enabled = true;
        SetPlaneVisuals(true);
        GeospatialUIManager.Instance?.UpdateStatus("Plane detection enabled. Point camera at a flat surface.", StatusType.Info);
        Debug.Log("Plane detection enabled.");
    }

    /// <summary>
    /// Disables plane detection and hides existing plane visuals.
    /// </summary>
    public void DisablePlaneDetection()
    {
        if (planeManager == null) return;
        
        planeManager.enabled = false;
        SetPlaneVisuals(false);
        Debug.Log("Plane detection disabled.");
    }

    private void SetPlaneVisuals(bool active)
    {
        foreach (var plane in planeManager.trackables)
        {
            plane.gameObject.SetActive(active);
        }
    }
}