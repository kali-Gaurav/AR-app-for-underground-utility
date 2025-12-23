using System.Collections.Generic;
using UnityEngine;
using System.Linq;

namespace GeospatialTesting
{
    public class Ransac
    {
        public static (List<Vector3> inlierModelPoints, List<Vector3> inlierWorldPoints, float[] optimalParameters)
            Run(List<Vector3> modelPoints, List<Vector3> worldPoints, List<float> weights,
                float minInlierTolerance, int maxIterations, int minSubsetSize)
        {
            List<Vector3> bestInlierModelPoints = new List<Vector3>();
            List<Vector3> bestInlierWorldPoints = new List<Vector3>();
            float[] bestOptimalParameters = null;
            int maxInliers = 0;

            System.Random random = new System.Random();

            for (int i = 0; i < maxIterations; i++)
            {
                // 1. Randomly select minSubsetSize points
                List<int> sampleIndices = Enumerable.Range(0, modelPoints.Count).OrderBy(x => random.Next()).Take(minSubsetSize).ToList();

                List<Vector3> sampleModelPoints = new List<Vector3>();
                List<Vector3> sampleWorldPoints = new List<Vector3>();
                List<float> sampleWeights = new List<float>();

                foreach (int index in sampleIndices)
                {
                    sampleModelPoints.Add(modelPoints[index]);
                    sampleWorldPoints.Add(worldPoints[index]);
                    sampleWeights.Add(weights[index]);
                }

                // 2. Fit a model to the subset (using Levenberg-Marquardt)
                // Initial guess for parameters (scale=1, rotation=identity, translation=zero)
                float[] initial_a = new float[7];
                initial_a[0] = 1.0f; // Scale
                initial_a[1] = 0.0f; // Rot_x
                initial_a[2] = 0.0f; // Rot_y
                initial_a[3] = 0.0f; // Rot_z
                initial_a[4] = 0.0f; // Trans_x
                initial_a[5] = 0.0f; // Trans_y
                initial_a[6] = 0.0f; // Trans_z

                LevenbergMarquardtSolver.F f = (p, x_point) =>
                {
                    float scale = p[0];
                    Quaternion rotation;
                    // Handle potential zero magnitude for rotation axis
                    Vector3 rotationAxis = new Vector3(p[1], p[2], p[3]);
                    if (rotationAxis.magnitude > float.Epsilon)
                    {
                        rotation = Quaternion.AngleAxis(rotationAxis.magnitude, rotationAxis.normalized);
                    }
                    else
                    {
                        rotation = Quaternion.identity;
                    }
                    Vector3 translation = new Vector3(p[4], p[5], p[6]);
                    return scale * (rotation * x_point) + translation;
                };

                float[] currentOptimalParameters = LevenbergMarquardtSolver.Solve(sampleModelPoints, sampleWorldPoints, sampleWeights, f, initial_a, 0.001f, 0.00001f, 50);

                // 3. Count inliers
                List<Vector3> currentInlierModelPoints = new List<Vector3>();
                List<Vector3> currentInlierWorldPoints = new List<Vector3>();
                int currentInliers = 0;

                for (int j = 0; j < modelPoints.Count; j++)
                {
                    Vector3 transformedModelPoint = f(currentOptimalParameters, modelPoints[j]);
                    if (Vector3.Distance(transformedModelPoint, worldPoints[j]) < minInlierTolerance)
                    {
                        currentInlierModelPoints.Add(modelPoints[j]);
                        currentInlierWorldPoints.Add(worldPoints[j]);
                        currentInliers++;
                    }
                }

                // 4. Keep track of the best model
                if (currentInliers > maxInliers)
                {
                    maxInliers = currentInliers;
                    bestInlierModelPoints = currentInlierModelPoints;
                    bestInlierWorldPoints = currentInlierWorldPoints;
                    bestOptimalParameters = currentOptimalParameters;
                }
            }

            return (bestInlierModelPoints, bestInlierWorldPoints, bestOptimalParameters);
        }
    }
}