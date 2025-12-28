using UnityEngine;
using GeospatialTesting.Core.Interfaces;
using GeospatialTesting; // For GeoPose struct

namespace GeospatialTesting.Geospatial
{
    public class MockGNSSManager : MonoBehaviour, IGNSSManager
    {
        [Header("Mock GNSS Settings")]
        [Tooltip("Simulated latitude (degrees).")]
        public double mockLatitude = 34.0; 
        [Tooltip("Simulated longitude (degrees).")]
        public double mockLongitude = -118.0; 
        [Tooltip("Simulated altitude (meters).")]
        public double mockAltitude = 100.0;
        [Tooltip("Simulated horizontal accuracy (meters).")]
        public double mockHorizontalAccuracy = 0.05; // 5 cm
        [Tooltip("Simulated vertical accuracy (meters).")]
        public double mockVerticalAccuracy = 0.10;   // 10 cm

        [Tooltip("Set to true to simulate GNSS data availability.")]
        public bool isGNSSDataAvailable = true;

        public bool IsGNSSDataAvailable => isGNSSDataAvailable;

        public GeoPose GetLatestGeoPose()
        {
            return new GeoPose 
            { 
                latitude = mockLatitude, 
                longitude = mockLongitude, 
                altitude = mockAltitude 
            };
        }

        public double GetHorizontalAccuracy()
        {
            return mockHorizontalAccuracy;
        }

        public double GetVerticalAccuracy()
        {
            return mockVerticalAccuracy;
        }

        // You might want to add methods here to update the mock values dynamically for testing.
        public void SetMockGeoPose(double lat, double lon, double alt)
        {
            mockLatitude = lat;
            mockLongitude = lon;
            mockAltitude = alt;
        }

        public void SetMockAccuracy(double hAcc, double vAcc)
        {
            mockHorizontalAccuracy = hAcc;
            mockVerticalAccuracy = vAcc;
        }
    }
}