using System.Collections.Generic;
using GeospatialTesting; // For UTMSurveyPoint

namespace GeospatialTesting.Devices // Changed namespace
{
    public interface IFLX100Device
    {
        bool IsConnected { get; }
        
        // Attempts to connect to the FLX100 device.
        bool Connect();

        // Disconnects from the FLX100 device.
        void Disconnect();

        // Retrieves a list of UTM survey points from the FLX100 device.
        // This method should be asynchronous as data retrieval might take time.
        // In a real implementation, this would likely be an event-driven system
        // or a continuous stream. For simplicity, we'll model it as a query for now.
        List<UTMSurveyPoint> GetSurveyPoints();
    }
}