using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System.Collections.Generic;

public class TapToPlaceWithPlanes : MonoBehaviour
{
    public List<GameObject> modelPrefabs; // List of models to place
    public ARRaycastManager raycastManager;
    public ARPlaneManager planeManager;
    public ARAnchorManager anchorManager;

    private GameObject spawnedObject;
    private ARAnchor spawnedAnchor;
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

                if (spawnedObject == null)
                {
                    if (anchorManager.TryAddAnchor(hitPose, out spawnedAnchor))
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
                    anchorManager.RemoveAnchor(spawnedAnchor);
                    if (anchorManager.TryAddAnchor(hitPose, out spawnedAnchor))
                    {
                        spawnedObject.transform.SetParent(spawnedAnchor.transform, false);
                    }
                    else
                    {
                        Debug.LogWarning("Failed to update anchor.");
                    }
                }
            }
        }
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
            anchorManager.RemoveAnchor(spawnedAnchor);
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
