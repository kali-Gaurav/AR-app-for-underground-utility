using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic; // Required for List
using System; // Required for Serializable

namespace GeospatialTesting
{
    /// <summary>
    /// A structure to associate a model's name with its GameObject.
    /// </summary>
    [Serializable]
    public struct ModelEntry
    {
        public string modelName;
        public GameObject modelObject;
    }

    /// <summary>
    /// Manages UI status messages and object information display.
    /// All UI elements are directly in the main Canvas.
    /// Enhanced with timed status messages and dynamic model selection.
    /// </summary>
    public class GeospatialUIManager : MonoBehaviour
    {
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
        [Tooltip("The list of all available models.")]
        [SerializeField] private List<ModelEntry> availableModels;

        [Header("Timing Settings")]
        [Tooltip("How long to show temporary status messages (seconds).")]
        [SerializeField] private float statusMessageDuration = 3f;

        public static GeospatialUIManager Instance { get; private set; }

        private string _persistentStatusMessage = "";
        private Coroutine _statusCoroutine;

        private void Awake()
        {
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
            UpdateStatus("Ready to place model. Point camera at a flat surface.");
            InitializeModelDropdown();
            // Initially select the first model if the list is not empty
            if (availableModels != null && availableModels.Count > 0)
            {
                OnModelSelectionChanged(modelDropdown.value);
            }
        }

        public void UpdateStatus(string message)
        {
            UpdateStatus(message, false);
        }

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

        public void ShowQuickStatus(string message)
        {
            UpdateStatus(message, true);
        }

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

        public void ClearObjectInfo()
        {
            if (objectInfoText != null)
            {
                objectInfoText.text = "Tap on model objects to select them";
            }
        }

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

        /// <summary>
        /// Initializes the model dropdown with available models from the list.
        /// </summary>
        private void InitializeModelDropdown()
        {
            if (modelDropdown == null) return;

            modelDropdown.ClearOptions();

            if (availableModels == null || availableModels.Count == 0)
            {
                UpdateStatus("No models have been configured in the GeospatialUIManager.", true);
                return;
            }

            List<string> options = new List<string>();
            foreach (var model in availableModels)
            {
                options.Add(model.modelName);
            }
            modelDropdown.AddOptions(options);

            modelDropdown.onValueChanged.AddListener(OnModelSelectionChanged);
        }

        /// <summary>
        /// Handles model selection changes from the dropdown dynamically.
        /// </summary>
        private void OnModelSelectionChanged(int index)
        {
            if (availableModels == null || index < 0 || index >= availableModels.Count)
            {
                return;
            }

            string selectedModelName = availableModels[index].modelName;
            UpdateStatus($"Selected model: {selectedModelName}");

            // Activate the selected model and deactivate all others
            foreach (var modelEntry in availableModels)
            {
                if (modelEntry.modelObject != null)
                {
                    modelEntry.modelObject.SetActive(modelEntry.modelName == selectedModelName);
                }
            }

            // Notify other components about model selection
            MessageBus.Publish(new ModelSelectedEvent(selectedModelName));
        }

        /// <summary>
        /// Gets the currently selected model name.
        /// </summary>
        public string GetSelectedModelName()
        {
            if (modelDropdown != null && modelDropdown.options.Count > modelDropdown.value && modelDropdown.value >= 0)
            {
                return modelDropdown.options[modelDropdown.value].text;
            }
            return (availableModels != null && availableModels.Count > 0) ? availableModels[0].modelName : "No models available";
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
