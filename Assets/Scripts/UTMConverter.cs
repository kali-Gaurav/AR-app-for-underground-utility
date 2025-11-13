using System;
using Mathd = System.Math; // Using an alias for clarity

namespace CoordinateConversion
{
    /// <summary>
    /// Provides methods to convert UTM coordinates to Latitude/Longitude (WGS84).
    /// This is a C# port of the C code from https://www.gpsy.com/gpsinfo/geotoutm/
    /// </summary>
    public static class UTMConverter
    {
        private const double WGS84_A = 6378137.0; // Major axis
        private const double WGS84_E2 = 0.00669437999014; // First eccentricity squared
        private const double UTM_K0 = 0.9996; // UTM scale factor

        public static (double Latitude, double Longitude) ToLatLon(double easting, double northing, int utmZone, bool isNorthHemisphere)
        {
            if (!isNorthHemisphere)
            {
                northing = 10000000.0 - northing;
            }

            double arc = northing / UTM_K0;
            double mu = arc / (WGS84_A * (1.0 - Mathd.Pow(WGS84_E2, 1) / 4.0 - 3.0 * Mathd.Pow(WGS84_E2, 2) / 64.0 - 5.0 * Mathd.Pow(WGS84_E2, 3) / 256.0));

            double ei = (1.0 - Mathd.Pow((1.0 - WGS84_E2), 0.5)) / (1.0 + Mathd.Pow((1.0 - WGS84_E2), 0.5));

            double ca = 3.0 * ei / 2.0 - 27.0 * Mathd.Pow(ei, 3) / 32.0;
            double cb = 21.0 * Mathd.Pow(ei, 2) / 16.0 - 55.0 * Mathd.Pow(ei, 4) / 32.0;
            double cc = 151.0 * Mathd.Pow(ei, 3) / 96.0;
            double cd = 1097.0 * Mathd.Pow(ei, 4) / 512.0;
            double phi1 = mu + ca * Mathd.Sin(2.0 * mu) + cb * Mathd.Sin(4.0 * mu) + cc * Mathd.Sin(6.0 * mu) + cd * Mathd.Sin(8.0 * mu);

            double n0 = WGS84_A / Mathd.Pow((1.0 - Mathd.Pow(WGS84_E2 * Mathd.Sin(phi1), 2)), 0.5);
            double r0 = WGS84_A * (1.0 - WGS84_E2) / Mathd.Pow((1.0 - WGS84_E2 * Mathd.Pow(Mathd.Sin(phi1), 2)), 1.5);
            double fact1 = n0 * Mathd.Tan(phi1) / r0;

            double e2_prime = WGS84_E2 / (1.0 - WGS84_E2);
            double fact2 = 0.5 * Mathd.Pow(easting / (n0 * UTM_K0), 2);
            double fact3 = (5.0 + 3.0 * Mathd.Pow(Mathd.Tan(phi1), 2) + 10.0 * e2_prime * Mathd.Pow(Mathd.Cos(phi1), 2) - 4.0 * Mathd.Pow(e2_prime, 2) * Mathd.Pow(Mathd.Cos(phi1), 4) - 9.0 * e2_prime * Mathd.Pow(Mathd.Sin(phi1), 2)) * Mathd.Pow(easting / (n0 * UTM_K0), 4) / 24.0;
            double fact4 = (61.0 + 90.0 * Mathd.Pow(Mathd.Tan(phi1), 2) + 298.0 * e2_prime * Mathd.Pow(Mathd.Cos(phi1), 2) + 45.0 * Mathd.Pow(Mathd.Tan(phi1), 4) - 252.0 * e2_prime * Mathd.Pow(Mathd.Sin(phi1), 2) - 3.0 * Mathd.Pow(e2_prime, 2) * Mathd.Pow(Mathd.Cos(phi1), 4)) * Mathd.Pow(easting / (n0 * UTM_K0), 6) / 720.0;

            double lof1 = easting / (n0 * UTM_K0);
            double lof2 = (1.0 + 2.0 * Mathd.Pow(Mathd.Tan(phi1), 2) + e2_prime * Mathd.Pow(Mathd.Cos(phi1), 2)) * Mathd.Pow(easting / (n0 * UTM_K0), 3) / 6.0;
            double lof3 = (5.0 - 2.0 * e2_prime * Mathd.Pow(Mathd.Cos(phi1), 2) + 28.0 * Mathd.Pow(Mathd.Tan(phi1), 2) - 3.0 * Mathd.Pow(e2_prime, 2) * Mathd.Pow(Mathd.Cos(phi1), 4) + 8.0 * e2_prime * Mathd.Pow(Mathd.Sin(phi1), 2) + 24.0 * Mathd.Pow(Mathd.Tan(phi1), 4)) * Mathd.Pow(easting / (n0 * UTM_K0), 5) / 120.0;

            double delta_phi = fact1 * (fact2 - fact3 + fact4);
            double latitude = (phi1 - delta_phi) * (180.0 / Mathd.PI);

            double zone_central_lon = (utmZone - 1.0) * 6.0 - 180.0 + 3.0;
            double delta_lon = (lof1 - lof2 + lof3) / Mathd.Cos(phi1);
            double longitude = (zone_central_lon + delta_lon * (180.0 / Mathd.PI));

            // Negate latitude if in southern hemisphere
            if (!isNorthHemisphere)
            {
                latitude = -latitude;
            }

            return (latitude, longitude);
        }
    }
}