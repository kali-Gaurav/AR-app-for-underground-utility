using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GeospatialTesting
{
    [CreateAssetMenu(fileName = "RenderingSettings", menuName = "Geospatial/Rendering Settings")]
    public class RenderingSettings : ScriptableObject
    {
        [Header("Camera Settings")]
        public CameraClearFlags cameraClearFlags = CameraClearFlags.SolidColor;
        public Color backgroundColor = Color.clear;
        public float fieldOfView = 60f;

        [Header("Rendering Optimization")]
        public bool enableDepthTexture = true;
        public bool enableOpaqueTexture = true;
        public int targetFrameRate = 30;

        [Header("Skybox Control")]
        public Material skyboxReplacementMaterial;

        [Header("Post-Processing")]
        public UniversalRenderPipelineAsset urpAsset;
    }
}
