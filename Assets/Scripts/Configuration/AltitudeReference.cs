namespace GeospatialTesting.Configuration
{
    public enum AltitudeReference
    {
        Ellipsoid, // Altitude is relative to the WGS84 ellipsoid
        Geoid      // Altitude is relative to the geoid (e.g., EGM96 mean sea level)
    }
}