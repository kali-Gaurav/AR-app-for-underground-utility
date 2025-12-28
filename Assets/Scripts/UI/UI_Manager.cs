// In file: Assets/Scripts/UI/UI_Manager.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BTP.Managers;

namespace BTP.UI
{
    public class UI_Manager : MonoBehaviour
    {
        [Header("Scene References")]
        public TextMeshProUGUI statusText;
        public Button capturePointButton;

        [Header("Manager References")]
        public AlignmentManager alignmentManager;
        public FLX100Manager flx100Manager;

        private void Start()
        {
            if (capturePointButton != null)
            {
                capturePointButton.onClick.AddListener(OnCaptureButtonPressed);
            }
            statusText.text = "System Initialized. Waiting for FLX100 connection...";
            
            // Attempt to find managers if not assigned in inspector
            if (alignmentManager == null)
            {
                alignmentManager = FindFirstObjectByType<AlignmentManager>(); // Changed FindObjectOfType
            }
            if (flx100Manager == null)
            {
                flx100Manager = FindFirstObjectByType<FLX100Manager>(); // Changed FindObjectOfType
            }
        }

        private void Update()
        {
            if (alignmentManager == null || flx100Manager == null) 
            {
                statusText.text = "Error: Managers not found!";
                return;
            }

            // Provide continuous feedback on the state.
            if (alignmentManager.CurrentState < AlignmentManager.AlignmentState.Aligned)
            {
                var status = flx100Manager.IsConnected ? "Connected" : "Disconnected";
                statusText.text = $"FLX100: {status}\n{alignmentManager.CurrentState}...\n";
            }
        }

        private void OnCaptureButtonPressed()
        {
            if (alignmentManager != null)
            {
                Debug.LogWarning("UI_Manager: Calling CapturePoint with a placeholder name. Proper survey point selection UI is needed here.");
                string message = alignmentManager.CapturePoint("PlaceholderPoint"); // Pass a placeholder name
                statusText.text = message;
            }
        }
    }
}