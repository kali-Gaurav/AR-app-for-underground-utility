using UnityEngine;
using GeospatialTesting.Core;

namespace GeospatialTesting.Core.Interfaces
{
    public interface IAlignmentUI
    {
        void UpdateStatus(string message, StatusType type);
        void EndAlignmentProcess(GameState state);
        void SetAnchorColor(int anchorIndex, Color color);
    }
}
