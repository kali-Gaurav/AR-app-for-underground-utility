// Assets/Scripts/Data/LogMessage.cs
using System;

namespace BTP.Data
{
    public enum LogType
    {
        Info,
        Warning,
        Error
    }

    [Serializable]
    public class LogMessage
    {
        public DateTime timestamp;
        public LogType logType;
        public string message;
    }
}
