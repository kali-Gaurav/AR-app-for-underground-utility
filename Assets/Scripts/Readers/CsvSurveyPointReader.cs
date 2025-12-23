// Assets/Scripts/Readers/CsvSurveyPointReader.cs
using System.Collections.Generic;
using System.IO;
using BTP.Interfaces;
using GeospatialTesting;
using UnityEngine;

namespace BTP.Readers
{
    public class CsvSurveyPointReader : ISurveyPointReader
    {
        private readonly string csvPath;

        public CsvSurveyPointReader(string csvPath)
        {
            this.csvPath = csvPath;
        }

        public IEnumerator<BimData> ReadPoints()
        {
            if (!File.Exists(csvPath))
            {
                Debug.LogError($"CSV file not found at {csvPath}");
                yield break;
            }

            string[] lines = File.ReadAllLines(csvPath);

            for (int i = 1; i < lines.Length; i++)
            {
                try
                {
                    string[] values = lines[i].Split(',');
                    if (values.Length < 12)
                    {
                        Debug.LogWarning($"Skipping malformed CSV line {i + 1}. Expected 12 values, found {values.Length}.");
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
                    yield return data;
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"Failed to parse line {i + 1} of CSV. Error: {ex.Message}");
                }
            }
        }
    }
}
