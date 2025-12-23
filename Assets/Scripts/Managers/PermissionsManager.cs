// Assets/Scripts/Managers/PermissionsManager.cs
using UnityEngine;
using UnityEngine.Android;

namespace BTP.Managers
{
    public class PermissionsManager : MonoBehaviour
    {
        void Start()
        {
            RequestCameraPermission();
            RequestLocationPermission();
        }

        public void RequestCameraPermission()
        {
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                Permission.RequestUserPermission(Permission.Camera);
            }
        }

        public void RequestLocationPermission()
        {
            if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
            {
                Permission.RequestUserPermission(Permission.FineLocation);
            }
        }

        public void OpenAppSettings()
        {
#if UNITY_ANDROID
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    using (var currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                    {
                        using (var intent = new AndroidJavaObject("android.content.Intent"))
                        {
                            intent.Call<AndroidJavaObject>("setAction", "android.settings.APPLICATION_DETAILS_SETTINGS");
                            using (var uri = AndroidJavaObject.CallStatic<AndroidJavaObject>("parse", "package:" + Application.identifier))
                            {
                                intent.Call<AndroidJavaObject>("setData", uri);
                                currentActivity.Call("startActivity", intent);
                            }
                        }
                    }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
            }
#endif
        }
    }
}
