// In file: Assets/Scripts/Managers/FLX100Manager.cs
using UnityEngine;
using System.Collections;
using UnityEngine.Networking;
using System;

namespace BTP.Managers
{
    // A simple data structure for the parsed GNSS data.
    public struct GNSSData
    {
        public double Easting;
        public double Northing;
        public double Elevation;
        public bool IsValid;
        // As per recommendation, adding RTK status
        public string Status; 
    }

    public class FLX100Manager : MonoBehaviour
    {
        [Header("Configuration")]
        public BTP.DeviceSettings settings;

        // Public property to let other scripts know the connection status.
        public bool IsConnected { get; private set; } = false;

        // Event to broadcast new data. The Alignment_Manager will listen to this.
        public static event Action<GNSSData> OnGNSSDataReceived;
        
        public static FLX100Manager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
            }
            else
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
        }

        private void Start()
        {
            if (settings == null)
            {
                Debug.LogError("DeviceSettings not assigned to FLX100Manager!");
                return;
            }
            // Start trying to connect and get data.
            StartCoroutine(StreamDataCoroutine());
        }

        private IEnumerator StreamDataCoroutine()
        {
            string url = $"http://{settings.Flx100_IPAddress}:{settings.Flx100_Port}/coordinates";
            Debug.Log($"[FLX100Manager] Attempting to stream from: {url}");

            while (true)
            {
                using (UnityWebRequest request = UnityWebRequest.Get(url))
                {
                    yield return request.SendWebRequest();

                    if (request.result == UnityWebRequest.Result.Success)
                    {
                        IsConnected = true;
                        // Try to parse the data. The server should return JSON like:
                        // { "easting": 123.45, "northing": 678.90, "elevation": 10.0, "status": "RTK Fixed" }
                        try
                        {
                            var text = request.downloadHandler.text;
                            var jsonData = JsonUtility.FromJson<GNSSData>(text);
                            jsonData.IsValid = true;
                            OnGNSSDataReceived?.Invoke(jsonData); // Broadcast the new data.
                        }
                        catch (Exception e)
                        {
                            Debug.LogWarning($"[FLX100Manager] Error parsing data: {e.Message}");
                        }
                    }
                    else
                    {
                        IsConnected = false;
                        Debug.LogWarning($"[FLX100Manager] Connection error: {request.error}");
                    }
                }
                // Wait for 1 second before trying again.
                yield return new WaitForSeconds(1.0f);
            }
        }

        void OnDestroy()
        {
            // Cleanup if needed
        }
    }
}