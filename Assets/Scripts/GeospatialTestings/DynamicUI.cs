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

        [Tooltip("Secondary status text for additional information.")]
        public TextMeshProUGUI secondaryStatusText;

        [Header("Accuracy & Coordinates")]
        [Tooltip("Text for displaying GNSS accuracy information.")]
        public TextMeshProUGUI accuracyText;

        [Tooltip("Text for displaying current coordinates.")]
        public TextMeshProUGUI coordinateText;

        [Header("Progress & Feedback")]
        [Tooltip("Progress bar for alignment process.")]
        public Slider progressBar;

        [Tooltip("Loading spinner image.")]
        public Image loadingSpinner;

        [Header("Object Information")]
        [Tooltip("Text for displaying selected object information.")]
        public TextMeshProUGUI objectInfoText;

        [Tooltip("Text for displaying distance to selected object.")]
        public TextMeshProUGUI distanceText;

        [Header("Animation Settings")]
        [Tooltip("Duration for text fade animations.")]
        public float fadeDuration = 0.5f;

        [Tooltip("Duration to display temporary messages.")]
        public float messageDisplayTime = 3.0f;

        [Tooltip("Speed of loading spinner rotation.")]
        public float spinnerSpeed = 180f;

        private Coroutine _statusCoroutine;
        private Coroutine _spinnerCoroutine;
        private Color _originalStatusColor;
        private Color _originalSecondaryColor;

        private void Start()
        {
            // Store original colors
            if (statusText != null) _originalStatusColor = statusText.color;
            if (secondaryStatusText != null) _originalSecondaryColor = secondaryStatusText.color;

            // Initialize UI elements
            InitializeUI();
        }

        private void Update()
        {
            // Rotate loading spinner if active
            if (loadingSpinner != null && loadingSpinner.gameObject.activeSelf)
            {
                loadingSpinner.transform.Rotate(Vector3.forward, spinnerSpeed * Time.deltaTime);
            }
        }

        /// <summary>
        /// Initializes all UI elements to default states.
        /// </summary>
        private void InitializeUI()
        {
            SetStatusText("Initializing AR system...");
            SetSecondaryStatusText("");
            SetAccuracyText("Accuracy: Calculating...");
            SetCoordinateText("Coordinates: Waiting for GPS...");
            SetProgress(0f);
            HideLoadingSpinner();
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

        /// <summary>
        /// Updates the secondary status text.
        /// </summary>
        public void UpdateSecondaryStatus(string message)
        {
            if (secondaryStatusText == null) return;

            secondaryStatusText.text = message;
            secondaryStatusText.color = _originalSecondaryColor;
        }

        /// <summary>
        /// Updates the accuracy display.
        /// </summary>
        public void UpdateAccuracy(float horizontalAccuracy, float verticalAccuracy, bool isHighAccuracy)
        {
            if (accuracyText == null) return;

            string accuracyInfo = $"H: {horizontalAccuracy:F3}m | V: {verticalAccuracy:F3}m";
            accuracyText.text = accuracyInfo;
            accuracyText.color = isHighAccuracy ? Color.green : Color.yellow;
        }

        /// <summary>
        /// Updates the coordinate display.
        /// </summary>
        public void UpdateCoordinates(double latitude, double longitude, double altitude)
        {
            if (coordinateText == null) return;

            string coordInfo = $"Lat: {latitude:F8}\nLon: {longitude:F8}\nAlt: {altitude:F3}m";
            coordinateText.text = coordInfo;
        }

        /// <summary>
        /// Updates the UTM coordinate display.
        /// </summary>
        public void UpdateUTMCoordinates(double easting, double northing, double height, int zone, bool northern)
        {
            if (coordinateText == null) return;

            string hemisphere = northern ? "N" : "S";
            string utmInfo = $"UTM {zone}{hemisphere}\nE: {easting:F2}\nN: {northing:F2}\nH: {height:F3}m";
            coordinateText.text = utmInfo;
        }

        /// <summary>
        /// Sets the progress bar value (0-1).
        /// </summary>
        public void SetProgress(float progress)
        {
            if (progressBar != null)
            {
                progressBar.value = Mathf.Clamp01(progress);
                progressBar.gameObject.SetActive(progress > 0 && progress < 1);
            }
        }

        /// <summary>
        /// Shows the loading spinner.
        /// </summary>
        public void ShowLoadingSpinner()
        {
            if (loadingSpinner != null)
            {
                loadingSpinner.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// Hides the loading spinner.
        /// </summary>
        public void HideLoadingSpinner()
        {
            if (loadingSpinner != null)
            {
                loadingSpinner.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Updates object information display.
        /// </summary>
        public void UpdateObjectInfo(string objectName, string description, float distance = 0)
        {
            SetObjectInfo(objectName, description);

            if (distanceText != null && distance > 0)
            {
                distanceText.text = $"Distance: {distance:F2}m";
            }
        }

        /// <summary>
        /// Shows alignment progress with animated progress bar.
        /// </summary>
        public void ShowAlignmentProgress(string step, float progress)
        {
            UpdateStatus($"Aligning: {step}");
            SetProgress(progress);
            ShowLoadingSpinner();
        }

        /// <summary>
        /// Shows completion message and hides progress indicators.
        /// </summary>
        public void ShowAlignmentComplete()
        {
            UpdateStatus("Alignment Complete!", false, true);
            SetProgress(1f);
            StartCoroutine(HideProgressAfterDelay(2f));
        }

        /// <summary>
        /// Shows error message with appropriate styling.
        /// </summary>
        public void ShowError(string errorMessage)
        {
            UpdateStatus($"Error: {errorMessage}", true, false);
            HideLoadingSpinner();
            SetProgress(0f);
        }

        /// <summary>
        /// Shows live correction information.
        /// </summary>
        public void ShowLiveCorrection(float correctionMagnitude)
        {
            string correctionText = $"Live correction: {correctionMagnitude:F3}m";
            UpdateSecondaryStatus(correctionText);

            // Auto-hide after short time
            StartCoroutine(ClearSecondaryStatusAfterDelay(2f));
        }

        /// <summary>
        /// Displays GNSS accuracy status.
        /// </summary>
        public void ShowAccuracyStatus(bool isHighAccuracy)
        {
            string status = isHighAccuracy ? "HIGH ACCURACY ACTIVE" : "STANDARD ACCURACY";
            UpdateSecondaryStatus(status);
        }

        // Private helper methods

        private void SetStatusText(string text)
        {
            if (statusText != null) statusText.text = text;
        }

        private void SetSecondaryStatusText(string text)
        {
            if (secondaryStatusText != null) secondaryStatusText.text = text;
        }

        private void SetAccuracyText(string text)
        {
            if (accuracyText != null) accuracyText.text = text;
        }

        private void SetCoordinateText(string text)
        {
            if (coordinateText != null) coordinateText.text = text;
        }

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

        private IEnumerator HideProgressAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            SetProgress(0f);
            HideLoadingSpinner();
        }

        private IEnumerator ClearSecondaryStatusAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            SetSecondaryStatusText("");
        }
    }
}
