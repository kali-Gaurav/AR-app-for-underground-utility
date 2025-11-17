using UnityEngine;

/// <summary>
/// A simple struct to represent a 3D vector using double-precision floating-point numbers.
/// </summary>
public struct Vector3d
{
    public double x, y, z;
    public static readonly Vector3d zero = new Vector3d(0, 0, 0);
    public Vector3d(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }
}

namespace AssetManager
{
    /// <summary>
    /// Manages the conversion between WGS84 (Latitude, Longitude, Altitude) and a local
    /// East-North-Up (ENU) Cartesian coordinate system centered on a reference point.
    /// Implemented as a Singleton.
    /// </summary>
    public class GeoReferenceManager : MonoBehaviour
    {
        public static GeoReferenceManager Instance { get; private set; }

        // WGS84 ellipsoid parameters
        private const double WGS84_A = 6378137.0; // Semi-major axis
        private const double WGS84_E2 = 0.00669437999014; // First eccentricity squared

        private double _refLat;
        private double _refLon;
        private double _refAlt;

        // New members for UTM reference
        private double _refEasting;
        private double _refNorthing;
        private bool _isUtmReference = false;

        private double _refX;
        private double _refY;
        private double _refZ;

        private bool _isReferenceSet = false;

        /// <summary>
        /// Gets whether the reference point has been set.
        /// </summary>
        public bool IsReferenceSet => _isReferenceSet;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Sets the reference point (origin) for the local ENU coordinate system.
        /// </summary>
        /// <param name="latitude">Reference latitude in degrees.</param>
        /// <param name="longitude">Reference longitude in degrees.</param>
        /// <param name="altitude">Reference altitude in meters (WGS84 ellipsoid height).</param>
        public void SetReference(double latitude, double longitude, double altitude)
        {
            _refLat = latitude;
            _refLon = longitude;
            _refAlt = altitude;

            // Convert the reference lat/lon/alt to ECEF (Earth-Centered, Earth-Fixed) coordinates
            Wgs84ToEcef(_refLat, _refLon, _refAlt, out _refX, out _refY, out _refZ);

            _isReferenceSet = true;
            Debug.Log($"GeoReferenceManager: Reference point set to Lat: {_refLat}, Lon: {_refLon}, Alt: {_refAlt}");
        }

        /// <summary>
        /// Sets the reference point (origin) using UTM coordinates.
        /// </summary>
        /// <param name="easting">Reference Easting in meters.</param>
        /// <param name="northing">Reference Northing in meters.</param>
        /// <param name="altitude">Reference altitude in meters.</param>
        public void SetReferenceUTM(double easting, double northing, double altitude)
        {
            _refEasting = easting;
            _refNorthing = northing;
            _refAlt = altitude;
            _isUtmReference = true;
            _isReferenceSet = true;
            Debug.Log($"GeoReferenceManager: UTM Reference point set to E: {_refEasting}, N: {_refNorthing}, Alt: {_refAlt}");
        }

        /// <summary>
        /// Converts WGS84 coordinates to the local East-North-Up (ENU) coordinate system.
        /// </summary>
        /// <returns>A Vector3d representing the (East, North, Up) coordinates.</returns>
        public Vector3d Wgs84ToEnu(double latitude, double longitude, double altitude)
        {
            if (!_isReferenceSet)
            {
                Debug.LogError("GeoReferenceManager: Reference point is not set. Call SetReference() first.");
                return Vector3d.zero;
            }

            Wgs84ToEcef(latitude, longitude, altitude, out double x, out double y, out double z);

            double dx = x - _refX;
            double dy = y - _refY;
            double dz = z - _refZ;

            double latRad = _refLat * Mathf.Deg2Rad;
            double lonRad = _refLon * Mathf.Deg2Rad;

            double sinLat = System.Math.Sin(latRad);
            double cosLat = System.Math.Cos(latRad);
            double sinLon = System.Math.Sin(lonRad);
            double cosLon = System.Math.Cos(lonRad);

            double east = -sinLon * dx + cosLon * dy;
            double north = -sinLat * cosLon * dx - sinLat * sinLon * dy + cosLat * dz;
            double up = cosLat * cosLon * dx + cosLat * sinLon * dy + sinLat * dz;

            return new Vector3d(east, north, up);
        }

        /// <summary>
        /// Converts a UTM coordinate to the local East-North-Up (ENU) coordinate system,
        /// relative to the UTM reference point.
        /// </summary>
        /// <returns>A Vector3d representing the (East, North, Up) coordinates relative to the origin.</returns>
        public Vector3d UtmToEnu(double easting, double northing, double altitude)
        {
            if (!_isUtmReference)
            {
                Debug.LogError("GeoReferenceManager: UTM reference point is not set. Call SetReferenceUTM() first.");
                return Vector3d.zero;
            }

            // When the reference is UTM, the conversion is a simple subtraction.
            // This gives us the local ENU offset directly.
            double east = easting - _refEasting;
            double north = northing - _refNorthing;
            double up = altitude - _refAlt;

            return new Vector3d(east, north, up);
        }
        /// <summary>
        /// Converts WGS84 coordinates to UTM Easting and Northing.
        /// This is a simplified conversion and assumes a single UTM zone for the local area.
        /// It is primarily for normalizing points relative to a UTM origin.
        /// </summary>
        /// <returns>A tuple containing (Easting, Northing).</returns>
        public (double Easting, double Northing) Wgs84ToUtm(double latitude, double longitude)
        {
            if (!_isUtmReference)
            {
                Debug.LogWarning("GeoReferenceManager: Wgs84ToUtm called without a UTM reference. Result may be inaccurate if point is far from origin.");
            }

            Wgs84ToEcef(latitude, longitude, _refAlt, out double x, out double y, out double z);

            double dx = x - _refX;
            double dy = y - _refY;

            // This is a simplified local tangent plane projection, which is sufficient for normalization.
            double easting = _refEasting + dy;
            double northing = _refNorthing + dx;

            return (easting, northing);
        }

        private void Wgs84ToEcef(double lat, double lon, double alt, out double x, out double y, out double z)
        {
            double latRad = lat * Mathf.Deg2Rad;
            double lonRad = lon * Mathf.Deg2Rad;
            double n = WGS84_A / System.Math.Sqrt(1.0 - WGS84_E2 * System.Math.Sin(latRad) * System.Math.Sin(latRad));

            x = (n + alt) * System.Math.Cos(latRad) * System.Math.Cos(lonRad);
            y = (n + alt) * System.Math.Cos(latRad) * System.Math.Sin(lonRad);
            z = (n * (1.0 - WGS84_E2) + alt) * System.Math.Sin(latRad);
        }

        /// <summary>
        /// Resets the reference point, clearing the ENU coordinate system origin.
        /// </summary>
        public void ResetReference()
        {
            _isUtmReference = false;
            _isReferenceSet = false;
        }
    }
}