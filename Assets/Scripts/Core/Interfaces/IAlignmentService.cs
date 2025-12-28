using System.Collections.Generic;
using UnityEngine;
using Unity.Mathematics; // For float3x3, quaternion

namespace GeospatialTesting.Core.Interfaces
{
    /// <summary>
    /// Defines the contract for performing the geospatial alignment calculation.
    /// </summary>
    public interface IAlignmentService
    {
        /// <summary>
        /// Calculates the optimal scale, rotation, and translation to align model points to real-world points.
        /// </summary>
        /// <param name="modelPoints">List of local positions of survey points in the model.</param>
        /// <param name="worldPoints">List of world positions of corresponding real-world points (e.g., AR anchors).</param>
        /// <param name="calculatedScale">Output: The calculated scale factor.</param>
        /// <param name="rotation">Output: The calculated rotation quaternion.</param>
        /// <param name="translation">Output: The calculated translation vector.</param>
        /// <returns>True if the alignment was successful (e.g., enough non-collinear points), false otherwise.</returns>
        bool CalculateAlignment(List<Vector3> modelPoints, List<Vector3> worldPoints, out float calculatedScale, out Quaternion rotation, out Vector3 translation);
    }
}
