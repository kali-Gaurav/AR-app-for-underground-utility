using UnityEngine;

namespace GeospatialTesting
{
    public static class AndroidMockLocationChecker
    {
        private static AndroidJavaObject _currentActivity;

        /// <summary>
        /// Checks if mock locations are enabled in Android Developer Options.
        /// This method only functions on Android devices. Returns false on other platforms or in Editor.
        /// </summary>
        /// <returns>True if mock locations are enabled, false otherwise.</returns>
        public static bool IsMockLocationEnabled()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (_currentActivity == null)
                {
                    AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    _currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                }

                if (_currentActivity != null)
                {
                    // Assuming the Java plugin is correctly built and placed as:
                    // com.yourcompany.mocklocationchecker.MockLocationChecker
                    AndroidJavaClass mockLocationCheckerClass = new AndroidJavaClass("com.yourcompany.mocklocationchecker.MockLocationChecker");
                    return mockLocationCheckerClass.CallStatic<bool>("isMockLocationEnabled", _currentActivity);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[AndroidMockLocationChecker] Error checking mock location: {e.Message}. Make sure the Android plugin is correctly configured.");
            }
            return false; // Default to false if any error or not on Android
#else
            // In Editor or other platforms, mock locations are not applicable or cannot be checked
            return false;
#endif
        }
    }
}
