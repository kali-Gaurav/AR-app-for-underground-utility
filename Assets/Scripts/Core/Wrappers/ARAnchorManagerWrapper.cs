using UnityEngine.XR.ARFoundation;
using Google.XR.ARCoreExtensions;
using UnityEngine;
using GeospatialTesting.Core.Interfaces;

namespace GeospatialTesting.Core.Wrappers
{
    public class ARAnchorManagerWrapper : IAnchorManager
    {
        private readonly ARAnchorManager _arAnchorManager;

        public ARAnchorManagerWrapper(ARAnchorManager arAnchorManager)
        {
            _arAnchorManager = arAnchorManager;
        }

        public ARGeospatialAnchor AddAnchor(double latitude, double longitude, double altitude, Quaternion rotation)
        {
            return _arAnchorManager.AddAnchor(latitude, longitude, altitude, rotation);
        }
    }
}