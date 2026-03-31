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
        [Header("Alignment Defaults")]
        [Tooltip("Default RANSAC iterations used if not overridden in AlignmentManager.")]
        public int defaultRansacIterations = 500;
        [Tooltip("Default RANSAC distance threshold (meters).")]
        public float defaultRansacDistanceThreshold = 0.5f;
        [Tooltip("Minimum number of survey points required for alignment.")]
        public int minSurveyPoints = 3;

        [Header("GNSS Thresholds")]
        [Tooltip("Maximum acceptable horizontal accuracy (meters) for accepting a GNSS fix.")]
        public float gnssHorizontalAccuracyThreshold = 0.5f;
        [Tooltip("Maximum acceptable vertical accuracy (meters) for accepting a GNSS fix.")]
        public float gnssVerticalAccuracyThreshold = 1.0f;
        [Tooltip("Accept alignment if RMS error is below this threshold (meters).")]
        public float rmsAcceptanceThreshold = 0.5f;
    }
}