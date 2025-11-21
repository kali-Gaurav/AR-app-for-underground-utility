using UnityEngine;
using UnityEngine.XR.ARFoundation;
using Google.XR.ARCoreExtensions;

namespace GeospatialTesting
{
    /// <summary>
    /// An interface to abstract the ARAnchorManager's functionality,
    /// allowing for mock implementations during testing.
    /// </summary>
    public interface IAnchorManager
    {
        ARGeospatialAnchor AddAnchor(double latitude, double longitude, double altitude, Quaternion rotation);
    }
}
