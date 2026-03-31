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
            try
            {
                string filePath = Path.Combine(Application.streamingAssetsPath, _configFileName);
                
                // Try StreamingAssets first
                if (File.Exists(filePath))
                {
                    string dataAsJson = File.ReadAllText(filePath);
                    if (!string.IsNullOrWhiteSpace(dataAsJson))
                    {
                        _settings = JsonUtility.FromJson<ProjectSettings>(dataAsJson);
                        if (_settings != null)
                        {
                            Debug.Log($"Configuration loaded from {filePath}");
                            return;
                        }
                    }
                }
                
                // Fallback: Try persistent data path
                string persistentPath = Path.Combine(Application.persistentDataPath, _configFileName);
                if (File.Exists(persistentPath))
                {
                    string dataAsJson = File.ReadAllText(persistentPath);
                    if (!string.IsNullOrWhiteSpace(dataAsJson))
                    {
                        _settings = JsonUtility.FromJson<ProjectSettings>(dataAsJson);
                        if (_settings != null)
                        {
                            Debug.Log($"Configuration loaded from {persistentPath}");
                            return;
                        }
                    }
                }
                
                // Create default settings if nothing found
                Debug.LogWarning($"Configuration file not found at {filePath} or {persistentPath}. Using default settings.");
                _settings = new ProjectSettings();
            }
            catch (Exception e)
            {
                Debug.LogError($"Error loading configuration: {e.Message}. Using default settings.");
                _settings = new ProjectSettings();
            }
        }
    }
}