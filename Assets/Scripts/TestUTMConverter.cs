using UnityEngine;
using CoordinateConversion;

public class TestUTMConverter : MonoBehaviour
{
    void Start()
    {
        // Test northern hemisphere
        var (latN, lonN) = UTMConverter.ToLatLon(500000, 4649776, 33, true);
        Debug.Log($"Northern Hemisphere: Lat={latN:F6}, Lon={lonN:F6}");

        // Test southern hemisphere
        var (latS, lonS) = UTMConverter.ToLatLon(500000, 4649776, 33, false);
        Debug.Log($"Southern Hemisphere: Lat={latS:F6}, Lon={lonS:F6}");

        // Expected: Southern should have negative latitude
        if (latS < 0)
        {
            Debug.Log("Southern hemisphere test PASSED: Latitude is negative");
        }
        else
        {
            Debug.LogError("Southern hemisphere test FAILED: Latitude is not negative");
        }
    }
}
