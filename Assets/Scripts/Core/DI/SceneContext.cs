using UnityEngine;
using GeospatialTesting.Core.Interfaces;
using GeospatialTesting.Configuration;
using Unity.XR.CoreUtils;
using UnityEngine.XR.ARFoundation;
using Google.XR.ARCoreExtensions;
using GeospatialTesting.Core.Wrappers;
using GeospatialTesting.Devices;
using GeospatialTesting.Geospatial; // Added for MockGNSSManager

namespace GeospatialTesting.Core.DI
{
    public class SceneContext : MonoBehaviour
    {
        private static SceneContext _instance;
        public static SceneContext Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<SceneContext>();
                }
                return _instance;
            }
        }

        private IServiceContainer _container;
        public IServiceContainer Container => _container;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            
            _container = new ServiceContainer();

            // Register services
            var configService = new ConfigurationService();
            _container.Register<IConfigurationService>(configService);

            var anchorManager = FindFirstObjectByType<ARAnchorManager>();
            var arSessionOrigin = FindFirstObjectByType<XROrigin>();
            var arInputManager = FindFirstObjectByType<ARInputManager>();
            var arEarthManager = FindFirstObjectByType<AREarthManager>();

            // Register IGNSSManager
            IGNSSManager gnssManagerInstance = null;
            var mockGNSSManager = FindFirstObjectByType<MockGNSSManager>();
            if (mockGNSSManager != null)
            {
                gnssManagerInstance = mockGNSSManager;
                _container.Register<IGNSSManager>(gnssManagerInstance);
                Debug.Log("Registered MockGNSSManager as IGNSSManager.");
            }
            else
            {
                // Fallback or error if no mock manager is present and a real one isn't configured
                Debug.LogWarning("MockGNSSManager not found in scene. IGNSSManager will not be available.");
                // Potentially register a NoOpGNSSManager here if it's critical for the app not to crash.
            }
            
            // Register IFLX100Device
            IFLX100Device flx100DeviceInstance = null;
            var mockFLX100Device = FindFirstObjectByType<MockFLX100Device>();
            if (mockFLX100Device != null)
            {
                flx100DeviceInstance = mockFLX100Device;
                _container.Register<IFLX100Device>(flx100DeviceInstance);
                Debug.Log("Registered MockFLX100Device as IFLX100Device.");
            }
            else
            {
                Debug.LogWarning("MockFLX100Device not found in scene. IFLX100Device will not be available.");
            }


            var alignController = FindFirstObjectByType<AlignController>();
            if (alignController == null)
            {
                Debug.LogError("SceneContext: AlignController not found in scene. Critical component missing.");
                return;
            }
            
            // Use parameterless wrapper ctor; initialize wrapper if ARAnchorManager is required by ARAnchorManagerWrapper
            var anchorWrapper = new ARAnchorManagerWrapper();
            alignController.Construct(anchorWrapper, arSessionOrigin, arInputManager, arEarthManager, configService, gnssManagerInstance, flx100DeviceInstance);
            _container.Register<IAlignController>(alignController);

            var geospatialManager = FindFirstObjectByType<GeospatialTestManager>();
            if (geospatialManager != null)
            {
                geospatialManager._alignController = alignController;
                _container.Register<IGeospatialManager>(geospatialManager);
                Debug.Log("Registered GeospatialTestManager as IGeospatialManager.");
            }
            else
            {
                Debug.LogWarning("SceneContext: GeospatialTestManager not found in scene. Geospatial features may be unavailable.");
            }

            var liveRealigner = FindFirstObjectByType<LiveRealigner>();
            if(liveRealigner != null)
            {
                liveRealigner.GeospatialManager = geospatialManager;
                Debug.Log("Registered LiveRealigner.");
            }

            DontDestroyOnLoad(gameObject);
        }
    }
}