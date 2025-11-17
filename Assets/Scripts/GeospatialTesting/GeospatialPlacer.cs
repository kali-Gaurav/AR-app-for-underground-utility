using UnityEngine;
using Google.XR.ARCoreExtensions;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System;

namespace GeospatialTesting
{
    /// <summary>
    /// This component handles the placement of a georeferenced object at a specific
    /// latitude, longitude, and altitude using ARCore's Geospatial API.
    /// </summary>
    public class GeospatialPlacer : MonoBehaviour
    {
        [Header("AR Components")]
        [SerializeField]
        private AREarthManager earthManager;

        [SerializeField]
        private ARAnchorManager anchorManager;

        [Header("Geospatial Object")]
        [Tooltip("The prefab to place at the specified geographic coordinates.")]
        [SerializeField]
        private GameObject buildingPrefab;

        [Tooltip("The real-world latitude for placing the object.")]
        [SerializeField]
        private double latitude;

        [Tooltip("The real-world longitude for placing the object.")]
        [SerializeField]
        private double longitude;

        [Tooltip("The altitude in meters relative to the WGS84 ellipsoid.")]
        [SerializeField]
        private double altitude;

        [Header("UTM Coordinates (Optional)")]
        [Tooltip("Use UTM coordinates instead of direct lat/long.")]
        [SerializeField]
        private bool useUtmCoordinates = false;

        [Tooltip("The Easting value of the UTM coordinate.")]
        [SerializeField]
        private double easting;

        [Tooltip("The Northing value of the UTM coordinate.")]
        [SerializeField]
        private double northing;

        [Tooltip("The UTM zone number.")]
        [SerializeField]
        private int utmZone;

        [Tooltip("True if the coordinate is in the northern hemisphere.")]
        [SerializeField]
        private bool isNorthernHemisphere;

        private bool _isPlaced = false;

        private void Awake()
        {
            // Defensive programming: ensure all required components are assigned.
            if (earthManager == null || anchorManager == null || buildingPrefab == null)
            {
                Debug.LogError("One or more required components are not assigned in the Inspector.", this);
                enabled = false; // Disable this script if not configured correctly.
            }

            // If using UTM coordinates, convert to WGS84 lat/long
            if (useUtmCoordinates)
            {
                var (lat, lon) = CoordinateConverter.ConvertUtmToWgs84(easting, northing, utmZone, isNorthernHemisphere);
                latitude = lat;
                longitude = lon;
                Debug.Log($"Converted UTM ({easting}, {northing}, Zone {utmZone}, Northern: {isNorthernHemisphere}) to WGS84 ({latitude}, {longitude})");
            }
        }

        private void Update()
        {
            // Do not proceed if the object has already been placed.
            if (_isPlaced)
            {
                return;
            }

            // Check if the Earth Manager is ready and tracking.
            bool isReady = earthManager.EarthTrackingState == TrackingState.Tracking;

            if (isReady)
            {
                Debug.Log("Geospatial services are ready. Placing object.");
                PlaceObject();
                _isPlaced = true;
            }
        }

        /// <summary>
        /// Creates a Geospatial Anchor at the specified coordinates and instantiates the prefab.
        /// </summary>
        private void PlaceObject()
        {
            // Get the current GeospatialPose to access heading and accuracy information.
            GeospatialPose pose = earthManager.CameraGeospatialPose;

            // Use the EunRotation from the pose for proper alignment relative to North.
            Quaternion rotation = pose.EunRotation;

            // Log accuracy metrics for debugging and understanding placement precision.
            Debug.Log($"Geospatial Pose Accuracy - Horizontal: {pose.HorizontalAccuracy}m, Vertical: {pose.VerticalAccuracy}m, Heading: {pose.OrientationYawAccuracy}°");

            // Create the anchor. This function returns null if it fails.
            ARGeospatialAnchor geospatialAnchor = anchorManager.AddAnchor(latitude, longitude, altitude, rotation);

            if (geospatialAnchor != null)
            {
                // Anchor created successfully. Instantiate the building model as a child.
                Instantiate(buildingPrefab, geospatialAnchor.transform);
                // Convert EunRotation to heading (in degrees)
                float heading = pose.EunRotation.eulerAngles.y;
                Debug.Log($"Successfully placed object at {latitude}, {longitude} with heading {heading}°");
            }
            else
            {
                Debug.LogError($"Failed to create a Geospatial Anchor at {latitude}, {longitude}");
            }
        }
    }
}
