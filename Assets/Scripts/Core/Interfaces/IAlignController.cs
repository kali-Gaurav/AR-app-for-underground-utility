using System.Collections.Generic;
using UnityEngine;
using GeospatialTesting.Core;

namespace GeospatialTesting.Core.Interfaces
{
    public interface IAlignController
    {
        Transform modelToAlign { get; set; }
        List<UTMSurveyPoint> ProvidedUtmSurveyPoints { get; set; }
        GeoPose InitialDeviceGeoPose { get; }
        void OnAlignButtonPressed();
        void OnGoBackButtonPressed();
        void OnResetButtonPressed();
        void OnDropButtonPressed();
        void EndAlignmentProcess(GameState nextState);
    }
}