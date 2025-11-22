using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System.Collections.Generic;
using Google.XR.ARCoreExtensions;

public class TapToPlaceWithPlanes : MonoBehaviour
{
    public List<GameObject> modelPrefabs; // List of models to place
    public ARRaycastManager raycastManager;
    public ARPlaneManager planeManager;
    public GeospatialTesting.IAnchorManager anchorManager; // Use interface for ARAnchorManagerWrapper

    private GameObject spawnedObject;
    private ARGeospatialAnchor spawnedAnchor;
    private int selectedModelIndex = -1;
    static List<ARRaycastHit> hits = new List<ARRaycastHit>();

    void Update()
    {
        if (selectedModelIndex < 0 || selectedModelIndex >= modelPrefabs.Count)
            return;

        if (Input.touchCount == 0)
            return;

        Touch touch = Input.GetTouch(0);

        if (touch.phase == TouchPhase.Began)
        {
            if (raycastManager.Raycast(
                touch.position,
                hits,
                TrackableType.PlaneWithinPolygon))
            {
                Pose hitPose = hits[0].pose;
                var trackableId = hits[0].trackableId;
                var geoPose = GetGeographicPose(trackableId);

                if (geoPose == null)
                {
                    Debug.LogWarning("Failed to get geographic pose for anchor placement.");
                    return;
                }

                if (spawnedObject == null)
                {
                    // Use AddAnchor with lat, lon, alt, rotation from geographic pose
                    spawnedAnchor = anchorManager.AddAnchor(
                        geoPose.Value.position.x,
                        geoPose.Value.position.z,
                        geoPose.Value.position.y,
                        geoPose.Value.rotation);

                    if (spawnedAnchor != null)
                    {
                        spawnedObject = Instantiate(modelPrefabs[selectedModelIndex], spawnedAnchor.transform);
                        spawnedObject.transform.localPosition = Vector3.zero;
                        spawnedObject.transform.localRotation = Quaternion.identity;
                        DisablePlaneDetection();
                    }
                    else
                    {
                        Debug.LogWarning("Failed to create anchor.");
                    }
                }
                else
                {
                    // Remove prior anchor by destroying its GameObject
                    if (spawnedAnchor != null)
                    {
                        Destroy(spawnedAnchor.gameObject);
                        spawnedAnchor = null;
                    }

                    // Place new anchor at geographic pose
                    spawnedAnchor = anchorManager.AddAnchor(
                        geoPose.Value.position.x,
                        geoPose.Value.position.z,
                        geoPose.Value.position.y,
                        geoPose.Value.rotation);

                    if (spawnedAnchor != null)
                    {
                        spawnedObject.transform.SetParent(spawnedAnchor.transform, false);
                        spawnedObject.transform.localPosition = Vector3.zero;
                        spawnedObject.transform.localRotation = Quaternion.identity;
                    }
                    else
                    {
                        Debug.LogWarning("Failed to update anchor.");
                    }
                }
            }
        }
    }

    // Helper method: get geographic pose from ARTrackable (plane) by its TrackableId
    private Pose? GetGeographicPose(TrackableId trackableId)
    {
        ARPlane plane = null;

        foreach(var p in planeManager.trackables)
        {
            if (p.trackableId == trackableId)
            {
                plane = p;
                break;
            }
        }

        if (plane == null) return null;

        var pose = new Pose(plane.transform.position, plane.transform.rotation);
        // Note: Adjust this as needed for real lat/lon extraction, currently returns pose directly
        return pose;
    }

    public void SetSelectedModel(int index)
    {
        if (index < 0 || index >= modelPrefabs.Count)
        {
            Debug.LogWarning("SetSelectedModel: Invalid index " + index);
            return;
        }

        selectedModelIndex = index;

        if (spawnedObject != null)
        {
            Destroy(spawnedObject);
            spawnedObject = null;
        }

        if (spawnedAnchor != null)
        {
            Destroy(spawnedAnchor.gameObject);
            spawnedAnchor = null;
        }

        EnablePlaneDetection();
    }

    void DisablePlaneDetection()
    {
        planeManager.enabled = false;

        foreach (var plane in planeManager.trackables)
        {
            plane.gameObject.SetActive(false);
        }
    }

    void EnablePlaneDetection()
    {
        planeManager.enabled = true;

        foreach (var plane in planeManager.trackables)
        {
            plane.gameObject.SetActive(true);
        }
    }
}
