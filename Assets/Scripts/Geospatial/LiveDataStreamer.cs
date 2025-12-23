using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;

namespace GeospatialTesting
{
    /// <summary>
    /// Represents a single live coordinate update from FLX100 GNSS receiver.
    /// </summary>
    [Serializable]
    public struct LiveCoordinateData
    {
        public double easting;
        public double northing;
        public double height;
        public int utmZone;
        public bool isNorthernHemisphere;
        public float horizontalAccuracy;
        public float verticalAccuracy;
        public long timestamp;

        public double Latitude
        {
            get
            {
                CoordinateConverter.ConvertUtmToWgs84(easting, northing, utmZone, isNorthernHemisphere, out double latitude, out _);
                return latitude;
            }
        }
        public double Longitude
        {
            get
            {
                CoordinateConverter.ConvertUtmToWgs84(easting, northing, utmZone, isNorthernHemisphere, out _, out double longitude);
                return longitude;
            }
        }
    }

    /// <summary>
    /// Manages real-time data streaming from Trimble FLX100 GNSS receiver.
    /// Handles coordinate updates, accuracy monitoring, and data validation.
    /// </summary>
    public class LiveDataStreamer : MonoBehaviour
    {
        [Header("FLX100 Connection Settings")]
        [Tooltip("IP address of the FLX100 receiver")]
        // TODO: This should be made configurable, e.g., by reading it from a configuration file.
        [SerializeField] private string flx100IPAddress = "192.168.1.100";

        [Tooltip("Port for FLX100 data stream")]
        [SerializeField] private int flx100Port = 8080;

        [Tooltip("Update interval in seconds")]
        [SerializeField] private float updateInterval = 0.5f;

        [Header("Accuracy Thresholds")]
        [Tooltip("Minimum horizontal accuracy required (meters)")]
        [SerializeField] private float minHorizontalAccuracy = 0.02f; // 2cm

        [Tooltip("Minimum vertical accuracy required (meters)")]
        [SerializeField] private float minVerticalAccuracy = 0.05f; // 5cm

        // Note: UI text fields removed as requested - status updates handled by GeospatialUIManager

        public event Action<bool> OnAccuracyThresholdChanged;

        private Coroutine _streamingCoroutine;
        private List<LiveCoordinateData> _lastValidData;
        private bool _isHighAccuracy = false;
        private float _lastUpdateTime;

        private void Start()
        {
            StartStreaming();
        }

        private void OnDestroy()
        {
            StopStreaming();
        }

        /// <summary>
        /// Starts the data streaming from FLX100 receiver.
        /// </summary>
        public void StartStreaming()
        {
            if (_streamingCoroutine != null) StopCoroutine(_streamingCoroutine);
            _streamingCoroutine = StartCoroutine(StreamDataCoroutine());
            UpdateStatus("Starting FLX100 data stream...");
        }

        /// <summary>
        /// Stops the data streaming.
        /// </summary>
        public void StopStreaming()
        {
            if (_streamingCoroutine != null)
            {
                StopCoroutine(_streamingCoroutine);
                _streamingCoroutine = null;
            }
            UpdateStatus("FLX100 data stream stopped.");
        }

        /// <summary>
        /// Coroutine that continuously fetches data from FLX100 receiver.
        /// </summary>
        private IEnumerator StreamDataCoroutine()
        {
            string url = $"http://{flx100IPAddress}:{flx100Port}/coordinates";

            while (true)
            {
                yield return new WaitForSeconds(updateInterval);

                using (UnityWebRequest request = UnityWebRequest.Get(url))
                {
                    yield return request.SendWebRequest();

                    if (request.result == UnityWebRequest.Result.Success)
                    {
                        try
                        {
                            // Note: JsonUtility does not support deserializing a top-level JSON array.
                            // The JSON response from the server must be a JSON object that contains the array.
                            // For example: {"coordinates": [...]}.
                            // If the server returns a raw array, you will need to use a different JSON library (e.g., Newtonsoft.Json)
                            // or wrap the JSON response in a wrapper class.
                            var data = JsonUtility.FromJson<List<LiveCoordinateData>>(request.downloadHandler.text);
                            ProcessCoordinateData(data);
                        }
                        catch (Exception e)
                        {
                            UpdateStatus($"Error parsing FLX100 data: {e.Message}");
                        }
                    }
                    else
                    {
                        UpdateStatus($"FLX100 connection error: {request.error}");
                    }
                }
            }
        }

        /// <summary>
        /// Processes incoming coordinate data and validates accuracy.
        /// </summary>
        private void ProcessCoordinateData(List<LiveCoordinateData> data)
        {
            // Validate data integrity
            if (data == null || data.Count == 0)
            {
                UpdateStatus("Invalid coordinate data received from FLX100.");
                return;
            }

            foreach (var d in data)
            {
                if (!IsValidCoordinateData(d))
                {
                    UpdateStatus("Invalid coordinate data received from FLX100.");
                    return;
                }
            }

            // Check accuracy thresholds
            bool currentHighAccuracy = true;
            foreach (var d in data)
            {
                if (!IsHighAccuracy(d))
                {
                    currentHighAccuracy = false;
                    break;
                }
            }

            if (currentHighAccuracy != _isHighAccuracy)
            {
                _isHighAccuracy = currentHighAccuracy;
                OnAccuracyThresholdChanged?.Invoke(_isHighAccuracy);
            }

            // Store valid data
            _lastValidData = data;
            _lastUpdateTime = Time.time;

            // Note: UI updates removed - handled by GeospatialUIManager via events

            // Notify listeners
            MessageBus.Publish(new LiveDataUpdate(data));

            UpdateStatus($"FLX100 data updated - High Accuracy: {_isHighAccuracy}");
        }

        /// <summary>
        /// Validates the integrity of coordinate data.
        /// </summary>
        private bool IsValidCoordinateData(LiveCoordinateData data)
        {
            return data.easting > 0 && data.northing > 0 &&
                   data.utmZone > 0 && data.utmZone <= 60 &&
                   data.horizontalAccuracy > 0 && data.verticalAccuracy > 0;
        }

        /// <summary>
        /// Checks if the current data meets high-accuracy thresholds.
        /// </summary>
        private bool IsHighAccuracy(LiveCoordinateData data)
        {
            return data.horizontalAccuracy <= minHorizontalAccuracy &&
                   data.verticalAccuracy <= minVerticalAccuracy;
        }

        // Note: UI display methods removed as requested - UI handled by GeospatialUIManager

        /// <summary>
        /// Updates the status text.
        /// </summary>
        private void UpdateStatus(string message)
        {
            Debug.Log($"[LiveDataStreamer] {message}");
        }

        /// <summary>
        /// Gets the last valid coordinate data.
        /// </summary>
        public List<LiveCoordinateData> GetLastValidData()
        {
            return _lastValidData;
        }
        
        /// <summary>
        /// Checks if high accuracy mode is currently active.
        /// </summary>
        public bool IsHighAccuracyActive()
        {
            return _isHighAccuracy;
        }

        /// <summary>
        /// Gets the time since last valid update.
        /// </summary>
        public float GetTimeSinceLastUpdate()
        {
            return Time.time - _lastUpdateTime;
        }
    }
}
