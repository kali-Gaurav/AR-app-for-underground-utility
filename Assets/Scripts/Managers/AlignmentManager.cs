// Assets/Scripts/Managers/AlignmentManager.cs
using System.Collections.Generic;
using System.IO;
using BTP.Data;
using UnityEngine;

namespace BTP.Managers
{
    public class AlignmentManager : MonoBehaviour
    {
        public static AlignmentManager Instance { get; private set; }
        private const string ProfilesFolderName = "AlignmentProfiles";
        private string profilesFolderPath;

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
                string json = File.ReadAllText(filePath);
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
    }
}
