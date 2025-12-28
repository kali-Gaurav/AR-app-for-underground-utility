using UnityEngine;
using GeospatialTesting;
using BTP.UI; // Add this if BimInfoUI is in the same namespace, or use the correct namespace

namespace GeospatialTesting
{
    /// <summary>
    /// This component marks a GameObject as an interactive BIM object.
    /// It holds the unique ID that links this object to its data in the BimDataManager.
    /// It also ensures that the object has a collider so it can be tapped.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BimComponent : MonoBehaviour
    {
        [Tooltip("The unique ID for this component. This must match the 'ComponentName' in the CSV file.")]
        public string componentID;


        [SerializeField] private BimInfoUI bimInfoUI; // assign in inspector

        private void Awake()
        {
            // This component is now responsible for ensuring it's interactive.
            // If the user hasn't added a collider manually, we add one.
            // Note: This requires the GameObject to have a MeshFilter to work correctly.
            if (GetComponent<Collider>() == null)
            {
                if (GetComponent<MeshFilter>() != null)
                {
                    gameObject.AddComponent<MeshCollider>();
                    Debug.Log($"BimComponent: No collider found on '{{gameObject.name}}'. Added a MeshCollider automatically.", this);
                }
                else
                {
                    Debug.LogWarning($"BimComponent: Could not add a MeshCollider to '{{gameObject.name}}' because no MeshFilter was found.", this);
                }
            }

            // If componentID is not set, try to infer it from the GameObject's name
            if (string.IsNullOrEmpty(componentID))
            {
                componentID = gameObject.name;
                Debug.Log($"BimComponent: Auto-filled componentID for '{{gameObject.name}}' with its GameObject name.", this);
            }
        }

        private void ShowInfo(string title, string details)
        {
            if (bimInfoUI != null)
                bimInfoUI.Show(title, details);
            else
                Debug.LogWarning("BimInfoUI not assigned");
        }

        /// <summary>
        /// Retrieves and displays the BIM information for this component.
        /// </summary>
        public void ShowBimInformation()
        {
            if (BimDataManager.Instance == null)
            {
                Debug.LogError("BimComponent: BimDataManager instance is not available.", this);
                return;
            }

            if (!BimDataManager.Instance.IsDataLoaded)
            {
                Debug.LogWarning("BimComponent: BIM data not yet loaded. Please wait.", this);
                return;
            }

            BimData data = BimDataManager.Instance.GetBimData(componentID);

            if (!string.IsNullOrEmpty(data.ComponentName)) // Correct check for struct
            {
                Debug.Log($"BIM Information for {gameObject.name} (ID: {componentID}):\n{data.ToString()}", this);
                // Optionally display this in a UI, e.g., using BimInfoUI.Instance.ShowInfo(componentID);
                BimInfoUI.Instance?.ShowInfo(componentID); // Call the UI to display info
            }
            else
            {
                Debug.LogWarning($"BimComponent: No BIM data found for ID: {componentID} in the CSV.", this);
                BimInfoUI.Instance?.HideInfo(); // Hide info panel if no data
            }
        }

        /*
        private void OnMouseDown()
        {
            ShowBimInformation();
        }
        */
    }
}