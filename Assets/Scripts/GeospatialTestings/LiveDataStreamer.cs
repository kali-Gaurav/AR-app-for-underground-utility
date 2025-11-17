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

        public double Latitude => CoordinateConverter.ConvertUtmToWgs84(easting, northing, utmZone, isNorthernHemisphere).Latitude;
        public double Longitude => CoordinateConverter.ConvertUtmToWgs84(easting, northing, utmZone, isNorthernHemisphere).Longitude;
    }

    /// <summary>
    /// Manages real-time data streaming from Trimble FLX100 GNSS receiver.
    /// Handles coordinate updates, accuracy monitoring, and data validation.
    /// </summary>
    public class LiveDataStreamer : MonoBehaviour
    {
        [Header("FLX100 Connection Settings")]
        [Tooltip("IP address of the FLX100 receiver")]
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

        [Header("UI Feedback")]
        [SerializeField] private TextMeshProUGUI accuracyText;
        [SerializeField] private TextMeshProUGUI coordinateText;

        public event Action<LiveCoordinateData> OnCoordinateUpdate;
        public event Action<bool> OnAccuracyThresholdChanged;

        private Coroutine _streamingCoroutine;
        private LiveCoordinateData _lastValidData;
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
                            LiveCoordinateData data = JsonUtility.FromJson<LiveCoordinateData>(request.downloadHandler.text);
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
        private void ProcessCoordinateData(LiveCoordinateData data)
        {
            // Validate data integrity
            if (!IsValidCoordinateData(data))
            {
                UpdateStatus("Invalid coordinate data received from FLX100.");
                return;
            }

            // Check accuracy thresholds
            bool currentHighAccuracy = IsHighAccuracy(data);

            if (currentHighAccuracy != _isHighAccuracy)
            {
                _isHighAccuracy = currentHighAccuracy;
                OnAccuracyThresholdChanged?.Invoke(_isHighAccuracy);
            }

            // Store valid data
            _lastValidData = data;
            _lastUpdateTime = Time.time;

            // Update UI
            UpdateAccuracyDisplay(data);
            UpdateCoordinateDisplay(data);

            // Notify listeners
            OnCoordinateUpdate?.Invoke(data);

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

        /// <summary>
        /// Updates the accuracy display in the UI.
        /// </summary>
        private void UpdateAccuracyDisplay(LiveCoordinateData data)
        {
            if (accuracyText != null)
            {
                string accuracyInfo = $"H: {data.horizontalAccuracy:F3}m | V: {data.verticalAccuracy:F3}m\n" +
                                    $"Status: {(_isHighAccuracy ? "HIGH" : "STANDARD")}";
                accuracyText.text = accuracyInfo;
                accuracyText.color = _isHighAccuracy ? Color.green : Color.yellow;
            }
        }

        /// <summary>
        /// Updates the coordinate display in the UI.
        /// </summary>
        private void UpdateCoordinateDisplay(LiveCoordinateData data)
        {
            if (coordinateText != null)
            {
                string coordInfo = $"Lat: {data.Latitude:F8}\n" +
                                 $"Lon: {data.Longitude:F8}\n" +
                                 $"Alt: {data.height:F3}m\n" +
                                 $"UTM: {data.easting:F2}, {data.northing:F2}";
                coordinateText.text = coordInfo;
            }
        }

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
        public LiveCoordinateData GetLastValidData()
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
