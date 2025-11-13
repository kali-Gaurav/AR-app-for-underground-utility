using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Controls the visibility (alpha transparency) of a model and all its children
/// based on a float value, typically driven by a UI Slider.
/// 
/// IMPORTANT: This script requires the model's materials to be set to
/// "Transparent" or "Fade" in the Unity Inspector. It will not work
/// on "Opaque" materials.
/// </summary>
public class ModelVisibilityController : MonoBehaviour
{
    [Tooltip("The parent GameObject of the model whose visibility will be controlled.")]
    public GameObject modelRoot;

    private List<Material> _instancedMaterials = new List<Material>();

    // Shader property IDs for performance
    private static readonly int ColorPropertyID = Shader.PropertyToID("_Color");
    private static readonly int BaseColorPropertyID = Shader.PropertyToID("_BaseColor");

    void Start()
    {
        if (modelRoot == null)
        {
            Debug.LogError("Model Root is not assigned in the ModelVisibilityController.", this);
            this.enabled = false;
            return;
        }

        var renderers = modelRoot.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            Debug.LogWarning("No renderers found on the model root or its children.", this);
            this.enabled = false;
            return;
        }

        // Create instances of all materials to avoid modifying the shared material assets.
        // We access .materials (plural) to create the instances.
        foreach (var renderer in renderers)
        {
            // To safely create material instances at runtime without modifying the prefab asset,
            // we get the shared materials and then create new instances from them.
            var sharedMaterials = renderer.sharedMaterials;
            var instancedMaterialsForRenderer = new Material[sharedMaterials.Length];
            for (int i = 0; i < sharedMaterials.Length; i++)
            {
                // Create a new instance of the shared material.
                var newMaterialInstance = new Material(sharedMaterials[i]);

                // --- Recalibrated for URP/HDRP "Lit" Shader ---
                // Check if the material is a URP/HDRP "Lit" shader by looking for the "_Surface" property.
                if (newMaterialInstance.HasProperty("_Surface"))
                {
                    // Set Surface Type to "Transparent". In Lit shaders, 0 is Opaque, 1 is Transparent.
                    newMaterialInstance.SetFloat("_Surface", 1.0f);
                    // Set Blending Mode to "Alpha". In Lit shaders, 0 is Alpha, 1 is Premultiply, etc.
                    newMaterialInstance.SetFloat("_Blend", 0.0f);
                }
                else // Fallback for the old Built-in Render Pipeline "Standard" shader
                {
                    newMaterialInstance.SetOverrideTag("RenderType", "Transparent");
                    newMaterialInstance.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    newMaterialInstance.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    newMaterialInstance.SetInt("_ZWrite", 0);
                    newMaterialInstance.DisableKeyword("_ALPHATEST_ON");
                    newMaterialInstance.EnableKeyword("_ALPHABLEND_ON");
                    newMaterialInstance.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    newMaterialInstance.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                }

                instancedMaterialsForRenderer[i] = newMaterialInstance;
            }
            renderer.materials = instancedMaterialsForRenderer; // Assign the new instances back to the renderer
            _instancedMaterials.AddRange(instancedMaterialsForRenderer);
        }
    }

    /// <summary>
    /// Sets the visibility of the model. This method should be called from a UI Slider's OnValueChanged event.
    /// </summary>
    /// <param name="visibility">A value from 0.0 (invisible) to 1.0 (fully opaque).</param>
    public void SetVisibility(float visibility)
    {
        if (_instancedMaterials.Count == 0) return;

        // Clamp the value to be safe
        visibility = Mathf.Clamp01(visibility);

        foreach (var mat in _instancedMaterials)
        {
            // To support both built-in and URP/HDRP shaders, we try to set the color on both common property names.
            // URP/HDRP "Lit" shaders use "_BaseColor".
            if (mat.HasProperty(BaseColorPropertyID))
            {
                Color color = mat.GetColor(BaseColorPropertyID);
                mat.SetColor(BaseColorPropertyID, new Color(color.r, color.g, color.b, visibility));
            }
            // Older Built-in "Standard" shaders use "_Color".
            else if (mat.HasProperty(ColorPropertyID))
            {
                Color color = mat.GetColor(ColorPropertyID);
                mat.SetColor(ColorPropertyID, new Color(color.r, color.g, color.b, visibility));
            }
        }
    }
}