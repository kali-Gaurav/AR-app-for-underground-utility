using System.Collections.Generic;
using GeospatialTesting; // For UTMSurveyPoint and BimData
using GeospatialTesting.Devices; // For IFLX100Device
using UnityEngine; // For Debug.Log
using BTP.Interfaces; // Added for ISurveyPointReader

namespace GeospatialTesting.Readers // Changed namespace
{
    // Assuming ISurveyPointReader's BimData is compatible or replaced by GeospatialTesting.Core.BimData
    public class Flx100SurveyPointReader : ISurveyPointReader // Assuming ISurveyPointReader is defined elsewhere
    {
        private readonly IFLX100Device flx100Device;

        public Flx100SurveyPointReader(IFLX100Device flx100Device)
        {
            this.flx100Device = flx100Device;
        }

        public IEnumerator<BimData> ReadPoints()
        {
            if (!flx100Device.IsConnected)
            {
                if (!flx100Device.Connect())
                {
                    Debug.LogError("Flx100SurveyPointReader: Failed to connect to FLX100 device.");
                    yield break; // Exit if connection fails
                }
            }

            // In a live scenario, this would likely be a continuous stream of data.
            // For now, we'll poll GetSurveyPoints().
            while (flx100Device.IsConnected)
            {
                List<UTMSurveyPoint> utmPoints = flx100Device.GetSurveyPoints();
                foreach (var utmPoint in utmPoints)
                {
                    yield return new BimData {
                        UtmPoint = utmPoint,
                        ComponentName = utmPoint.name,
                        Category = "",
                        Type = "",
                        Level = "",
                        Family = "",
                        Width = "",
                        Depth = "",
                        OrderedDate = "",
                        DeliveryDate = "",
                        ContractorName = "",
                        ContractorEmail = "",
                        ContractorPhone = ""
                    };
                }
                // Removed yield return null;
            }
        }
        // Removed ParseAndValidateData as its logic is now within MockFLX100Device or GetSurveyPoints
    }
}
