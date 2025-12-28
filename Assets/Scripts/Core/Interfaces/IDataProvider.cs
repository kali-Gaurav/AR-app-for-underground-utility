namespace GeospatialTesting.Core.Interfaces
{
    using System.Collections.Generic;
    using UnityEngine; // For Transform

    /// <summary>
    /// Defines the contract for providing model and real-world survey points for alignment.
    /// </summary>
    public interface IDataProvider
    {
        /// <summary>
        /// Asynchronously loads model and real-world survey points.
        /// </summary>
        /// <param name="modelToAlign">The root transform of the model to align.</param>
        /// <param name="modelSurveyPoints">Output: List of Transforms for model survey points.</param>
        /// <param name="realWorldSurveyPoints">Output: List of GeoPose for real-world survey points.</param>
        /// <returns>True if points were loaded successfully, false otherwise.</returns>
        bool LoadPoints(Transform modelToAlign, out List<Transform> modelSurveyPoints, out List<GeoPose> realWorldSurveyPoints);
    }
}
