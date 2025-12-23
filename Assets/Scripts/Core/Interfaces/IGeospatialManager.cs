using UnityEngine;
using GeospatialTesting.Core;

namespace GeospatialTesting.Core.Interfaces
{
    public interface IGeospatialManager
    {
        Transform ActiveModel { get; }
        void OnAlignButtonPressed();
        void OnGoBackButtonPressed();
        void OnResetButtonPressed();
        void OnDropButtonPressed();
        Vector3 CalculateUnityOffsetFromGeoPoseDelta(GeoPose fromGeoPose, GeoPose toGeoPose);
    }
}