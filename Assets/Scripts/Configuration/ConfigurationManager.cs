using UnityEngine;
using GeospatialTesting.Core.Interfaces;
using GeospatialTesting.Core.DI;

namespace GeospatialTesting.Configuration
{
    /// <summary>
    /// Manages and provides access to the application settings.
    /// This component should be placed on a persistent GameObject in the scene.
    /// </summary>
    public class ConfigurationManager : MonoBehaviour, IConfigurationService
    {
        [SerializeField]
        [Tooltip("The ProjectSettings ScriptableObject to use for this application.")]
        private ProjectSettings _projectSettings;

        public ProjectSettings Settings => _projectSettings;

        private void Awake()
        {
            if (_projectSettings == null)
            {
                Debug.LogError("ProjectSettings ScriptableObject is not assigned in the ConfigurationManager inspector!", this);
                // As a fallback, try to load a default from Resources, but this is not ideal.
                _projectSettings = Resources.Load<ProjectSettings>("DefaultProjectSettings");
                if (_projectSettings == null)
                {
                    Debug.LogError("Could not load fallback 'DefaultProjectSettings' from a Resources folder. Please assign settings in the inspector.", this);
                    return;
                }
            }

            // Register this service with the ServiceLocator.
            // This makes the configuration available to any part of the app
            // without requiring a direct reference.
            ServiceLocator.Register<IConfigurationService>(this);
        }

        private void OnDestroy()
        {
            // It's good practice to clean up the service locator if this object is destroyed,
            // though for a persistent manager, this may not be strictly necessary.
            ServiceLocator.Clear();
        }
    }
}
