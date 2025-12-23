using UnityEngine;
using GeospatialTesting.Core.Interfaces;
using GeospatialTesting.Configuration;
using Unity.XR.CoreUtils;
using UnityEngine.XR.ARFoundation;
using Google.XR.ARCoreExtensions;
using GeospatialTesting.Core.Wrappers;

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
                    _instance = FindObjectOfType<SceneContext>();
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

            var anchorManager = FindObjectOfType<ARAnchorManager>();
            var arSessionOrigin = FindObjectOfType<XROrigin>();
            var arInputManager = FindObjectOfType<ARInputManager>();
            var arEarthManager = FindObjectOfType<AREarthManager>();

            var alignController = FindObjectOfType<AlignController>();
            alignController.Construct(new ARAnchorManagerWrapper(anchorManager), arSessionOrigin, arInputManager, arEarthManager, configService);
            _container.Register<IAlignController>(alignController);

            var geospatialManager = FindObjectOfType<GeospatialTestManager>();
            geospatialManager._alignController = alignController;
            _container.Register<IGeospatialManager>(geospatialManager);

            var liveRealigner = FindObjectOfType<LiveRealigner>();
            if(liveRealigner != null)
            {
                liveRealigner.GeospatialManager = geospatialManager;
            }

            DontDestroyOnLoad(gameObject);
        }
    }
}