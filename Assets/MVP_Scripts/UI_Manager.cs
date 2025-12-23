// In file: Assets/MVP_Scripts/UI_Manager.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UI_Manager : MonoBehaviour
{
    [Header("Scene References")]
    public TextMeshProUGUI statusText;
    public Button capturePointButton;

    [Header("Manager References")]
    public Alignment_Manager alignmentManager;
    public FLX100_Manager flx100Manager;

    private void Start()
    {
        if (capturePointButton != null)
        {
            capturePointButton.onClick.AddListener(OnCaptureButtonPressed);
        }
        statusText.text = "System Initialized. Waiting for FLX100 connection...";
    }

    private void Update()
    {
        // Provide continuous feedback on the state.
        if (alignmentManager.CurrentState < Alignment_Manager.AlignmentState.Aligned)
        {
            var status = flx100Manager.IsConnected ? "Connected" : "Disconnected";
            statusText.text = $"FLX100: {status}\n{alignmentManager.CurrentState}...";
        }
    }

    private void OnCaptureButtonPressed()
    {
        if (alignmentManager != null)
        {
            string message = alignmentManager.CapturePoint();
            statusText.text = message;
        }
    }
}
