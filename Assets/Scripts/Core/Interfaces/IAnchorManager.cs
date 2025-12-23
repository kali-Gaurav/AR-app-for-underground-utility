using UnityEngine;
using Google.XR.ARCoreExtensions;

namespace GeospatialTesting.Core.Interfaces
{
    public interface IAnchorManager
    {
        ARGeospatialAnchor AddAnchor(double latitude, double longitude, double altitude, Quaternion rotation);
    }
}