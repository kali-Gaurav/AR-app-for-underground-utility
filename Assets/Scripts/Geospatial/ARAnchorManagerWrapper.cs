using UnityEngine;
using UnityEngine.XR.ARFoundation;
using Google.XR.ARCoreExtensions;

namespace GeospatialTesting
{
    /// <summary>
    /// A wrapper class that implements the IAnchorManager interface and passes
    /// calls through to the real ARAnchorManager. This acts as a bridge to
    /// allow for dependency injection and mocking.
    /// </summary>
    [RequireComponent(typeof(ARAnchorManager))]
    public class ARAnchorManagerWrapper : MonoBehaviour, IAnchorManager
    {
        private ARAnchorManager _arAnchorManager;

        void Awake()
        {
            _arAnchorManager = GetComponent<ARAnchorManager>();
        }

        public ARGeospatialAnchor AddAnchor(double latitude, double longitude, double altitude, Quaternion rotation)
        {
            if (_arAnchorManager == null)
            {
                Debug.LogError("ARAnchorManagerWrapper: ARAnchorManager component not found!");
                return null;
            }

            // Note: ARCore's AddAnchor extension method is on the manager, not a separate class.
            // This call correctly uses the ARCoreExtensions functionality.
            return _arAnchorManager.AddAnchor(latitude, longitude, altitude, rotation);
        }
    }
}
