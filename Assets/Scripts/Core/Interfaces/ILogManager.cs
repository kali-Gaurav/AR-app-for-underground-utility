using BTP.Data;

namespace GeospatialTesting.Core.Interfaces
{
    public interface ILogManager
    {
        void Log(string message, LogType logType = LogType.Info);
    }
}
