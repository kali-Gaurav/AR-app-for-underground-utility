// In file: Assets/Scripts/Data/DeviceSettings.cs
using UnityEngine;

namespace BTP
{
    [CreateAssetMenu(fileName = "DeviceSettings", menuName = "BTP/Device Settings")]
    public class DeviceSettings : ScriptableObject
    {
        [Header("FLX100 Connection")]
        [Tooltip("The IP address of the FLX100 device.")]
        public string Flx100_IPAddress = "192.168.1.10";
        [Tooltip("The port for the data stream.")]
        public int Flx100_Port = 8080;
    }
}