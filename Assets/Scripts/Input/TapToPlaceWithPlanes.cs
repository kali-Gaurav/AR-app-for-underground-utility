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

    void Start()
    {
        DisablePlaneDetection();
    }

        void Update()
        {
            if (selectedModelIndex < 0 || selectedModelIndex >= modelPrefabs.Count)
                return;

            if (Input.touchCount == 0)
                return;

            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                if (spawnedObject != null)
                {
                    // Model already placed, ignore subsequent touches
                    return;
                }

                Camera arCamera = Camera.main;
                Ray ray = arCamera.ScreenPointToRay(touch.position);
                Plane groundPlane = new Plane(Vector3.up, Vector3.zero); // horizontal plane at y=0

                if (groundPlane.Raycast(ray, out float enter))
                {
                    Vector3 hitPoint = ray.GetPoint(enter);
                    Quaternion placeRotation = Quaternion.LookRotation(arCamera.transform.forward, Vector3.up);

                    spawnedAnchor = anchorManager.AddAnchor(
                        hitPoint.x,
                        hitPoint.z,
                        hitPoint.y,
                        placeRotation);

                    if (spawnedAnchor != null)
                    {
                        spawnedObject = Instantiate(modelPrefabs[selectedModelIndex], spawnedAnchor.transform);
                        spawnedObject.transform.localPosition = Vector3.zero;
                        spawnedObject.transform.localRotation = Quaternion.identity;
                    }
                    else
                    {
                        Debug.LogWarning("Failed to create anchor.");
                    }
                }
                else
                {
                    Debug.LogWarning("Raycast to ground plane failed.");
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

        // Plane detection should always be disabled as per requirement
        DisablePlaneDetection();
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
