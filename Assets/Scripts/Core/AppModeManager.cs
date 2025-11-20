using System;
using UnityEngine;

namespace BTP
{
    public class AppModeManager : MonoBehaviour
    {
        public static AppMode CurrentMode { get; private set; } = AppMode.Align;
        public static event Action<AppMode> OnModeChanged;

        public void SetModeFromInt(int newMode)
        {
            if (Enum.IsDefined(typeof(AppMode), newMode))
            {
                CurrentMode = (AppMode)newMode;
                Debug.Log($"[AppModeManager] Mode changed to: {CurrentMode}");
                OnModeChanged?.Invoke(CurrentMode);
            }
            else
            {
                Debug.LogWarning($"[AppModeManager] Attempted to set an invalid mode: {newMode}");
            }
        }
    }
}