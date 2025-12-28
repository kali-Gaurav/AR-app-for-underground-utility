using UnityEngine;
using System.Collections.Generic;
using GeospatialTesting; // For UTMSurveyPoint
using GeospatialTesting.Devices; // For IFLX100Device

namespace GeospatialTesting.Devices
{
    public class MockFLX100Device : MonoBehaviour, IFLX100Device
    {
        private bool isConnected;
        private int dataIndex;
        private float lastReadTime;
        private const float ReadInterval = 2.0f; // Time in seconds between data reads
        // Added horizontal and vertical accuracy (e.g., 0.05, 0.10 meters)
        private readonly string[] mockData = {
            "Point1,10.0,20.0,30.0,0.05,0.10", 
            "Point2,11.5,21.5,31.5,0.03,0.08",
            "Point3,12.1,22.2,32.3,0.07,0.15"
        };

        public bool IsConnected => isConnected;

        public bool Connect()
        {
            Debug.Log("Mock FLX100 device connected.");
            isConnected = true;
            lastReadTime = Time.time;
            return true;
        }

        public void Disconnect()
        {
            Debug.Log("Mock FLX100 device disconnected.");
            isConnected = false;
        }

        public List<UTMSurveyPoint> GetSurveyPoints()
        {
            List<UTMSurveyPoint> points = new List<UTMSurveyPoint>();

            if (!isConnected || Time.time - lastReadTime < ReadInterval)
            {
                return points;
            }

            lastReadTime = Time.time;

            if (dataIndex >= mockData.Length)
            {
                dataIndex = 0;
            }

            string line = mockData[dataIndex++];
            string[] values = line.Split(',');

            // Now expecting 6 values: name, easting, northing, altitude, horizontalAccuracy, verticalAccuracy
            if (values.Length >= 6) 
            {
                try
                {
                    points.Add(new UTMSurveyPoint {
                        name = values[0].Trim(),
                        easting = double.Parse(values[1].Trim()),
                        northing = double.Parse(values[2].Trim()),
                        altitude = double.Parse(values[3].Trim()),
                        horizontalAccuracy = double.Parse(values[4].Trim()), // Parse horizontal accuracy
                        verticalAccuracy = double.Parse(values[5].Trim())   // Parse vertical accuracy
                    });
                }
                catch (System.FormatException e)
                {
                    Debug.LogError($"MockFLX100Device: Error parsing mock data line '{line}': {e.Message}");
                }
            } else if (values.Length >= 4) { // Fallback for old format if needed, though ideally consistent
                try
                {
                    points.Add(new UTMSurveyPoint {
                        name = values[0].Trim(),
                        easting = double.Parse(values[1].Trim()),
                        northing = double.Parse(values[2].Trim()),
                        altitude = double.Parse(values[3].Trim()),
                        horizontalAccuracy = -1.0, // Indicate unknown/default accuracy
                        verticalAccuracy = -1.0    // Indicate unknown/default accuracy
                    });
                }
                catch (System.FormatException e)
                {
                    Debug.LogError($"MockFLX100Device: Error parsing mock data line (old format) '{line}': {e.Message}");
                }
            }
            return points;
        }
    }
}