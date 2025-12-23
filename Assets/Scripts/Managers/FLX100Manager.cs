// Assets/Scripts/Managers/FLX100Manager.cs
using BTP.Devices;
using BTP.Interfaces;
using UnityEngine;

namespace BTP.Managers
{
    public class FLX100Manager : MonoBehaviour
    {
        private IFLX100Device flx100Device;
        private float lastConnectionAttemptTime;
        private const float ReconnectionInterval = 5.0f; // Time in seconds between reconnection attempts

        void Start()
        {
            // For now, we are using the mock device.
            // In the future, we can have a mechanism to switch between real and mock devices.
            flx100Device = new MockFLX100Device();
            flx100Device.Connect();
            lastConnectionAttemptTime = Time.time;
        }

        void Update()
        {
            if (flx100Device == null)
            {
                return;
            }

            if (!flx100Device.IsConnected)
            {
                if (Time.time - lastConnectionAttemptTime > ReconnectionInterval)
                {
                    Debug.Log("Attempting to reconnect to FLX100...");
                    flx100Device.Connect();
                    lastConnectionAttemptTime = Time.time;
                }
            }
            else
            {
                string data = flx100Device.ReadData();
                if (data != null)
                {
                    Debug.Log("FLX100 Data: " + data);
                }
            }
        }

        public bool IsDeviceConnected()
        {
            return flx100Device != null && flx100Device.IsConnected;
        }

        void OnDestroy()
        {
            if (flx100Device != null && flx100Device.IsConnected)
            {
                flx100Device.Disconnect();
            }
        }
    }
}
