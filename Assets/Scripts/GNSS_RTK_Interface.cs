#nullable enable

using UnityEngine;
using System;
using System.Globalization;
using System.Collections.Concurrent;
using System.Threading;


/// <summary>
/// Custom attribute to make a field read-only in the Unity Inspector.
/// Requires a corresponding PropertyDrawer to function visually.
/// </summary>
public class ReadOnlyAttribute : PropertyAttribute { }

/// <summary>
/// Represents a high-accuracy pose from an external GNSS/RTK receiver.
/// </summary>
public struct HighAccuracyPose
{
    public double Latitude;  // In Decimal Degrees
    public double Longitude; // In Decimal Degrees
    public double Altitude;  // In Meters (WGS84)
    public int FixQuality;   // 4 = RTK Fixed, 5 = RTK Float
    public int SatelliteCount;
    public float HorizontalAccuracy; // In meters for GPS, or HDOP for RTK
}

/// <summary>
/// Indicates the source of the GNSS data.
/// </summary>
public enum DataSource
{
    None,
    InternalGPS,
    RTK,
    Simulation
}

/// <summary>
/// The type of NMEA sentence that provided the last valid coordinates.
/// </summary>
public enum NmeaSentenceType { None, GGA, PGRTM }




/// <summary>
/// --- HYPOTHETICAL BLUETOOTH PLUGIN ---
/// This is a placeholder representing the class you would get from a Bluetooth asset.
/// The actual class and method names will be different depending on the plugin you choose.
/// </summary>
public class BluetoothDevice
{
    public event Action<string>? OnDataReceived;
    public void Connect(string deviceName) { /* Plugin-specific connection logic */ }
    public void Disconnect() { /* Plugin-specific disconnection logic */ }
    public bool IsConnected { get; private set; }
    // This is a simulation helper for the example. The real plugin would handle this.
    public void SimulateReceive(string data) => OnDataReceived?.Invoke(data);
}

/// <summary>
/// Manages the connection to and data parsing from an external GNSS/RTK receiver.
/// This script provides the LOGIC for parsing NMEA data. The actual hardware
/// connection (Bluetooth/USB) requires a third-party plugin from the Unity Asset Store.
/// </summary>
public class GNSS_RTK_Interface : MonoBehaviour
{
    public static GNSS_RTK_Interface? Instance { get; private set; }

    [Header("Device Settings")]
    [Tooltip("Enable to use simulated NMEA data instead of a real Bluetooth device. Useful for testing in the Editor.")]
    public bool useSimulation = false;
    [Tooltip("The Bluetooth name of your GNSS device (e.g., 'FLX100').")]
    public string deviceNameToConnect = "FLX100";

    [Header("Live Status")]
    [Tooltip("Provides real-time status of the Bluetooth connection.")]
    public string CurrentStatus { get; private set; } = "Initializing...";
    [Tooltip("The current source of location data.")]
    [ReadOnly] public DataSource CurrentDataSource = DataSource.None;

    public NmeaSentenceType LastSentenceType { get; private set; } = NmeaSentenceType.None;
    public HighAccuracyPose CurrentPose { get; private set; }
    public bool HasRTKFix { get; private set; }

    private bool _isConnecting = false;

    // --- NEW: Thread-safe queues and worker thread for background parsing ---
    private ConcurrentQueue<string> _nmeaQueue = new ConcurrentQueue<string>();
    private ConcurrentQueue<HighAccuracyPose> _poseQueue = new ConcurrentQueue<HighAccuracyPose>();
    private Thread? _parsingThread;
    private bool _stopParsingThread = false;

    /// <summary>
    /// Event fired when the RTK fix status changes (e.g., from no fix to fixed).
    /// The boolean parameter is true if there is an RTK fix, false otherwise.
    /// </summary>
    public event Action<bool>? OnRTKFixStatusChanged;

    /// <summary>
    /// Event fired whenever a new high-accuracy pose is successfully parsed.
    /// </summary>
    public event Action<HighAccuracyPose>? OnPositionUpdate;

    // Member for the Bluetooth device instance
    private BluetoothDevice? _rtkDevice;

    [Header("RTK Connection Monitoring")]
    [SerializeField] private int _connectionRetryAttempts = 5;
    [SerializeField] private float _retryDelaySeconds = 2.0f;
    [SerializeField] private float _connectionTimeoutSeconds = 10.0f;
    [SerializeField] private int _fixQualityThreshold = 4; // 4=RTK Fixed, 5=RTK Float
    
    [Header("RTK Data Quality")]
    [Tooltip("Maximum acceptable Horizontal Dilution of Precision (HDOP). A lower value is better. <2 is ideal.")]
    [SerializeField] private float _maxDilutionOfPrecision = 2.0f;
    [Tooltip("Minimum number of satellites required for a valid fix.")]
    [SerializeField] private int _minSatellitesForFix = 8;
    
    private int _consecutiveFailedReads = 0;
    private float _lastSuccessfulReadTime = 0.0f;
    private int _currentRetryCount = 0;

    private struct NmeaValidationResult
    {
        public bool IsValid;
        public string ErrorMessage;
        public int SatelliteCount;
        public float DOP;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // --- NEW: Start the background parsing thread ---
        _parsingThread = new Thread(ParseNmeaQueue);
        _parsingThread.Start();
    }

    private void Start()
    {
        if (useSimulation)
        {
            CurrentStatus = "Simulation Mode";
            CurrentDataSource = DataSource.Simulation;
            Debug.Log("GNSS Interface is in Simulation Mode.");
            InvokeRepeating(nameof(SimulateNmeaData), 1.0f, 1.0f);
            return;
        }

        // --- HARDWARE INITIALIZATION ---
        // 1. Initialize Internal GPS as a fallback.
        if (!Input.location.isEnabledByUser)
        {
            Debug.LogWarning("GNSS Interface: Location services are not enabled by the user.");
            CurrentStatus = "Location Disabled";
            CurrentDataSource = DataSource.None;
        }
        else
        {
            Input.location.Start();
            Debug.Log("GNSS Interface: Internal location service started.");
            CurrentDataSource = DataSource.InternalGPS;
            CurrentStatus = "Using Internal GPS";
        }

        // Always attempt RTK connection in background, regardless of initial status
        StartCoroutine(AttemptRTKConnectionWithRetries());
    }

    private void Update()
    {
#if !UNITY_EDITOR
        // --- NEW: Process poses parsed by the background thread ---
        ProcessPoseQueue();

        if (useSimulation)
        {
            return;
        }

        if (_isConnecting)
        {
            // Keep the "RTK: (waiting...)" status during connection attempt
            return;
        }

        // Priority 1: Use RTK if it has a high-accuracy fix.
        if (_rtkDevice != null && _rtkDevice.IsConnected && HasRTKFix)
        {
            CurrentDataSource = DataSource.RTK;
            // CurrentPose is already being updated by OnNmeaDataReceived.
            return;
        }

        // Priority 2: Fallback to Internal GPS if available.
        if (Input.location.status == LocationServiceStatus.Running)
        {
            CurrentDataSource = DataSource.InternalGPS;
            LocationInfo locationData = Input.location.lastData;

            var newPose = new HighAccuracyPose
            {
                Latitude = locationData.latitude,
                Longitude = locationData.longitude,
                Altitude = locationData.altitude,
                FixQuality = 1, // Standard GPS fix
                HorizontalAccuracy = locationData.horizontalAccuracy
            };
            CurrentPose = newPose;
            CurrentStatus = $"Internal GPS: {locationData.horizontalAccuracy:F1}m accuracy";
        }
        else
        {
            // No valid data source.
            CurrentDataSource = DataSource.None;
            CurrentStatus = $"Internal GPS Status: {Input.location.status}";
        }
#endif
    }

    /// <summary>
    /// Public method to initiate the connection. Can be called from a UI button.
    /// </summary>
    public void Connect()
    {
        if (useSimulation || _rtkDevice == null || _rtkDevice.IsConnected || _isConnecting)
        {
            return;
        }

        if (string.IsNullOrEmpty(deviceNameToConnect))
        {
            Debug.LogError("Device Name to Connect is not set in GNSS_RTK_Interface.");
            CurrentStatus = "Error: No device name";
            return;
        }

        _isConnecting = true;
        Debug.Log($"Attempting to connect to '{deviceNameToConnect}'...");
        CurrentStatus = $"Connecting to RTK: {deviceNameToConnect}...";
        
        StartCoroutine(AttemptRTKConnectionWithRetries());
    }

    private void OnDestroy()
    {
        // Ensure we disconnect cleanly when the app closes or this object is destroyed.
        if (_rtkDevice != null)
        {
            _rtkDevice.Disconnect();
        }

        // --- NEW: Stop the background thread ---
        _stopParsingThread = true;
        _parsingThread?.Join(); // Wait for the thread to finish
    }
    
    /// <summary>
    /// Enhanced connection with retry logic and timeout detection.
    /// </summary>
    private System.Collections.IEnumerator AttemptRTKConnectionWithRetries()
    {
        _currentRetryCount = 0;
        
        while (_currentRetryCount < _connectionRetryAttempts)
        {
            _rtkDevice = new BluetoothDevice();
            _rtkDevice.OnDataReceived += OnNmeaDataReceived;
            
            CurrentStatus = $"RTK: Connecting (Attempt {_currentRetryCount + 1}/{_connectionRetryAttempts})...";
            _rtkDevice.Connect(deviceNameToConnect);
            
            float connectionTimeout = Time.time + _connectionTimeoutSeconds;
            while (Time.time < connectionTimeout && !_rtkDevice.IsConnected)
            {
                yield return new WaitForSeconds(0.5f);
            }
            
            if (_rtkDevice.IsConnected)
            {
                CurrentStatus = "RTK: Connected";
                CurrentDataSource = DataSource.RTK;
                _lastSuccessfulReadTime = Time.time;
                _isConnecting = false;
                yield break;
            }
            
            _currentRetryCount++;
            CurrentStatus = $"RTK: Connection failed. Retrying in {_retryDelaySeconds}s...";
            yield return new WaitForSeconds(_retryDelaySeconds);
        }
        
        CurrentStatus = "RTK: Failed all attempts. Using Internal GPS";
        CurrentDataSource = DataSource.InternalGPS;
        _isConnecting = false;
    }

    /// <summary>
    /// Monitor connection health and detect disconnections.
    /// </summary>
    private void MonitorConnectionHealth()
    {
        if (_rtkDevice == null || !_rtkDevice.IsConnected)
            return;
        
        float timeSinceLastRead = Time.time - _lastSuccessfulReadTime;
        
        if (timeSinceLastRead > _connectionTimeoutSeconds)
        {
            _consecutiveFailedReads++;
            if (_consecutiveFailedReads > 3)
            {
                Debug.LogWarning("GNSS Interface: Connection timeout detected. Attempting reconnection...");
                CurrentStatus = "RTK: Reconnecting...";
                _rtkDevice.Disconnect();
                StartCoroutine(AttemptRTKConnectionWithRetries());
            }
        }
        else
        {
            _consecutiveFailedReads = 0;
        }
    }

    /// <summary>
    /// Simulates receiving NMEA data for testing purposes in the Unity Editor.
    /// </summary>
    private void SimulateNmeaData()
    {
        string simulatedGga = "$GPGGA,123519.00,4807.038,N,01131.000,E,4,08,0.9,545.4,M,46.9,M,,*47";
        OnNmeaDataReceived(simulatedGga);
    }

    /// <summary>
    /// This method would be called by the Bluetooth/Serial plugin when new data arrives.
    /// </summary>
    /// <param name="data">A string containing one or more NMEA sentences.</param>
    public void OnNmeaDataReceived(string data)
    {
        // --- NEW: Instead of parsing here, just add data to the queue for the background thread. ---
        if (!string.IsNullOrEmpty(data))
        {
            _nmeaQueue.Enqueue(data);
        }
    }

    /// <summary>
    /// This method runs on a background thread, continuously processing the NMEA queue.
    /// </summary>
    private void ParseNmeaQueue()
    {
        while (!_stopParsingThread)
        {
            if (_nmeaQueue.TryDequeue(out string data))
            {
                ParseNmeaChunk(data);
            }
            else
            {
                // Sleep briefly when the queue is empty to avoid busy-waiting
                Thread.Sleep(10);
            }
        }
    }

    /// <summary>
    /// The actual parsing logic, now called from the background thread.
    /// </summary>
    private void ParseNmeaChunk(string data)
    {
        // NMEA data can contain multiple sentences in one chunk.
        string[] lines = data.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        foreach (string line in lines)
        {
            // Check for GGA sentence for Lat/Lon
            if (line.Length > 6 && line.StartsWith("$") && line.Substring(3, 3).Equals("GGA", StringComparison.Ordinal))
            {
                ParseGgaSentence_Enhanced(line);
            }
            else if (line.Length > 6 && line.StartsWith("$") && line.Substring(1, 5).Equals("PGRTM", StringComparison.Ordinal))
            {
                ParseUtmSentence(line);
            }
        }
    }

    /// <summary>
    /// Enhanced GGA parsing with validation and DOP checking.
    /// </summary>
    private void ParseGgaSentence_Enhanced(string ggaSentence)
    {
        string[] parts = ggaSentence.Split(',');
        const int minParts = 14;
        
        if (parts.Length < minParts)
        {
            Debug.LogWarning($"GNSS: Invalid NMEA sentence (too few parts): {ggaSentence}");
            return;
        }

        try
        {
            int fixQuality = int.Parse(parts[6]);
            int satCount = int.Parse(parts[7]);
            float hdop = float.Parse(parts[8], CultureInfo.InvariantCulture);
            
            // Validate data quality
            // --- NEW: Add validation for coordinate range ---
            if (!IsValidCoordinate(parts[2], parts[4]))
            {
                Debug.LogWarning($"GNSS: Invalid coordinates received: Lat '{parts[2]}', Lon '{parts[4]}'");
                return;
            }

            var validation = ValidateGpsData(fixQuality, satCount, hdop);
            if (!validation.IsValid)
            {
                Debug.LogWarning($"GNSS: {validation.ErrorMessage}");
                return;
            }

            bool newRtkFixStatus = (fixQuality >= _fixQualityThreshold);
            if (newRtkFixStatus != HasRTKFix)
            {
                CurrentStatus = newRtkFixStatus 
                    ? $"RTK Fix Acquired ({satCount} satellites, HDOP: {hdop:F2})" 
                    : "RTK Fix Lost";
                HasRTKFix = newRtkFixStatus;
                OnRTKFixStatusChanged?.Invoke(HasRTKFix);
            }

            if (fixQuality > 0)
            {
                HighAccuracyPose newPose = new HighAccuracyPose();
                newPose.FixQuality = fixQuality;
                newPose.Latitude = ConvertNmeaToDecimalDegrees(parts[2].AsSpan(), parts[3].AsSpan());
                newPose.Longitude = ConvertNmeaToDecimalDegrees(parts[4].AsSpan(), parts[5].AsSpan());
                
                newPose.SatelliteCount = satCount;
                newPose.HorizontalAccuracy = hdop;
                if (!double.TryParse(parts[9], NumberStyles.Float, CultureInfo.InvariantCulture, out newPose.Altitude))
                    newPose.Altitude = 0;

                LastSentenceType = NmeaSentenceType.GGA;
                _poseQueue.Enqueue(newPose); // Enqueue the result for the main thread

                Debug.Log($"RTK Update: Lat={CurrentPose.Latitude:F8}, Lon={CurrentPose.Longitude:F8}, " +
                         $"Alt={CurrentPose.Altitude:F2}m, Sats={satCount}, HDOP={hdop:F2}, Fix={fixQuality}");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error parsing NMEA sentence: {ex.Message}");
        }
    }

    /// <summary>
    /// Parses a hypothetical $PGRTM sentence containing UTM coordinates.
    /// Format: $PGRTM,Easting,Northing,Height,FixQuality,SatCount,HDOP*CS
    /// Example: $PGRTM,689462.72,1195481.03,117.04,4,12,0.8*CS
    /// </summary>
    private void ParseUtmSentence(string utmSentence)
    {
        string[] parts = utmSentence.Split(',');
        const int minParts = 7;

        if (parts.Length < minParts)
        {
            Debug.LogWarning($"GNSS: Invalid UTM sentence (too few parts): {utmSentence}");
            return;
        }

        try
        {
            HighAccuracyPose newPose = new HighAccuracyPose();

            if (!double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out newPose.Longitude)) return; // Using Longitude to store Easting
            if (!double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out newPose.Latitude)) return;  // Using Latitude to store Northing
            if (!double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out newPose.Altitude)) return;
            if (!int.TryParse(parts[4], out newPose.FixQuality)) return;
            if (!int.TryParse(parts[5], out newPose.SatelliteCount)) return;
            if (!float.TryParse(parts[6].Split('*')[0], NumberStyles.Float, CultureInfo.InvariantCulture, out newPose.HorizontalAccuracy)) return;

            // We will use the Longitude and Latitude fields of HighAccuracyPose to store Easting and Northing.
            // This avoids changing the struct and allows the rest of the system to handle it,
            // as long as we are consistent.
            LastSentenceType = NmeaSentenceType.PGRTM;
            _poseQueue.Enqueue(newPose); // Enqueue the result for the main thread
            
            Debug.Log($"UTM Update: E={CurrentPose.Longitude:F4}, N={CurrentPose.Latitude:F4}, " +
                      $"Alt={CurrentPose.Altitude:F2}m, Sats={newPose.SatelliteCount}, HDOP={newPose.HorizontalAccuracy:F2}, Fix={newPose.FixQuality}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error parsing UTM sentence: {ex.Message}");
        }
    }

    /// <summary>
    /// This method runs on the main thread (via Update) to process parsed poses.
    /// </summary>
    private void ProcessPoseQueue()
    {
        while (_poseQueue.TryDequeue(out HighAccuracyPose newPose))
        {
            CurrentPose = newPose;
            _lastSuccessfulReadTime = Time.time;
            OnPositionUpdate?.Invoke(newPose);
        }
    }

    private bool IsValidCoordinate(string lat, string lon)
    {
        // A simple check to filter out empty or obviously invalid "0" coordinates.
        return !string.IsNullOrEmpty(lat) && !string.IsNullOrEmpty(lon) && lat[0] != '0' && lon[0] != '0';
    }

    private NmeaValidationResult ValidateGpsData(int fixQuality, int satCount, float hdop)
    {
        if (fixQuality < 1)
            return new NmeaValidationResult { IsValid = false, ErrorMessage = "No GPS fix available" };
        
        if (satCount < _minSatellitesForFix)
            return new NmeaValidationResult 
            { 
                IsValid = false, 
                ErrorMessage = $"Insufficient satellites ({satCount} < {_minSatellitesForFix})" 
            };
        
        if (hdop > _maxDilutionOfPrecision)
            return new NmeaValidationResult 
            { 
                IsValid = false, 
                ErrorMessage = $"Poor geometry (HDOP {hdop:F2} > {_maxDilutionOfPrecision})" 
            };
        
        return new NmeaValidationResult { IsValid = true, ErrorMessage = "", SatelliteCount = satCount, DOP = hdop };
    }
    
    /// <summary>
    /// Converts NMEA coordinate format (DDMM.MMMM or DDDMM.MMMM) to Decimal Degrees.
    /// </summary>
    private double ConvertNmeaToDecimalDegrees(ReadOnlySpan<char> nmeaCoord, ReadOnlySpan<char> direction)
    {
        if (nmeaCoord.IsEmpty || direction.IsEmpty)
        {
            return 0.0;
        }

        if (!double.TryParse(nmeaCoord, NumberStyles.Float, CultureInfo.InvariantCulture, out double rawCoord))
        {
            return 0.0;
        }

        int degrees = (int)(rawCoord / 100);
        double minutes = rawCoord - (degrees * 100);
        double decimalDegrees = degrees + (minutes / 60.0);

        // Southern and Western coordinates are negative
        char hemisphere = direction[0];
        if (hemisphere == 'S' || hemisphere == 'W')
        {
            decimalDegrees *= -1;
        }

        return decimalDegrees;
    }

    /// <summary>
    /// Upgrades the AppManager to handle UTM data capture.
    /// This method is now responsible for deciding what data to pass to the ControlPoint.
    /// </summary>
    public void CaptureCurrentPoseToControlPoint(ControlPoint controlPoint)
    {
        if (!HasRTKFix) return;

        // Use the last received sentence type to determine how to save the data.
        if (LastSentenceType == NmeaSentenceType.PGRTM)
        {
            controlPoint.inputSystem = ControlPoint.CoordinateSystem.UTM;
            // We use Longitude to store Easting and Latitude to store Northing.
            controlPoint.SurveyPose = new ControlPoint.UtmPose { Easting = CurrentPose.Longitude, Northing = CurrentPose.Latitude, Height = CurrentPose.Altitude };
        }
        else if (LastSentenceType == NmeaSentenceType.GGA)
        {
            controlPoint.inputSystem = ControlPoint.CoordinateSystem.LatitudeLongitude;
            controlPoint.RealWorldPose = new ControlPoint.ManualPose { Latitude = CurrentPose.Latitude, Longitude = CurrentPose.Longitude, Altitude = CurrentPose.Altitude };
        }
        else
        {
            Debug.LogWarning("GNSS: No valid sentence type received yet. Cannot capture point.");
        }
    }

    // Add to your existing class
    public void AttemptRTKConnection()
    {
        if (_rtkDevice != null && _rtkDevice.IsConnected)
            _rtkDevice.Disconnect();

        StartCoroutine(AttemptRTKConnectionWithRetries());
    }

    public void DisconnectFromDevice()
    {
        if (_rtkDevice != null && _rtkDevice.IsConnected)
        {
            _rtkDevice.Disconnect();
            Debug.Log("[GNSS] Disconnected from RTK device");
        }
    }
}