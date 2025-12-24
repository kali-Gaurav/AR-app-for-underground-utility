// In file: Assets/Scripts/Geospatial/Ransac.cs
using System.Collections.Generic;
using UnityEngine;

namespace GeospatialTesting
{
    public static class Ransac
    {
        /// <summary>
        /// Finds the best rigid transformation (rotation and translation) between two sets of corresponding points
        /// using the RANSAC algorithm to filter out outliers.
        /// </summary>
        /// <param name="modelPoints">The list of points in the model's local coordinate space.</param>
        /// <param name="worldPoints">The corresponding list of points in the real-world coordinate space.</param>
        /// <param name="iterations">The number of RANSAC iterations to perform.</param>
        /// <param name="distanceThreshold">The maximum distance for a point to be considered an inlier.</param>
        /// <param name="inliers">Output: The list of model points that were considered inliers for the best model.</param>
        /// <returns>The best-fit transformation matrix, or Matrix4x4.identity if a solution could not be found.</returns>
        public static Matrix4x4 FindBestTransform(
            List<Vector3> modelPoints, 
            List<Vector3> worldPoints, 
            int iterations, 
            float distanceThreshold,
            out List<Vector3> inliers
            )
        {
            inliers = new List<Vector3>();
            if (modelPoints.Count < 3)
            {
                Debug.LogError("RANSAC requires at least 3 points.");
                return Matrix4x4.identity;
            }

            Matrix4x4 bestTransform = Matrix4x4.identity;
            int bestInlierCount = 0;
            
            System.Random random = new System.Random();

            for (int i = 0; i < iterations; i++)
            {
                // 1. Randomly select 3 points to form a sample.
                List<int> sampleIndices = new List<int>();
                while (sampleIndices.Count < 3)
                {
                    int randomIndex = random.Next(0, modelPoints.Count);
                    if (!sampleIndices.Contains(randomIndex))
                    {
                        sampleIndices.Add(randomIndex);
                    }
                }

                List<Vector3> sampleModel = new List<Vector3> { modelPoints[sampleIndices[0]], modelPoints[sampleIndices[1]], modelPoints[sampleIndices[2]] };
                List<Vector3> sampleWorld = new List<Vector3> { worldPoints[sampleIndices[0]], worldPoints[sampleIndices[1]], worldPoints[sampleIndices[2]] };

                // 2. Fit a model (calculate transformation) to the sample.
                Matrix4x4 currentTransform = CalculateTransformation(sampleWorld, sampleModel);
                if (currentTransform == Matrix4x4.identity) continue; // Avoid degenerate cases

                // 3. Count inliers for the current model.
                int currentInlierCount = 0;
                List<Vector3> currentInliers = new List<Vector3>();
                for (int j = 0; j < modelPoints.Count; j++)
                {
                    Vector3 transformedPoint = currentTransform.MultiplyPoint3x4(modelPoints[j]);
                    if (Vector3.Distance(transformedPoint, worldPoints[j]) < distanceThreshold)
                    {
                        currentInlierCount++;
                        currentInliers.Add(modelPoints[j]);
                    }
                }

                // 4. If this model is better, save it.
                if (currentInlierCount > bestInlierCount)
                {
                    bestInlierCount = currentInlierCount;
                    bestTransform = currentTransform;
                    inliers = currentInliers;
                }
            }

            Debug.Log($"[RANSAC] Best fit found with {bestInlierCount}/{modelPoints.Count} inliers.");
            return bestTransform;
        }

        /// <summary>
        /// Calculates the transformation matrix to align the digital points to the real points.
        /// </summary>
        private static Matrix4x4 CalculateTransformation(List<Vector3> realPoints, List<Vector3> digitalPoints)
        {
            if (realPoints.Count != 3 || digitalPoints.Count != 3) return Matrix4x4.identity;
            
            Matrix4x4 realBasis = CreateBasis(realPoints[0], realPoints[1], realPoints[2]);
            Matrix4x4 digitalBasis = CreateBasis(digitalPoints[0], digitalPoints[1], digitalPoints[2]);
            
            // Check if matrix is degenerate
            if (digitalBasis.determinant == 0) return Matrix4x4.identity;

            return realBasis * digitalBasis.inverse;
        }

        /// <summary>
        /// Creates a coordinate system basis from 3 points.
        /// </summary>
        private static Matrix4x4 CreateBasis(Vector3 p1, Vector3 p2, Vector3 p3)
        {
            Vector3 forward = (p2 - p1).normalized;
            // If p1, p2, p3 are collinear, Cross product will be zero.
            if (forward == Vector3.zero) return Matrix4x4.identity;

            Vector3 up = Vector3.Cross(forward, (p3 - p1).normalized).normalized;
            if (up == Vector3.zero) return Matrix4x4.identity;

            Vector3 right = Vector3.Cross(up, forward);

            Matrix4x4 basis = Matrix4x4.identity;
            basis.SetColumn(0, right);
            basis.SetColumn(1, up);
            basis.SetColumn(2, forward);
            basis.SetColumn(3, new Vector4(p1.x, p1.y, p1.z, 1));
            return basis;
        }
    }
}
