// Assets/Scripts/Readers/CsvSurveyPointReader.cs
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using BTP.Interfaces;
using GeospatialTesting;

namespace GeospatialTesting.Readers
{
    // Minimal CSV reader for combined_bim_schedule.csv
    // Expects a header row containing column names used below.
    public class CsvSurveyPointReader : ISurveyPointReader
    {
        private readonly string _path;

        public CsvSurveyPointReader(string path)
        {
            _path = path;
        }

        public IEnumerator<BimData> ReadPoints()
        {
            if (!File.Exists(_path))
            {
                Debug.LogWarning($"CsvSurveyPointReader: file not found {_path}");
                yield break;
            }

            using (var sr = new StreamReader(_path))
            {
                string headerLine = sr.ReadLine();
                if (string.IsNullOrEmpty(headerLine))
                    yield break;

                var headers = headerLine.Split(',');

                int idx(string name) => Array.IndexOf(headers, name);

                int iComp = idx("ComponentName");
                int iCategory = idx("Category");
                int iType = idx("Type");
                int iLevel = idx("Level");
                int iFamily = idx("Family");
                int iWidth = idx("Width");
                int iDepth = idx("Depth");
                int iOrdered = idx("OrderedDate");
                int iDelivery = idx("DeliveryDate");
                int iContractor = idx("ContractorName");
                int iContractorEmail = idx("ContractorEmail");
                int iContractorPhone = idx("ContractorPhone");
                int iEasting = idx("Easting");
                int iNorthing = idx("Northing");
                int iAltitude = idx("Altitude");
                int iHAcc = idx("HorizontalAccuracy");
                int iVAcc = idx("VerticalAccuracy");

                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    var cols = line.Split(',');

                    var data = new BimData
                    {
                        ComponentName = Safe(cols, iComp),
                        Category = Safe(cols, iCategory),
                        Type = Safe(cols, iType),
                        Level = Safe(cols, iLevel),
                        Family = Safe(cols, iFamily),
                        Width = Safe(cols, iWidth),
                        Depth = Safe(cols, iDepth),
                        OrderedDate = Safe(cols, iOrdered),
                        DeliveryDate = Safe(cols, iDelivery),
                        ContractorName = Safe(cols, iContractor),
                        ContractorEmail = Safe(cols, iContractorEmail),
                        ContractorPhone = Safe(cols, iContractorPhone),
                        UtmPoint = ParseUtm(cols, iEasting, iNorthing, iAltitude, iHAcc, iVAcc)
                    };

                    yield return data;
                }
            }
        }

        private static string Safe(string[] cols, int idx)
        {
            return (idx >= 0 && idx < cols.Length) ? cols[idx].Trim() : string.Empty;
        }

        private static UTMSurveyPoint ParseUtm(string[] cols, int ie, int in_, int ia, int ih, int iv)
        {
            // UTMSurveyPoint is expected to be defined elsewhere in the project.
            // We populate available numeric fields when present; otherwise use defaults.
            var p = default(UTMSurveyPoint);

            double d;
            if (ie >= 0 && ie < cols.Length && double.TryParse(cols[ie], out d)) p.easting = d;
            if (in_ >= 0 && in_ < cols.Length && double.TryParse(cols[in_], out d)) p.northing = d;
            if (ia >= 0 && ia < cols.Length && double.TryParse(cols[ia], out d)) p.altitude = d;
            if (ih >= 0 && ih < cols.Length && double.TryParse(cols[ih], out d)) p.horizontalAccuracy = d;
            if (iv >= 0 && iv < cols.Length && double.TryParse(cols[iv], out d)) p.verticalAccuracy = d;

            return p;
        }
    }
}
