// In file: Assets/Scripts/Geospatial/CoordinateConverter.cs
using UnityEngine;
using ProjNet.CoordinateSystems;
using ProjNet.CoordinateSystems.Transformations;
using GeoAPI.CoordinateSystems;
using GeoAPI.CoordinateSystems.Transformations; // Added
using GeoAPI.Geometries;

namespace GeospatialTesting
{
    public static class CoordinateConverter
    {
        private static readonly CoordinateSystemFactory _csFactory = new CoordinateSystemFactory();
        private static readonly CoordinateTransformationFactory _ctFactory = new CoordinateTransformationFactory();

        /// <summary>
        /// Converts a UTM coordinate to WGS84 Latitude and Longitude.
        /// </summary>
        public static void ConvertUtmToWgs84(double easting, double northing, int utmZone, bool isNorthernHemisphere, out double latitude, out double longitude)
        {
            IProjectedCoordinateSystem utm = CreateUtmCoordinateSystem(utmZone, isNorthernHemisphere);
            IGeographicCoordinateSystem wgs84 = GeographicCoordinateSystem.WGS84;

            ICoordinateTransformation transformation = _ctFactory.CreateFromCoordinateSystems(utm, wgs84);

            double[] fromPoint = { easting, northing };
            double[] toPoint = transformation.MathTransform.Transform(fromPoint);

            longitude = toPoint[0];
            latitude = toPoint[1];
        }

        /// <summary>
        /// Converts a WGS84 Latitude and Longitude to a UTM coordinate.
        /// </summary>
        public static (double Easting, double Northing, int Zone, bool IsNorthernHemisphere) ConvertWgs84ToUtm(double latitude, double longitude)
        {
            int zone = GetUtmZone(longitude);
            bool isNorthern = latitude >= 0;

            IProjectedCoordinateSystem utm = CreateUtmCoordinateSystem(zone, isNorthern);
            IGeographicCoordinateSystem wgs84 = GeographicCoordinateSystem.WGS84;
            
            ICoordinateTransformation transformation = _ctFactory.CreateFromCoordinateSystems(wgs84, utm);

            double[] fromPoint = { longitude, latitude };
            double[] toPoint = transformation.MathTransform.Transform(fromPoint);

            return (toPoint[0], toPoint[1], zone, isNorthern);
        }

        /// <summary>
        /// Converts a target WGS84 coordinate into a Unity world space Vector3, relative to a given origin WGS84 coordinate.
        /// This is the primary method for placing objects in the scene based on GPS data.
        /// </summary>
        /// <param name="latitude">Target latitude.</param>
        /// <param name="longitude">Target longitude.</param>
        /// <param name="originLatitude">Origin (local (0,0,0)) latitude.</param>
        /// <param name="originLongitude">Origin (local (0,0,0)) longitude.</param>
        /// <returns>A Vector3 representing the position in Unity's world space (Y-up).</returns>
        public static Vector3 ConvertWgs84ToUnity(double latitude, double longitude, double originLatitude, double originLongitude)
        {
            var targetUtm = ConvertWgs84ToUtm(latitude, longitude);
            var originUtm = ConvertWgs84ToUtm(originLatitude, originLongitude);

            // Ensure they are in the same zone for direct comparison. If not, this simple offset is not accurate.
            if (targetUtm.Zone != originUtm.Zone)
            {
                Debug.LogWarning("Coordinate conversion spans UTM zones. The resulting position may be inaccurate.");
            }

            // Calculate the difference in UTM coordinates.
            // Note: In Unity's coordinate system, Z is typically forward. We map UTM Northing to Z.
            float x = (float)(targetUtm.Easting - originUtm.Easting);
            float y = 0; // We assume a flat plane for now. Elevation would be handled separately.
            float z = (float)(targetUtm.Northing - originUtm.Northing);

            return new Vector3(x, y, z);
        }


        private static IProjectedCoordinateSystem CreateUtmCoordinateSystem(int zone, bool isNorthernHemisphere)
        {
            return ProjectedCoordinateSystem.WGS84_UTM(zone, isNorthernHemisphere);
        }

        private static int GetUtmZone(double longitude)
        {
            // Simple calculation for UTM zone.
            return (int)((longitude + 180) / 6) + 1;
        }
    }
}
