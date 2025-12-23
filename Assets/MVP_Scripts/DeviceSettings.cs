// In file: Assets/MVP_Scripts/DeviceSettings.cs
using UnityEngine;

[CreateAssetMenu(fileName = "DeviceSettings_MVP", menuName = "MVP_Config/Device Settings")]
public class DeviceSettings : ScriptableObject
{
    [Header("FLX100 Connection")]
    [Tooltip("IP address of the FLX100 receiver.")]
    public string Flx100_IPAddress = "192.168.1.100";

    [Tooltip("Port for the FLX100 data stream.")]
    public int Flx100_Port = 8080;
}
