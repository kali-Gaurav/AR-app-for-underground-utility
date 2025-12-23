// Assets/Scripts/Devices/MockFLX100Device.cs
using BTP.Interfaces;
using UnityEngine;

namespace BTP.Devices
{
    public class MockFLX100Device : IFLX100Device
    {
        private bool isConnected;
        private int dataIndex;
        private float lastReadTime;
        private const float ReadInterval = 2.0f; // Time in seconds between data reads
        private readonly string[] mockData = {
            "Point1,10,20,30",
            "Point2,11,21,31",
            "Point3,12,22,32"
        };

        public void Connect()
        {
            Debug.Log("Mock FLX100 device connected.");
            isConnected = true;
            lastReadTime = Time.time;
        }

        public void Disconnect()
        {
            Debug.Log("Mock FLX100 device disconnected.");
            isConnected = false;
        }

        public string ReadData()
        {
            if (!isConnected || Time.time - lastReadTime < ReadInterval)
            {
                return null;
            }

            lastReadTime = Time.time;

            if (dataIndex >= mockData.Length)
            {
                dataIndex = 0;
            }

            return mockData[dataIndex++];
        }

        public bool IsConnected => isConnected;
    }
}
