using UnityEngine;
using System.Collections.Generic;
using System.IO;
using UnityEngine.Networking;
using System.Collections;

namespace GeospatialTesting
{
    // A simple class to hold the data for one row of the CSV.
    public class BimData
    {
        public string ComponentName;
        public string Category;
        public string Type;
        public string Level;
        public string Family;
        public string Width;
        public string Depth;
        public string OrderedDate;
        public string DeliveryDate;
        public string ContractorName;
        public string ContractorEmail;
        public string ContractorPhone;

        public override string ToString()
        {
            return $"Component: {ComponentName}\n" +
                   $"Category: {Category}\n" +
                   $"Type: {Type}\n" +
                   $"Level: {Level}\n" +
                   $"Family: {Family}\n" +
                   $"Width: {Width}mm, Depth: {Depth}mm\n" +
                   $"Ordered: {OrderedDate}, Delivery: {DeliveryDate}\n" +
                   $"Contractor: {ContractorName} ({ContractorEmail}, {ContractorPhone})";
        }
    }

    public class BimDataManager : MonoBehaviour
    {
        public static BimDataManager Instance { get; private set; }

        private Dictionary<string, BimData> _bimDataDictionary = new Dictionary<string, BimData>();
        private bool _isDataLoaded = false;
        public bool IsDataLoaded => _isDataLoaded;

        private void Awake()
        {
            // Singleton pattern
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
            }
            else
            {
                Instance = this;
                DontDestroyOnLoad(gameObject); // Persist across scenes
                StartCoroutine(LoadCsvData());
            }
        }

        private IEnumerator LoadCsvData()
        {
            string csvPath = Path.Combine(Application.streamingAssetsPath, "combined_bim_schedule.csv");
            
            string csvText;

            // StreamingAssets require UnityWebRequest for Android/WebGL, but direct path for Editor/PC
            #if UNITY_ANDROID || UNITY_WEBGL
            UnityWebRequest www = UnityWebRequest.Get(csvPath);
            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"BimDataManager: Failed to load CSV from {csvPath}. Error: {www.error}");
                yield break;
            }
            csvText = www.downloadHandler.text;
            #else
            if (!File.Exists(csvPath))
            {
                Debug.LogError($"BimDataManager: CSV file not found at {csvPath}");
                yield break;
            }
            csvText = File.ReadAllText(csvPath);
            #endif

            ParseCsv(csvText);
            _isDataLoaded = true;
            Debug.Log("BimDataManager: CSV data loaded and parsed successfully.");
        }

        private void ParseCsv(string csvText)
        {
            _bimDataDictionary.Clear();
            string[] lines = csvText.Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);

            if (lines.Length <= 1)
            {
                Debug.LogWarning("BimDataManager: CSV file is empty or has only a header.");
                return;
            }

            // Skip header line (index 0)
            for (int i = 1; i < lines.Length; i++)
            {
                try
                {
                    string[] values = lines[i].Split(',');
                    if (values.Length < 12)
                    {
                        Debug.LogWarning($"BimDataManager: Skipping malformed CSV line {i + 1}. Expected 12 values, found {values.Length}.");
                        continue; 
                    }

                    BimData data = new BimData
                    {
                        ComponentName = values[0].Trim(),
                        Category = values[1].Trim(),
                        Type = values[2].Trim(),
                        Level = values[3].Trim(),
                        Family = values[4].Trim(),
                        Width = values[5].Trim(),
                        Depth = values[6].Trim(),
                        OrderedDate = values[7].Trim(),
                        DeliveryDate = values[8].Trim(),
                        ContractorName = values[9].Trim(),
                        ContractorEmail = values[10].Trim(),
                        ContractorPhone = values[11].Trim()
                    };

                    if (!string.IsNullOrEmpty(data.ComponentName) && !_bimDataDictionary.ContainsKey(data.ComponentName))
                    {
                        _bimDataDictionary.Add(data.ComponentName, data);
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"BimDataManager: Failed to parse line {i + 1} of CSV. Error: {ex.Message}");
                }
            }
        }

        public BimData GetBimData(string componentName)
        {
            _bimDataDictionary.TryGetValue(componentName, out BimData data);
            return data;
        }
    }
}