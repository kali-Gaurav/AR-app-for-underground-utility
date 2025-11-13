using UnityEngine;

/// <summary>
/// Represents a single control point in the scene. This object is a physical
/// marker that the user aligns with a known real-world coordinate. It also
/// visually changes state when its real-world pose has been captured.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class ControlPoint : MonoBehaviour
{
    public enum CoordinateSystem
    {
        LatitudeLongitude,
        UTM
    }

    /// <summary>
    /// A simple struct to hold GPS coordinates.
    /// </summary>
    [System.Serializable]
    public struct ManualPose
    {
        [Tooltip("Latitude in decimal degrees.")]
        public double Latitude;
        [Tooltip("Longitude in decimal degrees.")]
        public double Longitude;
        [Tooltip("Altitude in meters (WGS84).")]
        public double Altitude;
    }

    [System.Serializable]
    public struct UtmPose
    {
        [Tooltip("Easting value in meters.")]
        public double Easting;
        [Tooltip("Northing value in meters.")]
        public double Northing;
        [Tooltip("Height/Elevation in meters.")]
        public double Height;
    }


    [Header("Visuals")]
    [SerializeField]
    [Tooltip("The color of the control point before its real-world position has been captured.")]
    private Color _defaultColor = Color.yellow;

    [SerializeField]
    [Tooltip("The color of the control point after its real-world position has been captured.")]
    private Color _capturedColor = Color.green;

    [Header("Coordinate Data")]
    [Tooltip("Choose the coordinate system for manual input.")]
    public CoordinateSystem inputSystem = CoordinateSystem.LatitudeLongitude;

    [Tooltip("The pre-surveyed UTM coordinates for this point. This is used if Input System is set to UTM.")]
    [SerializeField]
    private UtmPose _utmPose;
    public UtmPose SurveyPose { get => _utmPose; set => _utmPose = value; }


    [SerializeField]
    [Tooltip("The real-world WGS84 coordinates for this control point. Can be pre-filled or set at runtime.")]
    private ManualPose _realWorldPose;

    private Material _materialInstance;

    /// <summary>
    /// The real-world WGS84 coordinates associated with this control point.
    /// Setting this property automatically updates the object's visual color.
    /// </summary>
    public ManualPose RealWorldPose
    {
        get => _realWorldPose;
        set
        {
            _realWorldPose = value;
            UpdateVisualState();
        }
    }

    private void Awake()
    {
        // Create a unique material instance to avoid modifying the shared asset.
        _materialInstance = GetComponent<Renderer>().material;
        UpdateVisualState();
    }

    private void UpdateVisualState()
    {
        if (_materialInstance == null) return;

        bool isCaptured = _realWorldPose.Latitude != 0 || _realWorldPose.Longitude != 0;
        _materialInstance.color = isCaptured ? _capturedColor : _defaultColor;
    }
}