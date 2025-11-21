using UnityEngine;
using TMPro;
using System.Collections;

namespace GeospatialTesting
{
    /// <summary>
    /// Manages UI status messages and object information display.
    /// All UI elements are directly in the main Canvas.
    /// Enhanced with timed status messages and model selection.
    /// </summary>
    public class GeospatialUIManager : MonoBehaviour
    {
        // Note: All UI elements are now directly in the main Canvas, no panels used


        [Header("Status Display")]
        [Tooltip("Text component to display real-time status and connection info.")]
        [SerializeField] private TextMeshProUGUI statusText;

        [Header("Object Info Display")]
        [Tooltip("Text component to display selected object information.")]
        [SerializeField] private TextMeshProUGUI objectInfoText;

        [Header("Model Selection")]
        [Tooltip("Dropdown for selecting models in testing mode.")]
        [SerializeField] private TMP_Dropdown modelDropdown;

        [Header("Model GameObjects")]
        [Tooltip("The root GameObject of the main building model.")]
        [SerializeField] private GameObject modelRoot;

        [Tooltip("The root GameObject of the floor utilities model.")]
        [SerializeField] private GameObject floorUtilities;

        [Header("Timing Settings")]
        [Tooltip("How long to show temporary status messages (seconds).")]
        [SerializeField] private float statusMessageDuration = 3f;

        // Note: Guide message duration removed as guide text was removed

        // Singleton pattern to allow easy access from other scripts
        public static GeospatialUIManager Instance { get; private set; }

        private string _persistentStatusMessage = "";
        private Coroutine _statusCoroutine;

        private void Awake()
        {
            // Singleton setup
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
            }
            else
            {
                Instance = this;
            }
        }

        void Start()
        {
            // Initialize with default status
            UpdateStatus("Ready to place model. Point camera at a flat surface.");
            InitializeModelDropdown();
            OnModelSelectionChanged(modelDropdown.value);
        }

        // Note: Panel methods removed since all UI is directly in Canvas
        // All UI elements are always visible, controlled by individual component visibility

        /// <summary>
        /// Updates the status text with the provided message.
        /// </summary>
        /// <param name="message">The message to display.</param>
        public void UpdateStatus(string message)
        {
            UpdateStatus(message, false);
        }

        /// <summary>
        /// Updates the status text with the provided message, optionally as temporary.
        /// </summary>
        /// <param name="message">The message to display.</param>
        /// <param name="isTemporary">If true, message will auto-clear after duration.</param>
        public void UpdateStatus(string message, bool isTemporary)
        {
            if (statusText != null)
            {
                statusText.text = message;
            }
            Debug.Log($"[GeospatialUIManager] {message}");

            if (isTemporary)
            {
                if (_statusCoroutine != null)
                {
                    StopCoroutine(_statusCoroutine);
                }
                _statusCoroutine = StartCoroutine(ClearStatusAfterDelay());
            }
            else
            {
                _persistentStatusMessage = message;
            }
        }

        // Note: UpdateGuide methods removed as guide text was removed



        /// <summary>
        /// Shows a quick status message that auto-clears.
        /// </summary>
        /// <param name="message">The temporary message.</param>
        public void ShowQuickStatus(string message)
        {
            UpdateStatus(message, true);
        }

        /// <summary>
        /// Updates the object info text with selected object information.
        /// </summary>
        /// <param name="objectName">The name of the selected object.</param>
        /// <param name="description">The description of the selected object.</param>
        /// <param name="distance">The distance to the object (optional).</param>
        public void UpdateObjectInfo(string objectName, string description = "", float distance = 0)
        {
            if (objectInfoText != null)
            {
                string info = objectName;
                if (!string.IsNullOrEmpty(description))
                {
                    info += $"\n{description}";
                }
                if (distance > 0)
                {
                    info += $"\nDistance: {distance:F2}m";
                }
                objectInfoText.text = info;
            }
            Debug.Log($"[GeospatialUIManager] Object Info: {objectName}");
        }

        /// <summary>
        /// Clears the object info text.
        /// </summary>
        public void ClearObjectInfo()
        {
            if (objectInfoText != null)
            {
                objectInfoText.text = "Tap on model objects to select them";
            }
        }

        /// <summary>
        /// Sets the TextMeshProUGUI component for displaying object information.
        /// </summary>
        /// <param name="textComponent">The TextMeshProUGUI component to use for object info.</param>
        public void SetObjectInfoTextComponent(TextMeshProUGUI textComponent)
        {
            objectInfoText = textComponent;
            if (objectInfoText == null)
            {
                Debug.LogWarning("[GeospatialUIManager] ObjectInfoText component was set to null.");
            }
        }



        private IEnumerator ClearStatusAfterDelay()
        {
            yield return new WaitForSeconds(statusMessageDuration);
            if (statusText != null)
            {
                statusText.text = _persistentStatusMessage;
            }
            _statusCoroutine = null;
        }

        // Note: ClearGuideAfterDelay removed as guide text was removed

        /// <summary>
        /// Initializes the model dropdown with available models.
        /// </summary>
        private void InitializeModelDropdown()
        {
            if (modelDropdown == null) return;

            modelDropdown.ClearOptions();
            var options = new System.Collections.Generic.List<string>
            {
                "Model Root (Main Building)",
                "Floor Utilities (Walls & Floor)"
            };
            modelDropdown.AddOptions(options);

            modelDropdown.onValueChanged.AddListener(OnModelSelectionChanged);
        }

        /// <summary>
        /// Handles model selection changes from the dropdown.
        /// </summary>
        private void OnModelSelectionChanged(int index)
        {
            string selectedModel = modelDropdown.options[index].text;
            UpdateStatus($"Selected model: {selectedModel}");

            if (selectedModel == "Model Root (Main Building)")
            {
                if (modelRoot != null) modelRoot.SetActive(true);
                if (floorUtilities != null) floorUtilities.SetActive(false);
            }
            else if (selectedModel == "Floor Utilities (Walls & Floor)")
            {
                if (modelRoot != null) modelRoot.SetActive(false);
                if (floorUtilities != null) floorUtilities.SetActive(true);
            }

            // Notify other components about model selection
            MessageBus.Publish(new ModelSelectedEvent(selectedModel));
        }

        /// <summary>
        /// Gets the currently selected model name.
        /// </summary>
        public string GetSelectedModelName()
        {
            if (modelDropdown != null && modelDropdown.value >= 0)
            {
                return modelDropdown.options[modelDropdown.value].text;
            }
            return "Model Root (Main Building)"; // Default
        }

        /// <summary>
        /// Sets the model dropdown selection programmatically.
        /// </summary>
        public void SetSelectedModel(string modelName)
        {
            if (modelDropdown == null) return;

            for (int i = 0; i < modelDropdown.options.Count; i++)
            {
                if (modelDropdown.options[i].text == modelName)
                {
                    modelDropdown.value = i;
                    OnModelSelectionChanged(i);
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Event for model selection changes.
    /// </summary>
    public class ModelSelectedEvent
    {
        public string SelectedModelName { get; }

        public ModelSelectedEvent(string selectedModelName)
        {
            SelectedModelName = selectedModelName;
        }
    }
}
