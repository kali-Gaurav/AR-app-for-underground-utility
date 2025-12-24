// In file: Assets/Scripts/Managers/XRayManager.cs
using UnityEngine;
using System.Collections.Generic;

namespace BTP.Managers
{
    /// <summary>
    /// Manages the X-Ray effect by updating shader properties based on a Transform's position and scale.
    /// </summary>
    public class XRayManager : MonoBehaviour
    {
        [Header("Scene References")]
        [Tooltip("The Transform of the GameObject that defines the center and size of the X-Ray effect.")]
        public Transform xrayBox;

        [Tooltip("A list of all materials that use the X-Ray shader.")]
        public List<Material> xrayMaterials;

        // For performance, we can cache the shader property IDs.
        private static readonly int XRayCenterID = Shader.PropertyToID("_XRayCenter");
        private static readonly int XRaySizeID = Shader.PropertyToID("_XRaySize");

        void Update()
        {
            if (xrayBox == null || xrayMaterials == null || xrayMaterials.Count == 0)
            {
                // To avoid spamming the log, we can disable the component if not configured.
                // Debug.LogWarning("XRayManager is not fully configured. Please assign the X-Ray Box and Materials.");
                return;
            }

            // Get the position and scale from the Transform.
            // The shader uses world position for the center.
            Vector4 center = xrayBox.position;
            // The localScale of the box defines the size of the effect.
            Vector4 size = xrayBox.localScale;

            // Update all materials in the list.
            foreach (var mat in xrayMaterials)
            {
                if (mat != null)
                {
                    mat.SetVector(XRayCenterID, center);
                    mat.SetVector(XRaySizeID, size);
                }
            }
        }
    }
}
