// Assets/Scripts/Interfaces/IFLX100Device.cs
namespace BTP.Interfaces
{
    public interface IFLX100Device
    {
        void Connect();
        void Disconnect();
        string ReadData();
        bool IsConnected { get; }
    }
}
