using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using GeospatialTesting.Core.DI;
using GeospatialTesting.Core.Interfaces;
using GeospatialTesting.Configuration;
using BTP.Managers;

namespace GeospatialTesting.UI
{
    /// <summary>
    /// Runtime UI panel that displays incoming GNSS status and accuracy, and enables capture when thresholds are met.
    /// Place this on a Canvas and wire `statusText`, `hAccText`, `vAccText`, and `captureButton`.
    /// </summary>
    public class GnssStatusPanel : MonoBehaviour
    {
        public TextMeshProUGUI statusText;
        public TextMeshProUGUI hAccText;
        public TextMeshProUGUI vAccText;
        public Button captureButton;

        // Optional input field to specify which survey point to capture
        public TMP_InputField capturePointInput;

        private ProjectSettings _settings;

        private void Awake()
        {
            var config = ServiceLocator.Resolve<IConfigurationService>();
            _settings = config?.Settings;

            captureButton.onClick.AddListener(OnCaptureClicked);
        }

        private void OnEnable()
        {
            BTP.Managers.FLX100Manager.OnGNSSDataReceived += OnGnssReceived;
            BTP.Managers.FLX100Manager.OnValidGNSSDataReceived += OnValidGnssReceived;
        }

        private void OnDisable()
        {
            BTP.Managers.FLX100Manager.OnGNSSDataReceived -= OnGnssReceived;
            BTP.Managers.FLX100Manager.OnValidGNSSDataReceived -= OnValidGnssReceived;
        }

        private void OnGnssReceived(BTP.Managers.GNSSData d)
        {
            UpdateUi(d, isValid:false);
        }

        private void OnValidGnssReceived(BTP.Managers.GNSSData d)
        {
            UpdateUi(d, isValid:true);
        }

        private void UpdateUi(BTP.Managers.GNSSData d, bool isValid)
        {
            if (statusText != null) statusText.text = $"Status: {d.Status} ({(isValid?"Valid":"Raw")})";
            if (hAccText != null) hAccText.text = $"HAcc: {(d.HorizontalAccuracy>0?d.HorizontalAccuracy.ToString("F3")+" m":"N/A")}";
            if (vAccText != null) vAccText.text = $"VAcc: {(d.VerticalAccuracy>0?d.VerticalAccuracy.ToString("F3")+" m":"N/A")}";

            captureButton.interactable = CanCapture();
        }

        private bool CanCapture()
        {
            if (BTP.Managers.FLX100Manager.Instance == null) return false;
            if (!BTP.Managers.FLX100Manager.Instance.TryGetLastValidFix(out var fix)) return false;
            if (_settings != null)
            {
                if (fix.HorizontalAccuracy > 0 && fix.HorizontalAccuracy > _settings.gnssHorizontalAccuracyThreshold) return false;
                if (fix.VerticalAccuracy > 0 && fix.VerticalAccuracy > _settings.gnssVerticalAccuracyThreshold) return false;
            }
            return true;
        }

        private void OnCaptureClicked()
        {
            string pointName = (capturePointInput != null && !string.IsNullOrWhiteSpace(capturePointInput.text)) ? capturePointInput.text.Trim() : null;
            if (string.IsNullOrEmpty(pointName))
            {
                Debug.LogWarning("GNSS Panel: No capture point name specified.");
                return;
            }

            if (AlignmentManager.Instance == null)
            {
                Debug.LogError("AlignmentManager instance not found.");
                if (statusText != null)
                {
                    statusText.text = "Error: AlignmentManager not available";
                }
                return;
            }

            try
            {
                string result = AlignmentManager.Instance.CapturePoint(pointName);
                Debug.Log($"Capture result for '{pointName}': {result}");
                if (statusText != null) statusText.text = result;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Error capturing point: {e.Message}");
                if (statusText != null)
                {
                    statusText.text = $"Error: {e.Message}";
                }
            }
        }
    }
}
