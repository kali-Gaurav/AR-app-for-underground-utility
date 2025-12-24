// In file: Assets/Scripts/Data/SurveyPointConfig.cs
using UnityEngine;
using System.Collections.Generic;

namespace BTP.Data
{
    [System.Serializable]
    public struct SurveyPoint
    {
        public string PointName;
        public Vector3 DigitalPoint; // The coordinate in the model's local space
    }

    [CreateAssetMenu(fileName = "SurveyPointConfig", menuName = "BTP/Survey Point Config")]
    public class SurveyPointConfig : ScriptableObject
    {
        public List<SurveyPoint> SurveyPoints = new List<SurveyPoint>();
    }
}