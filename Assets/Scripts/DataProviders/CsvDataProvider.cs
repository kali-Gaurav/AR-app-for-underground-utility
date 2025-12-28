using GeospatialTesting.Core.Interfaces;
using GeospatialTesting.Configuration;
using Google.XR.ARCoreExtensions;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using System.Linq; // For Select
using GeospatialTesting.Core.DI; // Added
using ProjNet.CoordinateSystems; // Added
using ProjNet.CoordinateSystems.Transformations; // Added
using GeoAPI.CoordinateSystems; // Added

namespace GeospatialTesting.DataProviders
{
    /// <summary>
    /// Implements IDataProvider for loading survey points from a CSV file.
    /// </summary>
    public class CsvDataProvider : IDataProvider
    {
        private IConfigurationService _configService;
        private GeospatialUIManager _uiManager; // For logging/status updates

        public CsvDataProvider()
        {
            // Resolve dependencies from ServiceLocator
            _configService = ServiceLocator.Resolve<IConfigurationService>();
            _uiManager = ServiceLocator.Resolve<GeospatialUIManager>();

            if (_configService == null || _uiManager == null)
            {
                Debug.LogError("CsvDataProvider: Failed to resolve critical dependencies (IConfigurationService or GeospatialUIManager).");
            }
        }

        public bool LoadPoints(Transform modelToAlign, out List<Transform> modelSurveyPoints, out List<GeoPose> realWorldSurveyPoints)
        {
            modelSurveyPoints = new List<Transform>();
            realWorldSurveyPoints = new List<GeoPose>();
            List<UTMSurveyPoint> providedUtmSurveyPoints = new List<UTMSurveyPoint>();

            if (_configService == null || _uiManager == null)
            {
                _uiManager?.UpdateStatus("CSV Data Provider not initialized correctly. Check logs.", StatusType.Error);
                return false;
            }

            _uiManager.UpdateStatus("Loading survey points from CSV...", StatusType.Processing);

            string filePath = Path.Combine(Application.streamingAssetsPath, _configService.Settings.surveyDataFileName);
            _uiManager.UpdateStatus($"Loading survey points from: {filePath}", StatusType.Info);

            if (!File.Exists(filePath))
            {
                _uiManager.UpdateStatus($"ERROR: Survey data file not found at {filePath}", StatusType.Error);
                return false;
            }

            try
            {
                string[] lines = File.ReadAllLines(filePath); // ReadAllLines for simplicity, could be async
                for (int i = 1; i < lines.Length; i++) // Skip header
                {
                    string line = lines[i];
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    string[] values = line.Split(',');
                    // Expecting at least 4 values (name, easting, northing, altitude)
                    // Optional 2 more values for horizontalAccuracy, verticalAccuracy
                    if (values.Length >= 4)
                    {
                        var point = new UTMSurveyPoint {
                            name = values[0].Trim(),
                            easting = double.Parse(values[1].Trim()),
                            northing = double.Parse(values[2].Trim()),
                            altitude = double.Parse(values[3].Trim()),
                            horizontalAccuracy = (values.Length >= 5 && double.TryParse(values[4].Trim(), out double hAcc)) ? hAcc : -1.0,
                            verticalAccuracy = (values.Length >= 6 && double.TryParse(values[5].Trim(), out double vAcc)) ? vAcc : -1.0
                        };
                        providedUtmSurveyPoints.Add(point);
                    }
                }
                _uiManager.UpdateStatus($"Loaded {providedUtmSurveyPoints.Count} points from CSV.", StatusType.Info);
            }
            catch (Exception e)
            {
                _uiManager.UpdateStatus($"ERROR reading CSV: {e.Message}", StatusType.Error);
                return false;
            }

            if (providedUtmSurveyPoints.Count == 0)
            {
                _uiManager.UpdateStatus("No valid survey points loaded from file.", StatusType.Error);
                return false;
            }

            _uiManager.UpdateStatus($"--- Survey Point Validation ---", StatusType.Processing);
            _uiManager.UpdateStatus($"Loaded {providedUtmSurveyPoints.Count} UTM points from file:", StatusType.Processing);
            foreach(var p in providedUtmSurveyPoints)
            {
                _uiManager.UpdateStatus($"  -> Name: {p.name}, E: {p.easting}, N: {p.northing}, Alt: {p.altitude}, HAcc: {p.horizontalAccuracy}, VAcc: {p.verticalAccuracy}", StatusType.Processing);
            }

            var ctf = new CoordinateTransformationFactory();
            var wgs84 = GeographicCoordinateSystem.WGS84;
            
            foreach (var utmPoint in providedUtmSurveyPoints)
            {
                Transform modelPointTransform = FindDeepChild(modelToAlign, utmPoint.name);
                if (modelPointTransform != null)
                {
                    modelSurveyPoints.Add(modelPointTransform);

                    // Perform UTM to WGS84 conversion here
                    var utm = ProjectedCoordinateSystem.WGS84_UTM(_configService.Settings.utmZone, true);
                    var transform = ctf.CreateFromCoordinateSystems(utm, wgs84);

                    double[] fromPoint = { utmPoint.easting, utmPoint.northing, utmPoint.altitude };
                    double[] toPoint = transform.MathTransform.Transform(fromPoint);

                    realWorldSurveyPoints.Add(new GeoPose
                    {
                        latitude = toPoint[1],
                        longitude = toPoint[0],
                        altitude = toPoint[2] // Offsets applied by AlignController
                    });
                }
            }

            _uiManager.UpdateStatus($"Matched {modelSurveyPoints.Count} survey points in the model:", StatusType.Processing);
            foreach(var t in modelSurveyPoints)
            {
                _uiManager.UpdateStatus($"  -> Name: {t.name}, LocalPos: {t.localPosition}", StatusType.Processing);
            }
            _uiManager.UpdateStatus($"-----------------------------", StatusType.Processing);

            if (modelSurveyPoints.Count < realWorldSurveyPoints.Count)
            {
                _uiManager.UpdateStatus($"Warning: Found {realWorldSurveyPoints.Count} points in CSV, but only matched {modelSurveyPoints.Count} in the model.", StatusType.Warning);
            }

            return modelSurveyPoints.Count >= 3;
        }

        // Helper to find a child transform by name, searching recursively
        private Transform FindDeepChild(Transform aParent, string aName)
        {
            Queue<Transform> queue = new Queue<Transform>();
            queue.Enqueue(aParent);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                if (c.name == aName)
                    return c;
                foreach (Transform t in c)
                    queue.Enqueue(t);
            }
            return null;
        }
    }
}