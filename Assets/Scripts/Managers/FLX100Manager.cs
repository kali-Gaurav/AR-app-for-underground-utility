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
        // Optional accuracy fields when provided by device
        public double HorizontalAccuracy;
        public double VerticalAccuracy;
        // Timestamp of the fix (UTC)
        public System.DateTime Timestamp;
    }

    public class FLX100Manager : MonoBehaviour
    {
        [Header("Configuration")]
        public BTP.DeviceSettings settings;

        // Public property to let other scripts know the connection status.
        public bool IsConnected { get; private set; } = false;

        // Event to broadcast new parsed data (may be invalid). The Alignment_Manager will listen to this.
        public static event Action<GNSSData> OnGNSSDataReceived;
        // Event to broadcast only verified valid RTK fixes
        public static event Action<GNSSData> OnValidGNSSDataReceived;

        // Last valid fix stored for UI/requests
        private GNSSData _lastValidFix;
        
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
                            // Use a small DTO to parse optional fields safely
                            var dto = JsonUtility.FromJson<RawGnssDto>(text);
                            var jsonData = new GNSSData
                            {
                                Easting = dto.easting,
                                Northing = dto.northing,
                                Elevation = dto.elevation,
                                Status = dto.status ?? string.Empty,
                                HorizontalAccuracy = dto.hAcc >= 0 ? dto.hAcc : -1.0,
                                VerticalAccuracy = dto.vAcc >= 0 ? dto.vAcc : -1.0,
                                Timestamp = DateTime.UtcNow
                            };

                            // Basic validation: ensure numeric fields are finite
                            bool numericOk = !double.IsNaN(jsonData.Easting) && !double.IsNaN(jsonData.Northing) && !double.IsNaN(jsonData.Elevation);
                            jsonData.IsValid = numericOk;

                            // Broadcast raw parsed data to listeners
                            OnGNSSDataReceived?.Invoke(jsonData);

                            // Check RTK status and optional accuracy threshold before marking as valid fix
                            if (jsonData.IsValid && jsonData.Status.Equals("RTK Fixed", StringComparison.OrdinalIgnoreCase))
                            {
                                // Optionally enforce a horizontal accuracy threshold here (configurable later)
                                _lastValidFix = jsonData;
                                OnValidGNSSDataReceived?.Invoke(jsonData);
                            }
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

        /// <summary>
        /// Try to retrieve the last verified RTK fix.
        /// Returns true if a valid fix is available.
        /// </summary>
        public bool TryGetLastValidFix(out GNSSData data)
        {
            if (_lastValidFix.IsValid && !string.IsNullOrEmpty(_lastValidFix.Status))
            {
                data = _lastValidFix;
                return true;
            }
            data = default;
            return false;
        }

        // Internal DTO to parse incoming JSON robustly
        [Serializable]
        private class RawGnssDto
        {
            public double easting = double.NaN;
            public double northing = double.NaN;
            public double elevation = double.NaN;
            public string status = null;
            public double hAcc = -1.0;
            public double vAcc = -1.0;
            public string timestamp = null;
        }

        void OnDestroy()
        {
            // Cleanup if needed
        }
    }
}