using UnityEngine;
using Mapbox.Unity.Map;
using System.Collections.Generic;
using System.Linq;
using Mapbox.Unity.MeshGeneration.Interfaces; // Still needed for VectorLayerVisualizer if casting is done somewhere.
using Mapbox.Unity.SourceLayers; // Added for VectorSubLayerProperties

namespace BTP.Managers
{
    /// <summary>
    /// Manages the visibility and properties of different vector data layers on the map.
    /// </summary>
    public class MapFeatureManager : MonoBehaviour
    {
        [Tooltip("The main map object in the scene.")]
        public AbstractMap map;

        // We will now cache VectorSubLayerProperties directly for managing their state.
        private Dictionary<string, VectorSubLayerProperties> _layerPropertiesCache;

        void Start()
        {
            if (map == null)
            {
                Debug.LogError("MapFeatureManager: AbstractMap is not assigned!");
                enabled = false;
                return;
            }

            _layerPropertiesCache = new Dictionary<string, VectorSubLayerProperties>();
            
            // Wait for the map to be initialized before accessing layers.
            map.OnInitialized += InitializeLayerCache;
        }

        private void InitializeLayerCache()
        {
            if (map.VectorData == null)
            {
                Debug.LogError("MapFeatureManager: map.VectorData is null. Cannot initialize layer cache.");
                return;
            }

            _layerPropertiesCache.Clear();

            // Iterate through all feature sublayers exposed by IVectorDataLayer
            foreach (var subLayerProperty in map.VectorData.GetAllFeatureSubLayers())
            {
                // The key should typically be subLayerProperty.coreOptions.sublayerName or layerName.
                // Assuming coreOptions.layerName is meant to be the unique identifier.
                if (!_layerPropertiesCache.ContainsKey(subLayerProperty.coreOptions.layerName))
                {
                    _layerPropertiesCache.Add(subLayerProperty.coreOptions.layerName, subLayerProperty);
                    Debug.Log($"[MapFeatureManager] Cached vector sublayer properties: {subLayerProperty.coreOptions.layerName}");
                }
                else
                {
                    Debug.LogWarning($"MapFeatureManager: Duplicate vector sublayer found with key: {subLayerProperty.coreOptions.layerName}.");
                }
            }
        }

        /// <summary>
        /// Sets the visibility of a map layer.
        /// </summary>
        /// <param name="layerName">The name of the vector layer source (e.g., "building", "road").</param>
        /// <param name="isVisible">True to show the layer, false to hide it.</param>
        public void SetLayerVisibility(string layerName, bool isVisible)
        {
            if (_layerPropertiesCache == null)
            {
                Debug.LogWarning("Layer properties cache not initialized yet. Please wait for the map to initialize.");
                return;
            }

            if (_layerPropertiesCache.TryGetValue(layerName, out VectorSubLayerProperties subLayerProperties))
            {
                if (subLayerProperties.coreOptions.isActive != isVisible)
                {
                    subLayerProperties.coreOptions.isActive = isVisible;
                    // This should trigger the visualizer to update itself.
                    subLayerProperties.coreOptions.HasChanged = true;
                    Debug.Log($"[MapFeatureManager] Set layer '{layerName}' visibility to {isVisible}");
                }
            }
            else
            {
                Debug.LogWarning($"MapFeatureManager: Vector sublayer properties for '{layerName}' not found in cache.");
            }
        }
    }
}