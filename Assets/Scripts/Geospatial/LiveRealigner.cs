using UnityEngine;
using Google.XR.ARCoreExtensions;
using Unity.XR.CoreUtils; // Use CoreUtils for XROrigin
using System;
using GeospatialTesting.Core.Interfaces;

namespace GeospatialTesting
{
    public class LiveRealigner : MonoBehaviour
    {
        [Tooltip("Reference to the AlignController in the scene.")]
        public AlignController alignController;

        [Tooltip("The GameObject whose transform will be continuously adjusted (e.g., your modelRoot).")]
        public Transform modelToRealign;

        [Tooltip("The XROrigin in the scene.")]
        public XROrigin xrOrigin;

        public IGeospatialManager GeospatialManager { get; set; }

        [Tooltip("The minimum distance (in meters) the device must move before triggering a re-alignment.")]
        public float positionThreshold = 0.1f; // 10 cm
        [Tooltip("The minimum angular change (in degrees) in device heading before triggering a re-alignment.")]
        public float headingThreshold = 1.0f; // 1 degree

        private GeoPose _initialDeviceGeoPose;
        private Quaternion _initialDeviceHeading; // Store initial device heading for rotation
        private Vector3 _initialModelPosition;
        private Quaternion _initialModelRotation;
        private bool _isTracking = false;

        private GeoPose _lastProcessedDeviceGeoPose;
        private Quaternion _lastProcessedDeviceHeading;


        private void Start()
        {
            if (alignController == null)
            {
                Debug.LogError("LiveRealigner: AlignController reference is not set.");
                enabled = false;
                return;
            }

            if (modelToRealign == null)
            {
                Debug.LogError("LiveRealigner: Model To Realign reference is not set.");
                enabled = false;
                return;
            }

            if (xrOrigin == null)
            {
                Debug.LogError("LiveRealigner: XROrigin reference is not set.");
                enabled = false;
                return;
            }

            if (GeospatialManager == null)
            {
                Debug.LogError("LiveRealigner: GeospatialManager reference is not set.");
                enabled = false;
                return;
            }

            // Start location service for continuous updates
            // You might want to delay this until AR tracking is stable or alignment is done.
            Input.location.Start(0.1f, 0.1f); // Update every 10cm or 0.1s
        }

        public void StartLiveTracking()
        {
            if (Input.location.status != LocationServiceStatus.Running)
            {
                Debug.LogError("LiveRealigner: Location service is not running. Cannot start live tracking.");
                return;
            }
            if (alignController.InitialDeviceGeoPose.latitude == 0 && alignController.InitialDeviceGeoPose.longitude == 0)
            {
                Debug.LogWarning("LiveRealigner: Initial device geo-pose not set by AlignController. Cannot start live tracking.");
                return;
            }

            _initialDeviceGeoPose = alignController.InitialDeviceGeoPose;
            _initialModelPosition = modelToRealign.position;
            _initialModelRotation = modelToRealign.rotation;

            // Capture initial device heading (assuming North is forward for simplicity, or use compass if available)
            // A more robust solution would integrate with ARCore's actual device orientation.
            // For now, let's use the camera's Y-axis rotation (heading).
            _initialDeviceHeading = xrOrigin.Camera.transform.rotation; 

            _lastProcessedDeviceHeading = _initialDeviceHeading;

            _isTracking = true;
            Debug.Log("LiveRealigner: Live tracking started.");
        }

        public void StopLiveTracking()
        {
            _isTracking = false;
            // Input.location.Stop(); // Don't stop here if other parts of the app need it
            Debug.Log("LiveRealigner: Live tracking stopped.");
        }

        private void Update()
        {
            if (!_isTracking || Input.location.status != LocationServiceStatus.Running)
            {
                return;
            }

            LocationInfo currentDeviceLocation = Input.location.lastData;

            GeoPose currentDeviceGeoPose = new GeoPose
            {
                latitude = currentDeviceLocation.latitude,
                longitude = currentDeviceLocation.longitude,
                altitude = currentDeviceLocation.altitude
            };

            // Get the current camera's rotation (device heading)
            Quaternion currentDeviceHeading = xrOrigin.Camera.transform.rotation;

            // Calculate translational delta using GeospatialTestManager helper
            // This is the Unity world space offset from the initial device geo-pose to the current device geo-pose.
            Vector3 positionDelta = GeospatialManager.CalculateUnityOffsetFromGeoPoseDelta(_initialDeviceGeoPose, currentDeviceGeoPose);

            // Calculate rotational delta
            Quaternion rotationDelta = currentDeviceHeading * Quaternion.Inverse(_initialDeviceHeading);


            // Check if movement is significant enough to warrant an update
            // We use the magnitude of the positionDelta and the angle of the rotationDelta
            if (positionDelta.magnitude > positionThreshold ||
                Quaternion.Angle(Quaternion.identity, rotationDelta) > headingThreshold)
            {
                // Apply the inverse of the device's movement to the model to keep it fixed in real-world space.
                // The model was initially aligned based on the initial device pose.
                // If the device moves by `positionDelta`, the model should be moved by `-positionDelta`
                // relative to its initial aligned position.
                modelToRealign.position = _initialModelPosition - positionDelta;
                
                // If the device rotates by `rotationDelta`, the model should be rotated by `Inverse(rotationDelta)`
                // relative to its initial aligned rotation.
                modelToRealign.rotation = Quaternion.Inverse(rotationDelta) * _initialModelRotation;

                _lastProcessedDeviceGeoPose = currentDeviceGeoPose; // Store for next comparison if needed
                _lastProcessedDeviceHeading = currentDeviceHeading; // Store for next comparison if needed

                Debug.Log($"LiveRealigner: Re-aligned model. Position Delta: {positionDelta}, Rotation Delta (angle): {Quaternion.Angle(Quaternion.identity, rotationDelta)} degrees.");
            }
        }
    }
}
