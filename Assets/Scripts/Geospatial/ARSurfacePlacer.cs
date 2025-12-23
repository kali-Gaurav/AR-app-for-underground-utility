
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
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

        [Header("Object to Place")]
        [Tooltip("The prefab to place on the detected surface.")]
        public GameObject objectPrefab;
        [Tooltip("The placement indicator prefab.")]
        public GameObject placementIndicatorPrefab;

        public UnityEvent<GameObject> onObjectPlaced;

        private GameObject _placementIndicator;
        private bool _objectPlaced = false;

        void Start()
        {
            MessageBus.Subscribe<GameStateChanged>(OnGameStateChanged);

            if (raycastManager == null) Debug.LogWarning("[ARSurfacePlacer] raycastManager is not assigned.");
            if (objectPrefab == null) Debug.LogWarning("[ARSurfacePlacer] objectPrefab is not assigned.");
            if (placementIndicatorPrefab == null) Debug.LogWarning("[ARSurfacePlacer] placementIndicatorPrefab is not assigned.");

            if (placementIndicatorPrefab != null)
            {
                _placementIndicator = Instantiate(placementIndicatorPrefab);
                _placementIndicator.SetActive(false);
            }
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
            if (_objectPlaced)
            {
                if (_placementIndicator != null && _placementIndicator.activeSelf)
                {
                    _placementIndicator.SetActive(false);
                }
                return;
            }

            UpdatePlacementIndicator();

            if (InputManager.GetTouch(out _) || InputManager.GetMouse(out _))
            {
                PlaceObject();
            }
        }

        private void UpdatePlacementIndicator()
        {
            if (_placementIndicator == null) return;

            var hits = new List<ARRaycastHit>();
            if (raycastManager.Raycast(new Vector2(Screen.width / 2, Screen.height / 2), hits, TrackableType.PlaneWithinPolygon))
            {
                var hitPose = hits[0].pose;
                _placementIndicator.transform.SetPositionAndRotation(hitPose.position, hitPose.rotation);
                if (!_placementIndicator.activeSelf)
                {
                    _placementIndicator.SetActive(true);
                }
            }
            else
            {
                if (_placementIndicator.activeSelf)
                {
                    _placementIndicator.SetActive(false);
                }
            }
        }

        private void PlaceObject()
        {
            if (_placementIndicator != null && _placementIndicator.activeSelf)
            {
                var placedObject = Instantiate(objectPrefab, _placementIndicator.transform.position, _placementIndicator.transform.rotation);
                _objectPlaced = true;
                onObjectPlaced?.Invoke(placedObject);
                Debug.Log("Object placed on AR plane for testing.");
            }
        }

        /// <summary>
        /// Resets the placement, allowing the object to be placed again.
        /// </summary>
        public void ResetPlacement()
        {
            _objectPlaced = false;
        }
    }
}
