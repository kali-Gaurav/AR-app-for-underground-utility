using UnityEngine;

namespace GeospatialTesting
{
    public class ObjectInteractionManager : MonoBehaviour
    {
        public Camera arCamera;
        private bool _hasAddedColliders = false;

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
            
            // Wait for the BIM data to be loaded
            if (BimDataManager.Instance == null || !BimDataManager.Instance.IsDataLoaded)
            {
                return;
            }

            // Ensure the model has colliders before doing raycasts
            EnsureCollidersOnActiveModel();

            // Check for tap
            if (Input.GetMouseButtonDown(0)) // Using MouseButtonDown for editor testing, works for touch too
            {
                HandleTap(Input.mousePosition);
            }
        }

        private void HandleTap(Vector2 screenPosition)
        {
            Ray ray = arCamera.ScreenPointToRay(screenPosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                // We hit something, check if it has BIM data
                BimData data = BimDataManager.Instance.GetBimData(hit.collider.gameObject.name);

                if (data != null)
                {
                    // Found data, display it using the UI Manager
                    if (GeospatialUIManager.Instance != null)
                    {
                        GeospatialUIManager.Instance.UpdateObjectInfo(data.ComponentName, data.ToString());
                    }
                }
                else
                {
                    // Optional: Clear info if we tap on something without data
                    if (GeospatialUIManager.Instance != null)
                    {
                        GeospatialUIManager.Instance.ClearObjectInfo();
                    }
                }
            }
        }

        private void EnsureCollidersOnActiveModel()
        {
            // This is a simple approach. A more robust solution would listen to model change events.
            if (_hasAddedColliders) return;

            var testManager = FindAnyObjectByType<GeospatialTestManager>();
            if (testManager != null && testManager.gameObject.activeInHierarchy)
            {
                // This is a bit of a hack, as we don't have direct access to the placed models.
                // We find all root GameObjects and hope our model is one of them.
                // A better implementation would have GeospatialTestManager expose its models.
                var rootObjects = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
                foreach (var go in rootObjects)
                {
                    // A simple heuristic to identify the model root
                    if (go.name.Contains("Clone"))
                    {
                        AddCollidersRecursive(go.transform);
                    }
                }
                _hasAddedColliders = true; // Avoid doing this every frame
            }
        }

        private void AddCollidersRecursive(Transform parent)
        {
            // If the object has a MeshFilter but no Collider, add a MeshCollider
            if (parent.GetComponent<MeshFilter>() != null && parent.GetComponent<Collider>() == null)
            {
                parent.gameObject.AddComponent<MeshCollider>();
            }

            // Recurse into children
            foreach (Transform child in parent)
            {
                AddCollidersRecursive(child);
            }
        }
    }
}
