// Assets/Scripts/UI/LogUI.cs
using BTP.Data;
using BTP.Managers;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BTP.UI
{
    public class LogUI : MonoBehaviour
    {
        public Text logText;
        public ScrollRect scrollRect;
        public Dropdown logTypeDropdown;

        private void Start()
        {
            if (logText == null || scrollRect == null || logTypeDropdown == null)
            {
                Debug.LogError("LogUI is not set up correctly. Please assign all fields in the Inspector.");
                return;
            }

            logTypeDropdown.onValueChanged.AddListener(OnLogTypeChanged);
            UpdateLog();
        }

        private void OnEnable()
        {
            UpdateLog();
        }

        public void UpdateLog()
        {
            if (LogManager.Instance == null)
            {
                return;
            }

            BTP.Data.LogType? filter = null; // Fully qualified name
            if (logTypeDropdown.value > 0)
            {
                filter = (BTP.Data.LogType)(logTypeDropdown.value - 1); // Fully qualified name
            }

            List<LogMessage> logs = LogManager.Instance.GetLogs(filter);
            logText.text = "";
            foreach (LogMessage log in logs)
            {
                logText.text += $"[{log.timestamp:HH:mm:ss}] [{log.logType}] {log.message}\n";
            }

            // Scroll to the bottom
            scrollRect.normalizedPosition = new Vector2(0, 0);
        }

        public void ExportLogs()
        {
            if (LogManager.Instance != null)
            {
                LogManager.Instance.ExportLogs();
            }
        }

        private void OnLogTypeChanged(int index)
        {
            UpdateLog();
        }
    }
}
