// In file: Assets/Scripts/UI/MapUIManager.cs
using UnityEngine;
using BTP.Managers;

namespace BTP.UI
{
    /// <summary>
    /// Handles UI events for controlling map features.
    /// </summary>
    public class MapUIManager : MonoBehaviour
    {
        [Header("Manager References")]
        public MapFeatureManager mapFeatureManager;

        private void Start()
        {
            if (mapFeatureManager == null)
            {
                Debug.LogWarning("MapUIManager: MapFeatureManager is not assigned. Trying to find it in the scene.");
                mapFeatureManager = FindFirstObjectByType<MapFeatureManager>();
                if (mapFeatureManager == null)
                {
                    Debug.LogError("MapUIManager: Could not find MapFeatureManager in the scene. Feature filtering will not work.");
                    enabled = false;
                }
            }
        }

        // These methods are intended to be hooked up to UI Toggle components.
        // The layer names (e.g., "water", "road") are dependent on the specific tileset being used.
        // These are examples based on the Mapbox Streets v8 tileset.

        /// <summary>
        /// Toggles the visibility of the 'water' layer.
        /// The layer name might be different depending on your Mapbox tileset.
        /// </summary>
        public void ToggleWaterLayer(bool isVisible)
        {
            mapFeatureManager?.SetLayerVisibility("water", isVisible);
        }

        /// <summary>
        /// Toggles the visibility of the 'road' layer.
        /// The layer name might be different depending on your Mapbox tileset.
        /// </summary>
        public void ToggleRoadLayer(bool isVisible)
        {
            mapFeatureManager?.SetLayerVisibility("road", isVisible);
        }
        
        /// <summary>
        /// Toggles the visibility of the 'building' layer.
        /// The layer name might be different depending on your Mapbox tileset.
        /// </summary>
        public void ToggleBuildingLayer(bool isVisible)
        {
            mapFeatureManager?.SetLayerVisibility("building", isVisible);
        }
    }
}
