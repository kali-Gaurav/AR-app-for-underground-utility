// Assets/Scripts/Managers/LogManager.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BTP.Data;
using UnityEngine;

namespace BTP.Managers
{
    public class LogManager : MonoBehaviour
    {
        public static LogManager Instance { get; private set; }
        private readonly List<LogMessage> logs = new List<LogMessage>();
        private const string LogFolderName = "Logs";
        private string logFolderPath;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
            }
            else
            {
                Instance = this;
                logFolderPath = Path.Combine(Application.persistentDataPath, LogFolderName);
                if (!Directory.Exists(logFolderPath))
                {
                    Directory.CreateDirectory(logFolderPath);
                }
                DontDestroyOnLoad(gameObject);
            }
        }

        public void Log(string message, BTP.Data.LogType logType = BTP.Data.LogType.Info)
        {
            LogMessage logMessage = new LogMessage
            {
                timestamp = DateTime.Now,
                logType = logType,
                message = message
            };
            logs.Add(logMessage);
            Debug.Log($"[{logType}] {message}");
        }

        public List<LogMessage> GetLogs(BTP.Data.LogType? filter = null)
        {
            if (filter == null)
            {
                return new List<LogMessage>(logs);
            }
            return logs.Where(l => l.logType == filter).ToList();
        }

        public void ExportLogs()
        {
            string fileName = $"log_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt";
            string filePath = Path.Combine(logFolderPath, fileName);

            using (StreamWriter writer = new StreamWriter(filePath))
            {
                foreach (LogMessage log in logs)
                {
                    writer.WriteLine($"[{log.timestamp:HH:mm:ss}] [{log.logType}] {log.message}");
                }
            }
            Debug.Log($"Exported logs to {filePath}");
        }
    }
}
