// In file: Assets/Scripts/Managers/AlignmentManager.cs
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BTP.Data;
using GeospatialTesting;

namespace BTP.Managers
{
    public class AlignmentManager : MonoBehaviour
    {
        public static AlignmentManager Instance { get; private set; }
        
        [Header("Configuration")]
        public SurveyPointConfig surveyConfig;

        [Header("Scene References")]
        [Tooltip("The parent GameObject of your 3D building model.")]
        public GameObject modelToAlign;

        [Header("RANSAC Parameters")]
        [Tooltip("Number of iterations for the RANSAC algorithm.")]
        public int ransacIterations = 50;
        [Tooltip("The maximum distance for a point to be considered an inlier.")]
        public float ransacDistanceThreshold = 0.5f; // Half a meter
        
        private List<Vector3> _capturedRealPoints = new List<Vector3>();
        private List<string> _capturedPointNames = new List<string>(); // To match points
        private GNSSData _lastReceivedData;
        private bool _hasNewData = false;
        
        private const string ProfilesFolderName = "AlignmentProfiles";
        private string profilesFolderPath;

        public enum AlignmentState { ReadyToCapture, Aligned }
        public AlignmentState CurrentState { get; private set; } = AlignmentState.ReadyToCapture;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
            }
            else
            {
                Instance = this;
                profilesFolderPath = Path.Combine(Application.persistentDataPath, ProfilesFolderName);
                if (!Directory.Exists(profilesFolderPath))
                {
                    Directory.CreateDirectory(profilesFolderPath);
                }
                DontDestroyOnLoad(gameObject);
            }
        }
        
        private void OnEnable()
        {
            FLX100Manager.OnGNSSDataReceived += HandleGNSSData;
        }

        private void OnDisable()
        {
            FLX100Manager.OnGNSSDataReceived -= HandleGNSSData;
        }

        private void HandleGNSSData(GNSSData data)
        {
            _lastReceivedData = data;
            _hasNewData = true;
        }

        /// <summary>
        /// Captures a real-world point and its corresponding digital survey point name.
        /// </summary>
        public string CapturePoint(string surveyPointName)
        {
            if (CurrentState == AlignmentState.Aligned) return "Already aligned. Reset to capture new points.";

            if (!_hasNewData || !_lastReceivedData.IsValid || _lastReceivedData.Status != "RTK Fixed")
            {
                return $"No valid 'RTK Fixed' data! Status: {(_lastReceivedData.IsValid ? _lastReceivedData.Status : "N/A")}";
            }

            // Check if the survey point name is valid
            if (surveyConfig.SurveyPoints.All(p => p.PointName != surveyPointName))
            {
                return $"Error: Survey Point '{surveyPointName}' not found in configuration.";
            }
            // Check if we already captured this point
            if (_capturedPointNames.Contains(surveyPointName))
            {
                int index = _capturedPointNames.IndexOf(surveyPointName);
                _capturedPointNames.RemoveAt(index);
                _capturedRealPoints.RemoveAt(index);
                return $"Warning: Point '{surveyPointName}' already captured. Overwriting."; // Return after overwrite
            }

            Vector3 capturedPoint = new Vector3(
                (float)_lastReceivedData.Easting,
                (float)_lastReceivedData.Elevation,
                (float)_lastReceivedData.Northing
            );
            _capturedRealPoints.Add(capturedPoint);
            _capturedPointNames.Add(surveyPointName);
            _hasNewData = false;
            
            return $"Captured Point '{surveyPointName}' ({_capturedRealPoints.Count} total)";
        }

        /// <summary>
        /// Performs alignment using the captured points. Uses RANSAC if more than 3 points are available.
        /// </summary>
        public void PerformAlignment()
        {
            if (_capturedRealPoints.Count < 3)
            {
                Debug.LogError("Alignment requires at least 3 captured points!");
                return;
            }

            // Create matched lists of digital and real points
            List<Vector3> digitalPoints = new List<Vector3>();
            foreach (string pointName in _capturedPointNames)
            {
                digitalPoints.Add(surveyConfig.SurveyPoints.First(p => p.PointName == pointName).DigitalPoint);
            }
            
            // --- Core Alignment Math ---
            Matrix4x4 transformationMatrix;
            
            // Use RANSAC to get the best fit
            transformationMatrix = Ransac.FindBestTransform(
                digitalPoints, 
                _capturedRealPoints, 
                ransacIterations, 
                ransacDistanceThreshold,
                out List<Vector3> inliers
            );

            if (transformationMatrix == Matrix4x4.identity)
            {
                Debug.LogError("Alignment failed: RANSAC could not find a valid transformation.");
                return;
            }

            // Apply this transformation to our model's parent GameObject
            Vector3 position = transformationMatrix.GetColumn(3);
            Quaternion rotation = transformationMatrix.rotation;

            modelToAlign.transform.position = position;
            modelToAlign.transform.rotation = rotation;
            
            CurrentState = AlignmentState.Aligned;
            Debug.Log($"[AlignmentManager] Model aligned with {inliers.Count}/{_capturedRealPoints.Count} inliers!");
        }

        /// <summary>
        /// Resets the alignment state and clears all captured points.
        /// </summary>
        public void ResetAlignment()
        {
            _capturedRealPoints.Clear();
            _capturedPointNames.Clear();
            CurrentState = AlignmentState.ReadyToCapture;
            Debug.Log("[AlignmentManager] Alignment reset. Ready to capture new points.");
        }


        #region Profile Management
        public void SaveProfile(AlignmentProfile profile)
        {
            string json = JsonUtility.ToJson(profile);
            string filePath = Path.Combine(profilesFolderPath, $"{profile.profileName}.json");
            File.WriteAllText(filePath, json);
            Debug.Log($"Saved alignment profile to {filePath}");
        }

        public AlignmentProfile LoadProfile(string profileName)
        {
            string filePath = Path.Combine(profilesFolderPath, $"{profileName}.json");
            if (File.Exists(filePath))
            {
                string json = File.ReadAllText(filePath); // Fixed
                AlignmentProfile profile = JsonUtility.FromJson<AlignmentProfile>(json);
                Debug.Log($"Loaded alignment profile from {filePath}");
                return profile;
            }
            else
            {
                Debug.LogError($"Alignment profile not found at {filePath}");
                return null;
            }
        }

        public List<string> GetProfileNames()
        {
            List<string> profileNames = new List<string>();
            DirectoryInfo directoryInfo = new DirectoryInfo(profilesFolderPath);
            FileInfo[] files = directoryInfo.GetFiles("*.json");
            foreach (FileInfo file in files)
            {
                profileNames.Add(Path.GetFileNameWithoutExtension(file.Name));
            }
            return profileNames;
        }
        #endregion
    }
}
