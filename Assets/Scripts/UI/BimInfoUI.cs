// Assets/Scripts/UI/BimInfoUI.cs
using UnityEngine;
using TMPro;
using GeospatialTesting;

namespace BTP.UI
{
    public class BimInfoUI : MonoBehaviour
    {
        public static BimInfoUI Instance { get; private set; }

        public GameObject infoPanel;
        public TextMeshProUGUI componentNameText;
        public TextMeshProUGUI categoryText;
        public TextMeshProUGUI typeText;
        public TextMeshProUGUI levelText;
        public TextMeshProUGUI familyText;
        public TextMeshProUGUI dimensionsText;
        public TextMeshProUGUI datesText;
        public TextMeshProUGUI contractorText;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
            }
            else
            {
                Instance = this;
            }
            infoPanel.SetActive(false); // Start with the panel hidden
        }

        public void ShowInfo(string componentName)
        {
            BimData data = BimDataManager.Instance?.GetBimData(componentName);
            if (data == null)
            {
                // Optionally show a "No data found" message
                componentNameText.text = componentName;
                categoryText.text = "No additional data available.";
                typeText.text = "";
                levelText.text = "";
                familyText.text = "";
                dimensionsText.text = "";
                datesText.text = "";
                contractorText.text = "";
            }
            else
            {
                componentNameText.text = data.ComponentName;
                categoryText.text = $"Category: {data.Category}";
                typeText.text = $"Type: {data.Type}";
                levelText.text = $"Level: {data.Level}";
                familyText.text = $"Family: {data.Family}";
                dimensionsText.text = $"Dimensions: {data.Width}mm x {data.Depth}mm";
                datesText.text = $"Ordered: {data.OrderedDate} | Delivery: {data.DeliveryDate}";
                contractorText.text = $"Contactor: {data.ContractorName} ({data.ContractorEmail})";
            }
            
            infoPanel.SetActive(true);
        }

        public void HideInfo()
        {
            infoPanel.SetActive(false);
        }
    }
}
