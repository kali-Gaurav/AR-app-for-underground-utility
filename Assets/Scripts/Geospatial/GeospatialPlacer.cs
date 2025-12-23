using UnityEngine;
using Google.XR.ARCoreExtensions;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System;
using System.Collections.Generic;

namespace GeospatialTesting
{
    [Serializable]
    public class GeospatialObject
    {
        public GameObject prefab;
        public double latitude;
        public double longitude;
        public double altitude;
        public Quaternion rotation;
        public bool useUtmCoordinates = false;
        public double easting;
        public double northing;
        public int utmZone;
        public bool isNorthernHemisphere;
    }

    /// <summary>
    /// This component handles the placement of georeferenced objects at specific
    /// latitudes, longitudes, and altitudes using ARCore's Geospatial API.
    /// </summary>
    public class GeospatialPlacer : MonoBehaviour
    {
        [Header("AR Components")]
        [SerializeField]
        private AREarthManager earthManager;

        [SerializeField]
        private ARAnchorManager anchorManager;

        [Header("Geospatial Objects")]
        [SerializeField]
        private List<GeospatialObject> geospatialObjects;

        private bool _isPlaced = false;

        private void Awake()
        {
            // Defensive programming: ensure all required components are assigned.
            if (earthManager == null || anchorManager == null)
            {
                Debug.LogError("One or more required AR components are not assigned in the Inspector.", this);
                enabled = false; // Disable this script if not configured correctly.
                return;
            }

            foreach (var obj in geospatialObjects)
            {
                if (obj.useUtmCoordinates)
                {
                                double lat, lon;
                                CoordinateConverter.ConvertUtmToWgs84(obj.easting, obj.northing, obj.utmZone, obj.isNorthernHemisphere, out lat, out lon);
                                obj.latitude = lat;
                                obj.longitude = lon;                    Debug.Log($"Converted UTM ({obj.easting}, {obj.northing}, Zone {obj.utmZone}, Northern: {obj.isNorthernHemisphere}) to WGS84 ({obj.latitude}, {obj.longitude})");
                }
            }
        }

        private void Update()
        {
            // Do not proceed if the objects have already been placed.
            if (_isPlaced)
            {
                return;
            }

            // Check if the Earth Manager is ready and tracking.
            bool isReady = earthManager.EarthTrackingState == TrackingState.Tracking;

            if (isReady)
            {
                Debug.Log("Geospatial services are ready. Placing objects.");
                PlaceObjects();
                _isPlaced = true;
            }
        }

        /// <summary>
        /// Creates Geospatial Anchors at the specified coordinates and instantiates the prefabs.
        /// </summary>
        private void PlaceObjects()
        {
            foreach (var obj in geospatialObjects)
            {
                PlaceObject(obj);
            }
        }

        private void PlaceObject(GeospatialObject obj)
        {
            if (obj.prefab == null)
            {
                Debug.LogWarning($"[GeospatialPlacer] Prefab for a geospatial object is not assigned.");
                return;
            }

            // Get the current GeospatialPose to access heading and accuracy information.
            GeospatialPose pose = earthManager.CameraGeospatialPose;

            // Use the EunRotation from the pose for proper alignment relative to North.
            Quaternion rotation = obj.rotation.eulerAngles == Vector3.zero ? pose.EunRotation : obj.rotation;

            // Log accuracy metrics for debugging and understanding placement precision.
            Debug.Log($"Geospatial Pose Accuracy - Horizontal: {pose.HorizontalAccuracy}m, Vertical: {pose.VerticalAccuracy}m, Heading: {pose.OrientationYawAccuracy}°");

            // Create the anchor. This function returns null if it fails.
            ARGeospatialAnchor geospatialAnchor = anchorManager.AddAnchor(obj.latitude, obj.longitude, obj.altitude, rotation);

            if (geospatialAnchor != null)
            {
                // Anchor created successfully. Instantiate the building model as a child.
                Instantiate(obj.prefab, geospatialAnchor.transform);
                // Convert EunRotation to heading (in degrees)
                float heading = rotation.eulerAngles.y;
                Debug.Log($"Successfully placed object at {obj.latitude}, {obj.longitude} with heading {heading}°");
            }
            else
            {
                Debug.LogError($"Failed to create a Geospatial Anchor at {obj.latitude}, {obj.longitude}");
            }
        }
    }
}
