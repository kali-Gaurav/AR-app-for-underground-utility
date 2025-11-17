using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GeospatialTesting
{
    /// <summary>
    /// Configures rendering settings to prevent skybox and camera issues in AR.
    /// Optimizes rendering for geospatial AR applications.
    /// </summary>
    public class RenderingConfigurator : MonoBehaviour
    {
        [Header("Camera Settings")]
        [Tooltip("The AR camera to configure.")]
        public Camera arCamera;

        [Tooltip("Clear flags for the AR camera.")]
        public CameraClearFlags cameraClearFlags = CameraClearFlags.Depth;

        [Tooltip("Background color when not using skybox.")]
        public Color backgroundColor = Color.clear; // Transparent for AR camera feed

        [Tooltip("Field of view for the AR camera.")]
        public float fieldOfView = 60f;

        [Header("Rendering Optimization")]
        [Tooltip("Enable depth texture for better AR occlusion.")]
        public bool enableDepthTexture = true;

        [Tooltip("Enable opaque texture for post-processing.")]
        public bool enableOpaqueTexture = true;

        [Tooltip("Target frame rate for smooth AR experience.")]
        public int targetFrameRate = 30;

        [Header("Skybox Control")]
        [Tooltip("Material to use instead of skybox.")]
        public Material skyboxReplacementMaterial;

        [Header("Post-Processing")]
        [Tooltip("Universal Render Pipeline asset to configure.")]
        public UniversalRenderPipelineAsset urpAsset;

        private Material _originalSkybox;
        private CameraClearFlags _originalClearFlags;
        private Color _originalBackgroundColor;
        private float _originalFieldOfView;

        private void Start()
        {
            ConfigureCamera();
            ConfigureRendering();
            ConfigureSkybox();
            ConfigureFrameRate();
        }

        private void OnDestroy()
        {
            // Restore original camera settings
            RestoreCameraSettings();
        }

        /// <summary>
        /// Configures the AR camera for optimal AR rendering.
        /// </summary>
        private void ConfigureCamera()
        {
            if (arCamera == null)
            {
                arCamera = Camera.main;
                if (arCamera == null)
                {
                    Debug.LogError("[RenderingConfigurator] No AR camera found!");
                    return;
                }
            }

            // Store original settings
            _originalClearFlags = arCamera.clearFlags;
            _originalBackgroundColor = arCamera.backgroundColor;
            _originalFieldOfView = arCamera.fieldOfView;

            // Apply AR-optimized settings - Depth clear flags are essential for AR camera feed
            arCamera.clearFlags = CameraClearFlags.Depth; // Always use Depth for AR camera feed
            arCamera.backgroundColor = Color.clear; // Transparent background for AR
            arCamera.fieldOfView = fieldOfView;

            // Enable necessary camera features
            arCamera.depthTextureMode = enableDepthTexture ? DepthTextureMode.Depth : DepthTextureMode.None;
            arCamera.allowMSAA = true;
            arCamera.allowHDR = true;

            Debug.Log("[RenderingConfigurator] AR camera configured for optimal AR rendering with Depth clear flags.");
        }

        /// <summary>
        /// Configures rendering pipeline settings.
        /// </summary>
        private void ConfigureRendering()
        {
            if (urpAsset != null)
            {
                // Configure URP settings for AR
                urpAsset.msaaSampleCount = 4; // Multi-sample anti-aliasing
                urpAsset.renderScale = 1.0f; // Full resolution rendering
                urpAsset.shadowDistance = 50f; // Reasonable shadow distance
                urpAsset.shadowCascadeCount = 2; // Balanced shadow cascades

                Debug.Log("[RenderingConfigurator] URP configured for AR rendering.");
            }

            // Configure quality settings
            QualitySettings.vSyncCount = 0; // Disable v-sync for better performance
            QualitySettings.antiAliasing = 4; // 4x MSAA
            QualitySettings.shadowResolution = UnityEngine.ShadowResolution.Medium;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;

            // Configure render pipeline
            GraphicsSettings.useScriptableRenderPipelineBatching = true;
            GraphicsSettings.lightsUseLinearIntensity = true;
        }

        /// <summary>
        /// Configures skybox for AR - don't replace it to allow camera feed through.
        /// </summary>
        private void ConfigureSkybox()
        {
            // For AR, we want to keep the default skybox or use a transparent one
            // Don't replace the skybox as it can interfere with camera feed
            Debug.Log("[RenderingConfigurator] Skybox left unchanged for AR camera feed.");
        }

        /// <summary>
        /// Configures target frame rate for smooth AR experience.
        /// </summary>
        private void ConfigureFrameRate()
        {
            Application.targetFrameRate = targetFrameRate;
            Debug.Log($"[RenderingConfigurator] Target frame rate set to {targetFrameRate} FPS.");
        }

        /// <summary>
        /// Restores original camera settings.
        /// </summary>
        private void RestoreCameraSettings()
        {
            if (arCamera != null)
            {
                arCamera.clearFlags = _originalClearFlags;
                arCamera.backgroundColor = _originalBackgroundColor;
                arCamera.fieldOfView = _originalFieldOfView;
            }

            // Restore skybox
            if (_originalSkybox != null)
            {
                RenderSettings.skybox = _originalSkybox;
            }

            Debug.Log("[RenderingConfigurator] Original rendering settings restored.");
        }

        /// <summary>
        /// Dynamically adjusts rendering quality based on performance.
        /// </summary>
        public void AdjustQualityForPerformance(float currentFPS)
        {
            if (currentFPS < 20)
            {
                // Reduce quality for better performance
                QualitySettings.antiAliasing = 2;
                if (urpAsset != null)
                {
                    urpAsset.renderScale = 0.8f;
                }
                Debug.Log("[RenderingConfigurator] Reduced rendering quality for performance.");
            }
            else if (currentFPS > 50)
            {
                // Increase quality if performing well
                QualitySettings.antiAliasing = 8;
                if (urpAsset != null)
                {
                    urpAsset.renderScale = 1.0f;
                }
                Debug.Log("[RenderingConfigurator] Increased rendering quality.");
            }
        }

        /// <summary>
        /// Toggles depth texture for debugging or performance optimization.
        /// </summary>
        public void SetDepthTextureEnabled(bool enabled)
        {
            if (arCamera != null)
            {
                arCamera.depthTextureMode = enabled ? DepthTextureMode.Depth : DepthTextureMode.None;
            }
        }

        /// <summary>
        /// Updates camera field of view dynamically.
        /// </summary>
        public void SetFieldOfView(float fov)
        {
            if (arCamera != null)
            {
                arCamera.fieldOfView = fov;
            }
        }

        /// <summary>
        /// Sets a custom background color.
        /// </summary>
        public void SetBackgroundColor(Color color)
        {
            backgroundColor = color;
            if (arCamera != null)
            {
                arCamera.backgroundColor = color;
            }
        }
    }
}
