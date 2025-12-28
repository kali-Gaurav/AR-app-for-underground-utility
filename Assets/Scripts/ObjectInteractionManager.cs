using UnityEngine;
using UnityEngine.InputSystem; // Added for new Input System

namespace GeospatialTesting
{
    public class ObjectInteractionManager : MonoBehaviour
    {
        public Camera arCamera;

        void Update()
        {
            if (arCamera == null)
            {
                arCamera = Camera.main;
                if (arCamera == null)
                {
                    Debug.LogWarning("ObjectInteractionManager: AR Camera not found.");
                    return;
                }
            }
            
            // Wait for the BIM data to be loaded before processing taps
            if (BimDataManager.Instance == null || !BimDataManager.Instance.IsDataLoaded)
            {
                return;
            }

            // Check for tap using the new Input System
            if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame) // Updated input detection
            {
                HandleTap(Pointer.current.position.ReadValue()); // Updated position retrieval
            }
        }

        private void HandleTap(Vector2 screenPosition)
        {
            Ray ray = arCamera.ScreenPointToRay(screenPosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                // Check if the object we hit has a BimComponent
                BimComponent bimComponent = hit.collider.GetComponent<BimComponent>();

                if (bimComponent != null && !string.IsNullOrEmpty(bimComponent.componentID))
                {
                    // Use the ID from the component to get the data
                    BimData data = BimDataManager.Instance.GetBimData(bimComponent.componentID);

                    if (!string.IsNullOrEmpty(data.ComponentName)) // Correct check for struct
                    {
                        // Found data, display it
                        if (GeospatialUIManager.Instance != null)
                        {
                            GeospatialUIManager.Instance.UpdateObjectInfo(data.ComponentName, data.ToString());
                        }
                    }
                    else
                    {
                        // A BimComponent was found, but its ID is not in the database.
                        Debug.LogWarning($"Tapped on BIM object '{bimComponent.componentID}' but no data was found in BimDataManager.", hit.collider.gameObject);
                        if (GeospatialUIManager.Instance != null)
                        {
                            GeospatialUIManager.Instance.UpdateObjectInfo(bimComponent.componentID, "No data available in CSV for this component.");
                        }
                    }
                }
                else
                {
                    // If we tap on something that is not a BIM component (e.g., the floor), clear the info.
                    if (GeospatialUIManager.Instance != null)
                    {
                        GeospatialUIManager.Instance.ClearObjectInfo();
                    }
                }
            }
        }
    }
}
