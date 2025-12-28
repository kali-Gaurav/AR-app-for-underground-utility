using UnityEngine;
using System.Collections.Generic;
using System.IO;
using BTP.Interfaces; // Keep for ISurveyPointReader
// Remove BTP.Readers as Flx100SurveyPointReader is now in GeospatialTesting.Readers
using GeospatialTesting.Configuration;
using GeospatialTesting.Devices; // Added for MockFLX100Device
using GeospatialTesting.Readers; // Added for Flx100SurveyPointReader

namespace GeospatialTesting
{
    // A comprehensive struct to hold BIM-related data,
    // including geospatial survey point information.
    // This replaces the previous BimData class.
    public struct BimData
    {
        // Geospatial data (from FLX100 or CSV)
        public UTMSurveyPoint UtmPoint; 

        // BIM-specific properties (from CSV)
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
                   $"Contractor: {ContractorName} ({ContractorEmail}, {ContractorPhone})\n" +
                   $"Geo (UTM): E:{UtmPoint.easting}, N:{UtmPoint.northing}, Alt:{UtmPoint.altitude}, HAcc:{UtmPoint.horizontalAccuracy}, VAcc:{UtmPoint.verticalAccuracy}";
        }
    }

    public class BimDataManager : MonoBehaviour
    {
        public ProjectSettings projectSettings;
        public static BimDataManager Instance { get; private set; }

        private Dictionary<string, BimData> _bimDataDictionary = new Dictionary<string, BimData>();
        private bool _isDataLoaded = false;
        public bool IsDataLoaded => _isDataLoaded;
        private ISurveyPointReader surveyPointReader;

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
                InitializeReader();
                StartCoroutine(LoadSurveyPoints());
            }
        }

        private void InitializeReader()
        {
            if (projectSettings.dataSourceMode == DataSourceMode.Mock)
            {
                string csvPath = Path.Combine(Application.streamingAssetsPath, "combined_bim_schedule.csv");
                surveyPointReader = new CsvSurveyPointReader(csvPath);
            }
            else
            {
                // The FLX100 device should be managed by a dedicated manager.
                // For now, we'll just create a mock device here.
                var flx100Device = new GeospatialTesting.Devices.MockFLX100Device(); // Fixed namespace
                flx100Device.Connect();
                surveyPointReader = new Flx100SurveyPointReader(flx100Device); // Fixed namespace
            }
        }

        private IEnumerator<BimData> LoadSurveyPoints()
        {
            var enumerator = surveyPointReader.ReadPoints();
            while (enumerator.MoveNext())
            {
                var data = enumerator.Current;
                if (!string.IsNullOrEmpty(data.ComponentName)) // Fixed null check for struct
                {
                    if (!_bimDataDictionary.ContainsKey(data.ComponentName))
                    {
                        _bimDataDictionary.Add(data.ComponentName, data);
                    }
                }
                yield return data;
            }
            _isDataLoaded = true;
            Debug.Log("BimDataManager: Survey points loaded successfully.");
        }


        public BimData GetBimData(string componentName)
        {
            _bimDataDictionary.TryGetValue(componentName, out BimData data);
            return data;
        }
    }
}
