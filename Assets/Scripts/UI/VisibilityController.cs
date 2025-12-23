using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the visibility of a GameObject by adjusting the alpha of its material.
/// This script should be attached to the GameObject whose visibility you want to control.
/// </summary>
public class VisibilityController : MonoBehaviour
{
    private Renderer objectRenderer;

    void Start()
    {
        objectRenderer = GetComponent<Renderer>();
        if (objectRenderer == null)
        {
            Debug.LogError("VisibilityController: Renderer component not found on this GameObject. Please make sure the object has a MeshRenderer or SkinnedMeshRenderer.", this);
            enabled = false; // Disable this script if there's no renderer
            return;
        }

        // This approach requires a material that supports transparency.
        // For Unity's Standard Shader, you would need to set the "Rendering Mode" to "Transparent" or "Fade".
        // For URP/HDRP, you would use a material with a "Surface Type" of "Transparent".
    }

    /// <summary>
    /// Sets the visibility of the object.
    /// Connect this method to the OnValueChanged event of a Slider UI component in the Unity Editor.
    /// The slider's value range should be from 0 (invisible) to 1 (fully visible).
    /// </summary>
    /// <param name="alpha">The desired alpha value (0.0 to 1.0).</param>
    public void SetVisibility(float alpha)
    {
        if (objectRenderer == null)
        {
            return;
        }

        // Clamp the alpha value to be between 0 and 1
        alpha = Mathf.Clamp01(alpha);

        // Get the current color of the material
        Color color = objectRenderer.material.color;

        // Set the new alpha value
        color.a = alpha;

        // Apply the new color to the material
        objectRenderer.material.color = color;
    }
}
