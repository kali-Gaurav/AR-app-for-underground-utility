using System;
using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace GeospatialTesting
{
    /// <summary>
    /// Manages dynamic UI updates for the geospatial AR application.
    /// Handles real-time status updates, accuracy displays, and coordinate information.
    /// </summary>
    public class DynamicUI : MonoBehaviour
    {
        [Header("Status Display")]
        [Tooltip("Main status text component.")]
        public TextMeshProUGUI statusText;

        // Note: Secondary status, accuracy, and coordinate text fields removed as requested

        // Note: Progress bar and loading spinner removed as requested

        [Header("Object Information")]
        [Tooltip("Text for displaying selected object information.")]
        public TextMeshProUGUI objectInfoText;

        //[Tooltip("Text for displaying distance to selected object.")]
        //public TextMeshProUGUI distanceText;

        [Header("Animation Settings")]
        [Tooltip("Duration for text fade animations.")]
        public float fadeDuration = 0.5f;

        [Tooltip("Duration to display temporary messages.")]
        public float messageDisplayTime = 3.0f;

        private Coroutine _statusCoroutine;
        private Color _originalStatusColor;
        private Color _originalSecondaryColor;

        private void Start()
        {
            // Store original colors
            if (statusText != null) _originalStatusColor = statusText.color;
            //if (secondaryStatusText != null) _originalSecondaryColor = secondaryStatusText.color;

            // Initialize UI elements
            InitializeUI();
        }

        // Note: Update method removed as it only handled spinner rotation

        /// <summary>
        /// Initializes all UI elements to default states.
        /// </summary>
        private void InitializeUI()
        {
            SetStatusText("Initializing AR system...");
            SetObjectInfo("", "");
        }

        /// <summary>
        /// Updates the main status text with optional color and auto-hide.
        /// </summary>
        public void UpdateStatus(string message, bool isError = false, bool autoHide = false)
        {
            if (statusText == null) return;

            // Stop any existing coroutine
            if (_statusCoroutine != null)
            {
                StopCoroutine(_statusCoroutine);
            }

            // Set color based on message type
            Color targetColor = isError ? Color.red : _originalStatusColor;
            statusText.color = targetColor;
            statusText.text = message;

            // Start fade animation
            _statusCoroutine = StartCoroutine(FadeText(statusText, 0f, 1f, fadeDuration));

            // Auto-hide if requested
            if (autoHide)
            {
                StartCoroutine(HideStatusAfterDelay(messageDisplayTime));
            }

            Debug.Log($"[DynamicUI] Status: {message}");
        }

        // Note: Progress bar and spinner methods removed as requested

        /// <summary>
        /// Updates object information display.
        /// </summary>
        public void UpdateObjectInfo(string objectName, string description, float distance = 0)
        {
            SetObjectInfo(objectName, description);

            //if (distanceText != null && distance > 0)
            //{
            //    distanceText.text = $"Distance: {distance:F2}m";
            //}
        }

        /// <summary>
        /// Shows alignment progress.
        /// </summary>
        public void ShowAlignmentProgress(string step, float progress)
        {
            UpdateStatus($"Aligning: {step}");
        }

        /// <summary>
        /// Shows completion message.
        /// </summary>
        public void ShowAlignmentComplete()
        {
            UpdateStatus("Alignment Complete!", false, true);
        }

        /// <summary>
        /// Shows error message with appropriate styling.
        /// </summary>
        public void ShowError(string errorMessage)
        {
            UpdateStatus($"Error: {errorMessage}", true, false);
        }

        // Note: Live correction and accuracy status methods removed as they depend on removed UI fields

        // Private helper methods

        private void SetStatusText(string text)
        {
            if (statusText != null) statusText.text = text;
        }

        // Note: Secondary status, accuracy, and coordinate setter methods removed as requested

        private void SetObjectInfo(string name, string description)
        {
            if (objectInfoText != null)
            {
                objectInfoText.text = string.IsNullOrEmpty(name) ? "Tap objects to select" : $"{name}\n{description}";
            }
        }

        private IEnumerator FadeText(TextMeshProUGUI textComponent, float startAlpha, float endAlpha, float duration)
        {
            if (textComponent == null) yield break;

            Color color = textComponent.color;
            float startTime = Time.time;

            while (Time.time - startTime < duration)
            {
                float t = (Time.time - startTime) / duration;
                color.a = Mathf.Lerp(startAlpha, endAlpha, t);
                textComponent.color = color;
                yield return null;
            }

            color.a = endAlpha;
            textComponent.color = color;
        }

        private IEnumerator HideStatusAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (statusText != null)
            {
                StartCoroutine(FadeText(statusText, 1f, 0f, fadeDuration));
            }
        }

        // Note: HideProgressAfterDelay method removed as it depends on removed UI fields
    }
}
