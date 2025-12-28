// Assets/Scripts/UI/ConnectionStatusUI.cs
using BTP.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace BTP.UI
{
    public class ConnectionStatusUI : MonoBehaviour
    {
        public Text statusText;
        private FLX100Manager flx100Manager;

        void Start()
        {
            flx100Manager = FindFirstObjectByType<FLX100Manager>(); // Changed FindObjectOfType to FindFirstObjectByType
            if (flx100Manager == null)
            {
                Debug.LogError("FLX100Manager not found in the scene.");
                enabled = false;
            }
        }

        void Update()
        {
            if (flx100Manager != null && statusText != null)
            {
                // This is a simplified representation of the connection status.
                // In a real implementation, the FLX100Manager would expose a more detailed status.
                bool isConnected = flx100Manager.IsConnected; // Changed IsDeviceConnected() to IsConnected property
                statusText.text = "FLX100 Status: " + (isConnected ? "Connected" : "Disconnected");
                statusText.color = isConnected ? Color.green : Color.red;
            }
        }
    }
}