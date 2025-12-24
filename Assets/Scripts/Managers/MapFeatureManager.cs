// In file: Assets/Scripts/Managers/MapFeatureManager.cs
using UnityEngine;
using Mapbox.Unity.Map;
using System.Collections.Generic;
using System.Linq;

namespace BTP.Managers
{
    /// <summary>
    /// Manages the visibility and properties of different vector data layers on the map.
    /// </summary>
    public class MapFeatureManager : MonoBehaviour
    {
        [Tooltip("The main map object in the scene.")]
        public AbstractMap map;

        // We can cache the visualizers for performance.
        private Dictionary<string, VectorLayerVisualizer> _layerVisualizers;

        void Start()
        {
            if (map == null)
            {
                Debug.LogError("MapFeatureManager: AbstractMap is not assigned!");
                enabled = false;
                return;
            }

            _layerVisualizers = new Dictionary<string, VectorLayerVisualizer>();
            
            // Wait for the map to be initialized before accessing layers.
            map.OnInitialized += InitializeLayerCache;
        }

        private void InitializeLayerCache()
        {
            // The AbstractMap's visualizers are of type LayerVisualizerBase, so we need to find the VectorLayerVisualizers.
            var vectorVisualizers = map.MapVisualizer.LayerVisualizers.OfType<VectorLayerVisualizer>();

            foreach (var visualizer in vectorVisualizers)
            {
                // The key for the visualizer is the name of the vector layer source.
                if (!_layerVisualizers.ContainsKey(visualizer.Key))
                {
                    _layerVisualizers.Add(visualizer.Key, visualizer);
                    Debug.Log($"[MapFeatureManager] Cached layer: {visualizer.Key}");
                }
            }
        }

        /// <summary>
        /// Sets the visibility of a map layer.
        /// </summary>
        /// <param name="layerName">The name of the vector layer source (e.g., "mapbox.mapbox-streets-v8").</param>
        /// <param name="isVisible">True to show the layer, false to hide it.</param>
        public void SetLayerVisibility(string layerName, bool isVisible)
        {
            if (_layerVisualizers == null)
            {
                Debug.LogWarning("Layer cache not initialized yet. Please wait for the map to initialize.");
                return;
            }

            if (_layerVisualizers.TryGetValue(layerName, out VectorLayerVisualizer visualizer))
            {
                if (visualizer.SubLayerProperties.coreOptions.isActive != isVisible)
                {
                    visualizer.SubLayerProperties.coreOptions.isActive = isVisible;
                    // This should trigger the visualizer to update itself.
                    visualizer.SubLayerProperties.coreOptions.HasChanged = true;
                    Debug.Log($"[MapFeatureManager] Set layer '{layerName}' visibility to {isVisible}");
                }
            }
            else
            {
                Debug.LogWarning($"MapFeatureManager: Layer '{layerName}' not found.");
            }
        }
    }
}
