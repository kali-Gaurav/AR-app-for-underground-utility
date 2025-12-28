namespace GeospatialTesting.Core.Interfaces
{
    public interface IGNSSManager
    {
        // Returns true if high-accuracy GNSS data is currently available
        bool IsGNSSDataAvailable { get; }

        // Returns the latest high-accuracy GeoPose
        GeoPose GetLatestGeoPose();

        // Returns horizontal accuracy (in meters) of the latest GeoPose
        double GetHorizontalAccuracy();

        // Returns vertical accuracy (in meters) of the latest GeoPose
        double GetVerticalAccuracy();
    }
}