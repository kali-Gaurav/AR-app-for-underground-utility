using UnityEngine;
using System.IO;
using GeospatialTesting.Core.Interfaces;

namespace GeospatialTesting.Configuration
{
    public class ConfigurationService : IConfigurationService
    {
        private ProjectSettings _settings;
        public ProjectSettings Settings => _settings;

        private const string _configFileName = "settings.json";

        public ConfigurationService()
        {
            LoadSettings();
        }

        private void LoadSettings()
        {
            string filePath = Path.Combine(Application.streamingAssetsPath, _configFileName);
            if (File.Exists(filePath))
            {
                string dataAsJson = File.ReadAllText(filePath);
                _settings = JsonUtility.FromJson<ProjectSettings>(dataAsJson);
            }
            else
            {
                Debug.LogWarning($"Configuration file not found at {filePath}. Using default settings.");
                _settings = new ProjectSettings();
            }
        }
    }
}