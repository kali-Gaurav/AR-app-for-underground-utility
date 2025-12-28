using UnityEngine;

namespace GeospatialTesting
{
    public class BimInfoUI : MonoBehaviour
    {
        public static BimInfoUI Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Show(string title, string details)
        {
            Debug.Log($"[BimInfoUI] {title}: {details}");
        }

        public void ShowInfo(string componentId)
        {
            Debug.Log($"[BimInfoUI] Show info for: {componentId}");
        }

        public void HideInfo()
        {
            Debug.Log("[BimInfoUI] Hide info");
        }
    }
}