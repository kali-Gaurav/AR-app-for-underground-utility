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
        /// <param name="latitude">Output: The converted Latitude.</param>
        /// <param name="longitude">Output: The converted Longitude.</param>
        public static void ConvertUtmToWgs84(double easting, double northing, int utmZone, bool isNorthernHemisphere, out double latitude, out double longitude)
        {
            double x = easting - 500000.0; // Remove false easting
            double y = isNorthernHemisphere ? northing : northing - 10000000.0; // Remove false northing for southern hemisphere

            double m = y / k0;
            double mu = m / (a * (1 - e * e / 4 - 3 * Math.Pow(e, 4) / 64 - 5 * Math.Pow(e, 6) / 256));

            double e1 = (1 - Math.Sqrt(1 - e * e)) / (1 + Math.Sqrt(1 - e * e));

            double phi1Rad = mu +
                             (3 * e1 / 2 - 27 * Math.Pow(e1, 3) / 32) * Math.Sin(2 * mu) +
                             (21 * e1 * e1 / 16 - 55 * Math.Pow(e1, 4) / 32) * Math.Sin(4 * mu) +
                             (151 * Math.Pow(e1, 3) / 96) * Math.Sin(6 * mu);

            double n1 = a / Math.Sqrt(1 - e * e * Math.Sin(phi1Rad) * Math.Sin(phi1Rad));
            double t1 = Math.Tan(phi1Rad) * Math.Tan(phi1Rad);
            double c1 = e1sq * Math.Cos(phi1Rad) * Math.Cos(phi1Rad);
            double r1 = a * (1 - e * e) / Math.Pow(1 - e * e * Math.Sin(phi1Rad) * Math.Sin(phi1Rad), 1.5);
            double d = x / (n1 * k0);

            double latRad = phi1Rad - (n1 * Math.Tan(phi1Rad) / r1) *
                (d * d / 2 -
                (5 + 3 * t1 + 10 * c1 - 4 * c1 * c1 - 9 * e1sq) * Math.Pow(d, 4) / 24 +
                (61 + 90 * t1 + 298 * c1 + 45 * t1 * t1 - 252 * e1sq - 3 * c1 * c1) * Math.Pow(d, 6) / 720);

            double lonRad = (d -
                             (1 + 2 * t1 + c1) * Math.Pow(d, 3) / 6 +
                             (5 - 2 * c1 + 28 * t1 - 3 * c1 * c1 + 8 * e1sq + 24 * t1 * t1) * Math.Pow(d, 5) / 120) /
                            Math.Cos(phi1Rad);

            longitude = (lonRad * 180 / pi) + (utmZone - 1) * 6 - 180 + 3;
            latitude = latRad * 180 / pi;
        }

        public static (double Easting, double Northing, int Zone, bool IsNorthernHemisphere) ConvertWgs84ToUtm(double latitude, double longitude)
        {
            double latRad = latitude * pi / 180;
            double lonRad = longitude * pi / 180;

            int zone = (int)Math.Floor(longitude / 6) + 31;
            double lonOrigin = (zone - 1) * 6 - 180 + 3;
            double lonOriginRad = lonOrigin * pi / 180;

            double n = a / Math.Sqrt(1 - e * e * Math.Sin(latRad) * Math.Sin(latRad));
            double t = Math.Tan(latRad) * Math.Tan(latRad);
            double c = e1sq * Math.Cos(latRad) * Math.Cos(latRad);
            double A = Math.Cos(latRad) * (lonRad - lonOriginRad);

            double M = a * ((1 - e * e / 4 - 3 * e * e * e * e / 64 - 5 * e * e * e * e * e * e / 256) * latRad -
                             (3 * e * e / 8 + 3 * e * e * e * e / 32 + 45 * e * e * e * e * e * e / 1024) * Math.Sin(2 * latRad) +
                             (15 * e * e * e * e / 256 + 45 * e * e * e * e * e * e / 1024) * Math.Sin(4 * latRad) -
                             (35 * e * e * e * e * e * e / 3072) * Math.Sin(6 * latRad));

            double easting = k0 * n * (A + (1 - t + c) * A * A * A / 6 + (5 - 18 * t + t * t + 72 * c - 58 * e1sq) * A * A * A * A * A / 120) + 500000;
            double northing = k0 * (M + n * Math.Tan(latRad) * (A * A / 2 + (5 - t + 9 * c + 4 * c * c) * A * A * A * A / 24 + (61 - 58 * t + t * t + 600 * c - 330 * e1sq) * A * A * A * A * A * A / 720));

            if (latitude < 0)
            {
                northing += 10000000;
            }

            return (easting, northing, zone, latitude > 0);
        }
    }
}