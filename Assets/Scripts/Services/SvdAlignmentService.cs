using System.Collections.Generic;
using UnityEngine;
using Unity.Mathematics; // For float3x3, quaternion
using GeospatialTesting.Core.Interfaces;
using System.Linq; // For Select

namespace GeospatialTesting.Services
{
    /// <summary>
    /// Implements IAlignmentService using the Singular Value Decomposition (SVD) method
    /// to calculate optimal scale, rotation, and translation.
    /// </summary>
    public class SvdAlignmentService : IAlignmentService
    {
        public bool CalculateAlignment(List<Vector3> points1, List<Vector3> points2, out float scale, out Quaternion rotation, out Vector3 translation)
        {
            if (points1.Count != points2.Count || points1.Count < 3)
            {
                Debug.LogError("CalculateAlignment: Point lists must have the same size of at least 3.");
                scale = 0;
                rotation = Quaternion.identity;
                translation = Vector3.zero;
                return false;
            }

            if (ArePointsCollinear(points1) || ArePointsCollinear(points2))
            {
                Debug.LogError("Alignment failed: Survey points cannot be in a straight line.");
                scale = 0;
                rotation = Quaternion.identity;
                translation = Vector3.zero;
                return false;
            }

            var centroid1 = Vector3.zero;
            var centroid2 = Vector3.zero;
            for (int i = 0; i < points1.Count; i++)
            {
                centroid1 += points1[i];
                centroid2 += points2[i];
            }
            centroid1 /= points1.Count;
            centroid2 /= points2.Count;

            var centeredPoints1 = new List<Vector3>();
            var centeredPoints2 = new List<Vector3>();
            float sumSqMag1 = 0.0f;
            float sumSqMag2 = 0.0f;

            for (int i = 0; i < points1.Count; i++)
            {
                var p1 = points1[i] - centroid1;
                var p2 = points2[i] - centroid2;
                centeredPoints1.Add(p1);
                centeredPoints2.Add(p2);
                sumSqMag1 += p1.sqrMagnitude;
                sumSqMag2 += p2.sqrMagnitude;
            }
            
            if (sumSqMag1 < 0.0001f)
            {
                Debug.LogError("Alignment failed: Model survey points are too close together.");
                scale = 0;
                rotation = Quaternion.identity;
                translation = Vector3.zero;
                return false;
            }
            scale = Mathf.Sqrt(sumSqMag2 / sumSqMag1);

            var covarianceMatrix = new float3x3();
            for (int i = 0; i < centeredPoints1.Count; i++)
            {
                var p1 = (float3)centeredPoints1[i];
                var p2 = (float3)centeredPoints2[i];
                covarianceMatrix.c0 += p1.x * p2;
                covarianceMatrix.c1 += p1.y * p2;
                covarianceMatrix.c2 += p1.z * p2;
            }
            
            Svd(covarianceMatrix, out float3x3 u, out float3 s, out float3x3 v);

            var rotationMatrix = math.mul(v, math.transpose(u));

            if (math.determinant(rotationMatrix) < 0)
            {
                v.c2 *= -1;
                rotationMatrix = math.mul(v, math.transpose(u));
            }
            quaternion q = new quaternion(rotationMatrix);
            rotation = q;

            translation = centroid2 - scale * (rotation * centroid1);

            return true;
        }

        private bool ArePointsCollinear(List<Vector3> points)
        {
            if (points.Count < 3) return true; // Less than 3 points cannot be collinear
            
            // Check if all points lie on the same line
            // Calculate vectors between points
            Vector3 v1 = points[1] - points[0];
            Vector3 v2;

            for (int i = 2; i < points.Count; i++)
            {
                v2 = points[i] - points[0];
                // If the cross product of (P1-P0) and (Pi-P0) is (0,0,0), they are collinear
                if (Vector3.Cross(v1, v2).sqrMagnitude > 0.0001f) // Use a small epsilon for float comparison
                {
                    return false; // Not all points are collinear
                }
            }
            return true; // All points are collinear
        }

        private void Svd(float3x3 a, out float3x3 u, out float3 s, out float3x3 v)
        {
            u = float3x3.identity; v = float3x3.identity; s = float3.zero;
            float[] g = new float[3];
            float[] w = new float[3];
            float anorm = 0, c = 0, f = 0, h = 0, scale_val = 0, x = 0, y = 0, z = 0; // Renamed scale to scale_val
            for (int i = 0; i < 3; i++)
            {
                g[i] = 0;
                scale_val = 0;
                for (int k = 0; k < 3; k++) scale_val += math.abs(a[i][k]);
                if (scale_val > 0)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        a[i][k] /= scale_val;
                        anorm += a[i][k] * a[i][k];
                    }
                    f = a[i][i];
                    g[i] = -math.sqrt(anorm) * (f >= 0 ? 1 : -1);
                    h = f * g[i] - anorm;
                    a[i][i] = f - g[i];
                    for (int j = i + 1; j < 3; j++)
                    {
                        f = 0;
                        for (int k = 0; k < 3; k++) f += a[i][k] * a[j][k];
                        f /= h;
                        for (int k = 0; k < 3; k++) a[j][k] += f * a[i][k];
                    }
                    for (int k = 0; k < 3; k++) a[i][k] *= scale_val;
                }
            }
            for (int i = 0; i < 3; i++) w[i] = g[i];
            for (int i = 2; i >= 0; i--)
            {
                if (g[i] != 0)
                {
                    for (int j = i + 1; j < 3; j++)
                    {
                        float sum = 0;
                        for (int k = i; k < 3; k++) sum += a[k][i] * a[k][j];
                        sum /= (a[i][i] * g[i]);
                        for (int k = i; k < 3; k++) a[k][j] += sum * a[k][i];
                    }
                    for (int j = i; j < 3; j++) a[j][i] /= g[i];
                } else
                {
                    for (int j = i; j < 3; j++) a[j][i] = 0;
                }
                a[i][i] += 1;
            }
            for (int k = 2; k >= 0; k--)
            {
                for (int its = 0; its < 30; its++)
                {
                    bool flag = true;
                    int l;
                    for (l = k; l >= 0; l--)
                    {
                        int nm = l - 1;
                        if (math.abs(g[l]) + anorm == anorm) { flag = false; break; }
                        if (nm >= 0 && math.abs(w[nm]) + anorm == anorm)
                        {
                            c = 0;
                            float s_val_inner = 1; // Renamed s_val to s_val_inner
                            for (int i = l; i <= k; i++)
                            {
                                f = s_val_inner * g[i];
                                g[i] = c * g[i];
                                if (math.abs(f) + anorm == anorm) break;
                                h = w[i];
                                float r = math.sqrt(f * f + h * h);
                                w[i] = r;
                                c = h / r;
                                s_val_inner = -f / r;
                                for (int j = 0; j < 3; j++)
                                {
                                    y = v[j][nm];
                                    z = v[j][i];
                                    v[j][nm] = y * c + z * s_val_inner;
                                    v[j][i] = z * c - y * s_val_inner;
                                }
                            }
                        }
                    }
                    if (flag)
                    {
                        z = w[k];
                        if (l == k)
                        {
                            if (z < 0)
                            {
                                w[k] = -z;
                                for (int j = 0; j < 3; j++) v[j][k] = -v[j][k];
                            }
                            break;
                        }
                        x = w[l];
                        y = w[k - 1];
                        g[k] = y;
                        h = g[k];
                        f = ((y - z) * (y + z) + (g[k] - h) * (g[k] + h)) / (2 * h * y);
                        g[k] = math.sqrt(f * f + 1);
                        f = ((x - z) * (x + z) + h * (y / (f + (f >= 0 ? g[k] : -g[k])) - h)) / x;
                        c = 1;
                        float s_val2 = 1;
                        for (int j = l; j < k; j++)
                        {
                            int i = j + 1;
                            g[i] = w[i];
                            y = g[i];
                            h = s_val2 * y;
                            y *= c;
                            z = math.sqrt(f * f + h * h);
                            w[i] = z;
                            c = f / z;
                            s_val2 = h / z;
                            f = x * c + g[j] * s_val2;
                            g[j] = g[j] * c - x * s_val2;
                            h = y * s_val2;
                            y *= c;
                            for (int nm2 = 0; nm2 < 3; nm2++)
                            {
                                x = u[nm2][j];
                                z = u[nm2][i];
                                u[nm2][j] = x * c + z * s_val2;
                                u[nm2][i] = z * c - x * s_val2;
                            }
                            z = math.sqrt(f * f + h * h);
                            w[j] = z;
                            if (z != 0) { c = f / z; s_val2 = h / z; }
                            f = c * g[j] + s_val2 * y;
                            x = c * y - s_val2 * g[j];
                            for (int nm2 = 0; nm2 < 3; nm2++)
                            {
                                y = a[nm2][j];
                                z = a[nm2][i];
                                a[nm2][j] = y * c + z * s_val2;
                                a[nm2][i] = z * c - y * s_val2;
                            }
                        }
                        g[l] = 0;
                        g[k] = f;
                        w[k] = x;
                    }
                }
            }
            s = new float3(w[0], w[1], w[2]);
        }
    }
}