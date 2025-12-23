using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

namespace GeospatialTesting
{
    /// <summary>
    /// Represents information about a selected object in the 3D model.
    /// </summary>
    [Serializable]
    public struct ObjectInfo
    {
        public string name;
        public string description;
        public Vector3 worldPosition;
        public float distanceFromCamera;
    }

    /// <summary>
    /// Makes the 3D model interactive by enabling raycasting and object selection.
    /// Provides information about selected objects and handles user interaction.
    /// </summary>
    public class InteractiveModel : MonoBehaviour
    {
        [Header("Interaction Settings")]
        [Tooltip("The camera used for raycasting (usually AR Camera).")]
        public Camera arCamera;

        [Tooltip("Maximum distance for raycasting.")]
        public float maxRaycastDistance = 100f;

        [Tooltip("Layer mask for objects that can be selected.")]
        public LayerMask selectableLayers;

        [Header("UI Feedback")]
        [Tooltip("Text component to display selected object information.")]
        public TextMeshProUGUI objectInfoText;

        [Header("Visual Feedback")]
        [Tooltip("Material to apply when an object is selected.")]
        public Material selectionMaterial;

        [Tooltip("Material to apply when an object is highlighted.")]
        public Material highlightMaterial;

        [Tooltip("Particle system for selection feedback.")]
        public ParticleSystem selectionParticles;

        public event Action<ObjectInfo> OnObjectSelected;
        public event Action OnObjectDeselected;

        private GameObject _selectedObject;
        private GameObject _highlightedObject;
        private Material _originalMaterial;
        private Material _originalHighlightMaterial;
        private bool _isInteracting = false;

        private void Start()
        {
            if (arCamera == null)
            {
                var renderingConfigurator = FindFirstObjectByType<RenderingConfigurator>();
                if (renderingConfigurator != null)
                {
                    arCamera = renderingConfigurator.arCamera;
                }
                else
                {
                    arCamera = Camera.main;
                }

                if (arCamera == null)
                {
                    Debug.LogError("[InteractiveModel] No camera assigned and no main camera found!");
                    enabled = false;
                    return;
                }
            }

            // Set default layer mask if not specified
            if (selectableLayers == 0)
            {
                selectableLayers = LayerMask.GetMask("Default");
            }

            UpdateUI("", "");

            if (objectInfoText == null)
            {
                Debug.LogWarning("[InteractiveModel] objectInfoText is not assigned.");
            }
            if (selectionMaterial == null)
            {
                Debug.LogWarning("[InteractiveModel] selectionMaterial is not assigned.");
            }
            if (highlightMaterial == null)
            {
                Debug.LogWarning("[InteractiveModel] highlightMaterial is not assigned.");
            }
            _isInteracting = true;
        }

        private void Update()
        {
            if (_isInteracting)
            {
                HandleInteraction();
            }
        }

        /// <summary>
        /// Handles touch input and raycasting for object selection.
        /// </summary>
        private void HandleInteraction()
        {
            // Check for touch input using new Input System
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                Vector2 touchPosition = Touchscreen.current.primaryTouch.position.ReadValue();

                // Check if touch is over UI
                if (EventSystem.current.IsPointerOverGameObject(Touchscreen.current.primaryTouch.touchId.ReadValue()))
                {
                    return;
                }

                PerformRaycast(touchPosition);
            }
            // Also support mouse input for testing in editor
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !EventSystem.current.IsPointerOverGameObject())
            {
                PerformRaycast(Mouse.current.position.ReadValue());
            }
        }

        /// <summary>
        /// Performs raycast from screen position and handles object selection.
        /// </summary>
        private void PerformRaycast(Vector3 screenPosition)
        {
            Ray ray = arCamera.ScreenPointToRay(screenPosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, maxRaycastDistance, selectableLayers))
            {
                GameObject hitObject = hit.collider.gameObject;

                // Check if we hit the same object (deselect) or a different object (select)
                if (_selectedObject == hitObject)
                {
                    DeselectObject();
                }
                else
                {
                    SelectObject(hitObject, hit.point, hit.distance);
                }
            }
            else
            {
                // Clear selection if clicking on empty space
                DeselectObject();
            }
        }

        /// <summary>
        /// Selects an object and provides visual/audio feedback.
        /// </summary>
        private void SelectObject(GameObject obj, Vector3 hitPoint, float distance)
        {
            // Deselect previous object first
            if (_selectedObject != null)
            {
                DeselectObject();
            }

            _selectedObject = obj;

            // Store original material for restoration
            Renderer renderer = _selectedObject.GetComponent<Renderer>();
            if (renderer != null)
            {
                _originalMaterial = renderer.material;
                renderer.material = selectionMaterial;
            }

            // Play selection particles if available
            if (selectionParticles != null)
            {
                selectionParticles.transform.position = hitPoint;
                selectionParticles.Play();
            }

            // Create object info
            ObjectInfo info = new ObjectInfo
            {
                name = _selectedObject.name,
                description = GetObjectDescription(_selectedObject),
                worldPosition = hitPoint,
                distanceFromCamera = distance
            };

            // Update UI
            UpdateUI(info.name, info.description, distance);

            // Trigger event
            OnObjectSelected?.Invoke(info);

            Debug.Log($"[InteractiveModel] Selected object: {info.name} at distance {distance:F2}m");
        }

        /// <summary>
        /// Deselects the currently selected object.
        /// </summary>
        private void DeselectObject()
        {
            if (_selectedObject == null) return;

            // Restore original material
            Renderer renderer = _selectedObject.GetComponent<Renderer>();
            if (renderer != null && _originalMaterial != null)
            {
                renderer.material = _originalMaterial;
            }

            Debug.Log($"[InteractiveModel] Deselected object: {_selectedObject.name}");

            // Clear selection
            _selectedObject = null;
            _originalMaterial = null;

            // Update UI
            UpdateUI("", "");

            // Trigger event
            OnObjectDeselected?.Invoke();
        }

        /// <summary>
        /// Highlights an object without selecting it (for hover effects).
        /// </summary>
        private void HighlightObject(GameObject obj)
        {
            if (_highlightedObject == obj) return;

            // Clear previous highlight
            ClearHighlight();

            _highlightedObject = obj;

            // Apply highlight material
            Renderer renderer = _highlightedObject.GetComponent<Renderer>();
            if (renderer != null)
            {
                _originalHighlightMaterial = renderer.material;
                renderer.material = highlightMaterial;
            }
        }

        /// <summary>
        /// Clears the current highlight.
        /// </summary>
        private void ClearHighlight()
        {
            if (_highlightedObject == null) return;

            // Restore original material
            Renderer renderer = _highlightedObject.GetComponent<Renderer>();
            if (renderer != null && _originalHighlightMaterial != null)
            {
                renderer.material = _originalHighlightMaterial;
            }

            _highlightedObject = null;
            _originalHighlightMaterial = null;
        }

        /// <summary>
        /// Gets a description for the selected object based on its name or components.
        /// </summary>
        private string GetObjectDescription(GameObject obj)
        {
            // Check for custom description component
            ObjectDescription desc = obj.GetComponent<ObjectDescription>();
            if (desc != null)
            {
                return desc.description;
            }

            // Generate description based on object name or type
            if (obj.name.Contains("Sphere") || obj.name.Contains("Point"))
            {
                return "Survey reference point for alignment";
            }
            else if (obj.name.Contains("Building") || obj.name.Contains("Structure"))
            {
                return "3D model structure";
            }
            else
            {
                return "Interactive 3D object";
            }
        }

        /// <summary>
        /// Updates the UI with object information.
        /// </summary>
        private void UpdateUI(string objectName, string description, float distance = 0)
        {
            if (objectInfoText != null)
            {
                if (string.IsNullOrEmpty(objectName))
                {
                    objectInfoText.text = "Tap on model objects to select them";
                }
                else
                {
                    objectInfoText.text = $"{objectName}\n{description}";
                }
            }

            // Note: Distance text removed as requested - keeping only object info

            // Update centralized UI manager
            if (GeospatialUIManager.Instance != null)
            {
                if (!string.IsNullOrEmpty(objectName))
                {
                    GeospatialUIManager.Instance.UpdateStatus($"Selected: {objectName} - {description}", StatusType.Info);
                }
                else
                {
                    GeospatialUIManager.Instance.UpdateStatus("Tap on model objects to select them");
                }
            }
        }

        /// <summary>
        /// Gets the currently selected object.
        /// </summary>
        public GameObject GetSelectedObject()
        {
            return _selectedObject;
        }

        /// <summary>
        /// Forces selection of a specific object programmatically.
        /// </summary>
        public void SelectObjectProgrammatically(GameObject obj)
        {
            if (obj == null) return;

            Vector3 position = obj.transform.position;
            float distance = Vector3.Distance(arCamera.transform.position, position);
            SelectObject(obj, position, distance);
        }

        /// <summary>
        /// Clears any current selection.
        /// </summary>
        public void ClearSelection()
        {
            DeselectObject();
        }

        /// <summary>
        /// Enables or disables interaction.
        /// </summary>
        public void SetInteractionEnabled(bool enabled)
        {
            _isInteracting = enabled;
            if (!enabled)
            {
                ClearSelection();
                ClearHighlight();
            }
        }
    }

    /// <summary>
    /// Optional component to add custom descriptions to objects.
    /// </summary>
    public class ObjectDescription : MonoBehaviour
    {
        [TextArea(3, 10)]
        public string description = "No description available";
    }
}
