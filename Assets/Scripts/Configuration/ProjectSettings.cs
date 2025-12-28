using UnityEngine;

namespace GeospatialTesting.Configuration
{
    public enum DataSourceMode
    {
        Mock,
        Live
    }

    [CreateAssetMenu(fileName = "ProjectSettings", menuName = "GeospatialTesting/Project Settings")]
    public class ProjectSettings : ScriptableObject
    {
        public string surveyDataFileName = "SurveyPoints.csv";
        public int utmZone = 32;
        public bool enableIterativeRefinement = true;
        public float refinementErrorThreshold = 0.5f;
        public int refinementIterations = 10;
        public DataSourceMode dataSourceMode = DataSourceMode.Mock;
        public AltitudeReference surveyAltitudeReference = AltitudeReference.Ellipsoid;
        [Tooltip("Interval (in seconds) for applying continuous GNSS corrections.")]
        public float continuousCorrectionInterval = 5.0f; // New field
    }
}