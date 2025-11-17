
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace GeospatialTesting
{
    /// <summary>
    /// Handles placing an object on a detected AR plane.
    /// This is used for the initial testing phase before geospatial alignment.
    /// </summary>
    public class ARSurfacePlacer : MonoBehaviour
    {
        [Header("AR Components")]
        [Tooltip("The AR Raycast Manager to detect surfaces.")]
        public ARRaycastManager raycastManager;
        [Tooltip("The camera used for raycasting.")]
        public Camera arCamera;

        [Header("Object to Place")]
        [Tooltip("The object to place on the detected surface.")]
        public GameObject objectToPlace;

        private bool _objectPlaced = false;

        void Update()
        {
            if (_objectPlaced || objectToPlace == null)
            {
                return;
            }

            // Check for touch input to place the object
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                PlaceObject(Input.GetTouch(0).position);
            }
        }

        /// <summary>
        /// Raycasts against the AR environment to find a surface and places the object.
        /// </summary>
        /// <param name="screenPosition">The position on the screen where the touch occurred.</param>
        private void PlaceObject(Vector2 screenPosition)
        {
            var hits = new List<ARRaycastHit>();
            if (raycastManager.Raycast(screenPosition, hits, TrackableType.PlaneWithinPolygon))
            {
                // Raycast hits a plane, place the object at the hit point
                var hitPose = hits[0].pose;
                objectToPlace.transform.SetPositionAndRotation(hitPose.position, hitPose.rotation);

                // Make the object visible and mark it as placed
                if (!objectToPlace.activeSelf)
                {
                    objectToPlace.SetActive(true);
                }

                _objectPlaced = true;
                Debug.Log("Object placed on AR plane for testing.");

                // Optionally, disable this script after placement to save resources
                // enabled = false;
            }
        }

        /// <summary>
        /// Resets the placement, allowing the object to be placed again.
        /// </summary>
        public void ResetPlacement()
        {
            if (objectToPlace != null)
            {
                objectToPlace.SetActive(false);
            }
            _objectPlaced = false;
        }
    }
}
