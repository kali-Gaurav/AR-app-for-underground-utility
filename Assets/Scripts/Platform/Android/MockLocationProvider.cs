using UnityEngine;
using System.Diagnostics; // For Debug.Log
using Debug = UnityEngine.Debug; // Ensure Unity's Debug.Log is used

public class MockLocationProvider : MonoBehaviour
{
#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject _currentActivity;
    private static AndroidJavaClass _mockLocationClass;

    // Use Awake to initialize if this component is added to a GameObject
    void Awake()
    {
        InitializeAndroidJavaObjects();
    }

    private static void InitializeAndroidJavaObjects()
    {
        if (_currentActivity == null)
        {
            AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            _currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
        }
        if (_mockLocationClass == null)
        {
            _mockLocationClass = new AndroidJavaClass("com.example.mocklocation.MockLocationPlugin");
        }
    }

    public static void StartMockLocationService()
    {
        if (!Application.isEditor && Application.platform == RuntimePlatform.Android)
        {
            InitializeAndroidJavaObjects(); // Ensure initialized if Awake hasn't run or called statically
            _currentActivity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                _mockLocationClass.CallStatic("startMockLocation", _currentActivity);
                Debug.Log("MockLocationProvider: Started mock location service.");
            }));
        }
        else
        {
            Debug.Log("MockLocationProvider: Not on Android device or in editor. Mock location service not started.");
        }
    }

    public static void StopMockLocationService()
    {
        if (!Application.isEditor && Application.platform == RuntimePlatform.Android)
        {
            InitializeAndroidJavaObjects(); // Ensure initialized if Awake hasn't run or called statically
            _currentActivity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                _mockLocationClass.CallStatic("stopMockLocation");
                Debug.Log("MockLocationProvider: Stopped mock location service.");
            }));
        }
        else
        {
            Debug.Log("MockLocationProvider: Not on Android device or in editor. Mock location service not stopped.");
        }
    }

    public static void SetMockLocation(double latitude, double longitude, double altitude, float accuracy, float speed, float bearing)
    {
        if (!Application.isEditor && Application.platform == RuntimePlatform.Android)
        {
            InitializeAndroidJavaObjects(); // Ensure initialized if Awake hasn't run or called statically
            _currentActivity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                _mockLocationClass.CallStatic("setMockLocation", (float)latitude, (float)longitude, (float)altitude, accuracy, speed, bearing);
                Debug.Log($"MockLocationProvider: Set mock location to Lat:{latitude}, Lon:{longitude}, Alt:{altitude}, Acc:{accuracy}");
            }));
        }
        else
        {
            Debug.Log($"MockLocationProvider: Not on Android device or in editor. Mock location not set. Lat:{latitude}, Lon:{longitude}");
        }
    }
#else
    // Placeholder for non-Android or editor environments
    public static void StartMockLocationService() { Debug.Log("MockLocationProvider: Editor/Non-Android - StartMockLocationService"); }
    public static void StopMockLocationService() { Debug.Log("MockLocationProvider: Editor/Non-Android - StopMockLocationService"); }
    public static void SetMockLocation(double latitude, double longitude, double altitude, float accuracy, float speed, float bearing) { Debug.Log($"MockLocationProvider: Editor/Non-Android - SetMockLocation: Lat:{latitude}, Lon:{longitude}"); }
#endif
}