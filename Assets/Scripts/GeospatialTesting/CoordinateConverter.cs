using System;

namespace GeospatialTesting
{
    public static class CoordinateConverter
    {
        private const double a = 6378137.0; // WGS84 semi-major axis
        private const double e = 0.0818191908426215; // WGS84 eccentricity
        private const double k0 = 0.9996; // UTM scale factor
        private const double e1sq = e * e / (1 - e * e);
        private const double pi = Math.PI;

        /// <summary>
        /// Converts a UTM coordinate (Easting, Northing) to a geographic coordinate (Latitude, Longitude).
        /// </summary>
        /// <param name="easting">The Easting value of the UTM coordinate.</param>
        /// <param name="northing">The Northing value of the UTM coordinate.</param>
        /// <param name="utmZone">The UTM zone number (e.g., 10 for California).</param>
        /// <param name="isNorthernHemisphere">True if the coordinate is in the northern hemisphere.</param>
        /// <returns>A tuple containing the converted Latitude and Longitude.</returns>
        public static (double Latitude, double Longitude) ConvertUtmToWgs84(double easting, double northing, int utmZone, bool isNorthernHemisphere)
        {
            double x = easting - 500000.0; // Remove false easting
            double y = isNorthernHemisphere ? northing : northing - 10000000.0; // Remove false northing for southern hemisphere

            double m = y / k0;
            double mu = m / (a * (1 - e * e / 4 - 3 * e * e * e * e / 64 - 5 * e * e * e * e * e * e / 256));

            double phi1 = mu + (3 * e1sq / 2 - 27 * e1sq * e1sq * e1sq / 32) * Math.Sin(2 * mu) +
                          (21 * e1sq * e1sq / 16 - 55 * e1sq * e1sq * e1sq * e1sq / 32) * Math.Sin(4 * mu) +
                          (151 * e1sq * e1sq * e1sq / 96) * Math.Sin(6 * mu);

            double n = a / Math.Sqrt(1 - e * e * Math.Sin(phi1) * Math.Sin(phi1));
            double r = a * (1 - e * e) / Math.Pow(1 - e * e * Math.Sin(phi1) * Math.Sin(phi1), 1.5);
            double d = x / (n * k0);

            double latitude = phi1 - (n * Math.Tan(phi1) / r) * (d * d / 2 - (5 + 3 * Math.Tan(phi1) * Math.Tan(phi1) + 10 * e1sq * Math.Cos(phi1) * Math.Cos(phi1) - 4 * e1sq * e1sq * Math.Cos(phi1) * Math.Cos(phi1) * Math.Cos(phi1) * Math.Cos(phi1) - 9 * e1sq) * d * d * d * d / 24 + (61 + 90 * Math.Tan(phi1) * Math.Tan(phi1) + 298 * e1sq * Math.Cos(phi1) * Math.Cos(phi1) + 45 * Math.Tan(phi1) * Math.Tan(phi1) * Math.Tan(phi1) * Math.Tan(phi1) - 252 * e1sq - 3 * e1sq * e1sq) * d * d * d * d * d * d / 720);

            double longitude = (d - (1 + 2 * Math.Tan(phi1) * Math.Tan(phi1) + e1sq * Math.Cos(phi1) * Math.Cos(phi1)) * d * d * d / 6 + (5 - 2 * e1sq * Math.Cos(phi1) * Math.Cos(phi1) + 28 * Math.Tan(phi1) * Math.Tan(phi1) - 3 * e1sq * e1sq * Math.Cos(phi1) * Math.Cos(phi1) * Math.Cos(phi1) * Math.Cos(phi1) + 8 * e1sq + 24 * Math.Tan(phi1) * Math.Tan(phi1) * Math.Tan(phi1) * Math.Tan(phi1)) * d * d * d * d * d / 120) / Math.Cos(phi1);

            longitude = longitude * 180.0 / pi + (utmZone - 1) * 6 - 177; // Convert to degrees and add zone offset

            latitude = latitude * 180.0 / pi; // Convert to degrees

            return (latitude, longitude);
        }
    }
}
