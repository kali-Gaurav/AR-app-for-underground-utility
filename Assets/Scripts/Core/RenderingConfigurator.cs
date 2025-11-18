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
        [Tooltip("The rendering settings to apply.")]
        public RenderingSettings settings;

        [Header("Camera Settings")]
        [Tooltip("The AR camera to configure.")]
        public Camera arCamera;

        private Material _originalSkybox;
        private CameraClearFlags _originalClearFlags;
        private Color _originalBackgroundColor;
        private float _originalFieldOfView;

        private void Start()
        {
            if (settings == null)
            {
                Debug.LogError("[RenderingConfigurator] No RenderingSettings assigned!");
                return;
            }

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

            // Apply AR-optimized settings
            arCamera.clearFlags = settings.cameraClearFlags;
            arCamera.backgroundColor = settings.backgroundColor;
            arCamera.fieldOfView = settings.fieldOfView;

            // Enable necessary camera features
            arCamera.depthTextureMode = settings.enableDepthTexture ? DepthTextureMode.Depth : DepthTextureMode.None;
            arCamera.allowMSAA = true;
            arCamera.allowHDR = true;

            Debug.Log("[RenderingConfigurator] AR camera configured for optimal AR rendering.");
        }

        /// <summary>
        /// Configures rendering pipeline settings.
        /// </summary>
        private void ConfigureRendering()
        {
            if (settings.urpAsset != null)
            {
                // It is recommended to move these settings to the RenderingSettings scriptable object
                // to make them configurable without modifying the code.
                settings.urpAsset.msaaSampleCount = 4; // Multi-sample anti-aliasing
                settings.urpAsset.renderScale = 1.0f; // Full resolution rendering
                settings.urpAsset.shadowDistance = 50f; // Reasonable shadow distance
                settings.urpAsset.shadowCascadeCount = 2; // Balanced shadow cascades

                Debug.Log("[RenderingConfigurator] URP configured for AR rendering.");
            }
            else
            {
                Debug.LogWarning("[RenderingConfigurator] URP asset is not assigned in RenderingSettings. Skipping URP configuration.");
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
        /// Configures skybox for AR.
        /// </summary>
        private void ConfigureSkybox()
        {
            if (settings.skyboxReplacementMaterial != null)
            {
                _originalSkybox = RenderSettings.skybox;
                RenderSettings.skybox = settings.skyboxReplacementMaterial;
            }
        }

        /// <summary>
        /// Configures target frame rate for smooth AR experience.
        /// </summary>
        private void ConfigureFrameRate()
        {
            Application.targetFrameRate = settings.targetFrameRate;
            Debug.Log($"[RenderingConfigurator] Target frame rate set to {settings.targetFrameRate} FPS.");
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
    }
}
