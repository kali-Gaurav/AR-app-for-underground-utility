using UnityEngine;
using TMPro; // For TextMeshPro

namespace GeospatialTesting
{
    public class SelectableObjectInfo : MonoBehaviour
    {
        [Header("Object Information")]
        public string objectName = "Unnamed Object";
        [TextArea(3, 5)]
        public string description = "No description provided.";

        [Header("Selection Feedback")]
        [Tooltip("Material to use when the object is selected.")]
        public Material highlightMaterial;
        [Tooltip("Original material(s) of the object.")]
        public Material[] originalMaterials; // Use an array for objects with multiple materials

        private Renderer _renderer;
        private bool _isSelected = false;

        void Awake()
        {
            _renderer = GetComponent<Renderer>();
            if (_renderer != null)
            {
                // Store original materials if not already set in Inspector
                if (originalMaterials == null || originalMaterials.Length == 0)
                {
                    originalMaterials = _renderer.sharedMaterials;
                }
            }
            else
            {
                Debug.LogWarning($"SelectableObjectInfo on {gameObject.name} requires a Renderer component for visual feedback.");
            }

            // Ensure a collider exists for raycasting
            if (GetComponent<Collider>() == null)
            {
                Debug.LogWarning($"SelectableObjectInfo on {gameObject.name} requires a Collider component for selection detection.");
            }
        }

        public void OnSelect()
        {
            if (_isSelected) return;

            _isSelected = true;
            ApplyHighlightMaterial();
            Debug.Log($"Selected: {objectName}");
        }

        public void OnDeselect()
        {
            if (!_isSelected) return;

            _isSelected = false;
            ApplyOriginalMaterials();
            Debug.Log($"Deselected: {objectName}");
        }

        private void ApplyHighlightMaterial()
        {
            if (_renderer != null && highlightMaterial != null)
            {
                Material[] newMaterials = new Material[_renderer.sharedMaterials.Length];
                for (int i = 0; i < newMaterials.Length; i++)
                {
                    newMaterials[i] = highlightMaterial;
                }
                _renderer.sharedMaterials = newMaterials;
            }
        }

        private void ApplyOriginalMaterials()
        {
            if (_renderer != null && originalMaterials != null && originalMaterials.Length > 0)
            {
                _renderer.sharedMaterials = originalMaterials;
            }
        }

        public string GetInfoText()
        {
            return $"<color=#00FF00><b>{objectName}</b></color>\n{description}";
        }
    }
}
