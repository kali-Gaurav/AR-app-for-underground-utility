using System;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

/// <summary>
/// A static class to solve the Kabsch algorithm for point set registration.
/// This finds the optimal translation, rotation, and scale to align one set of points to another.
/// </summary>
public static class KabschSolver
{
    public static Matrix4x4 SolveKabsch(List<Vector3> inPoints, List<Vector3> refPoints, bool solveScale = false)
    {
        if (inPoints.Count != refPoints.Count)
            throw new ArgumentException("Point sets must have the same number of points.");

        // 1. Find the centroids of both point sets
        Vector3 inCentroid = Vector3.zero;
        Vector3 refCentroid = Vector3.zero;
        for (int i = 0; i < inPoints.Count; i++)
        {
            inCentroid += inPoints[i];
            refCentroid += refPoints[i];
        }
        inCentroid /= inPoints.Count;
        refCentroid /= inPoints.Count;

        // 2. Center the point sets on the origin
        List<Vector3> inCentered = new List<Vector3>(inPoints.Count);
        List<Vector3> refCentered = new List<Vector3>(refPoints.Count);
        for (int i = 0; i < inPoints.Count; i++)
        {
            inCentered.Add(inPoints[i] - inCentroid);
            refCentered.Add(refPoints[i] - refCentroid);
        }

        // 3. Calculate the covariance matrix H
        Matrix4x4 H = Matrix4x4.zero;
        for (int i = 0; i < inPoints.Count; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                for (int k = 0; k < 3; k++)
                {
                    H[j, k] += refCentered[i][j] * inCentered[i][k];
                }
            }
        }

        // 4. Decompose H using SVD to find the rotation
        Matrix4x4 U, V;
        Vector3 S;
        SVD.Decompose(H, out U, out S, out V);

        Matrix4x4 R = V * U.transpose;

        // 5. Handle reflection case
        if (R.determinant < 0)
        {
            V.SetColumn(2, V.GetColumn(2) * -1);
            R = V * U.transpose;
        }

        // 6. Calculate scale (if required)
        float scale = 1.0f;
        if (solveScale)
        {
            float inVar = 0.0f;
            float refVar = 0.0f;
            for (int i = 0; i < inPoints.Count; i++)
            {
                inVar += inCentered[i].sqrMagnitude;
                refVar += refCentered[i].sqrMagnitude;
            }

            if (inVar > 1e-6)
            {
                // The optimal scale is the ratio of the root-mean-square deviations of the point sets.
                scale = (float)System.Math.Sqrt(refVar / inVar);
            }
            else
            {
                scale = 1.0f; // Avoid division by zero if input points are all at the centroid
            }
        }

        // 7. Calculate translation
        Vector3 T = refCentroid - (scale * (R.MultiplyPoint3x4(inCentroid)));

        // 8. Compose the final transformation matrix
        Matrix4x4 transformation = Matrix4x4.TRS(T, R.rotation, Vector3.one * scale);

        return transformation;
    }
}