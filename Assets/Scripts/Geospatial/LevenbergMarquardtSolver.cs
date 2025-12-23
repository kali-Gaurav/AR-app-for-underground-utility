
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeospatialTesting
{
    public class LevenbergMarquardtSolver
    {
        // The function to be fitted
        public delegate Vector3 F(float[] a, Vector3 x);

        public static float[] Solve(List<Vector3> x, List<Vector3> y, List<float> weights, F f, float[] a, float lambda, float term, int maxIter)
        {
            int n = a.Length;
            int m = x.Count;
            float[] da = new float[n];
            float[] a_ = new float[n];
            float[,] J;
            float[] error = new float[m * 3];
            float[] error_ = new float[m * 3];
            float[,] JtJ = new float[n, n];
            float[] JtError = new float[n];
            float chi2 = 0;
            float chi2_ = 0;
            float rho = 0;
            int k = 0;

            for (k = 0; k < maxIter; k++)
            {
                // Calculate Jacobian and error
                J = Jacobian(f, a, x);
                for (int i = 0; i < m; i++)
                {
                    Vector3 yi = y[i];
                    Vector3 fi = f(a, x[i]);
                    error[i * 3 + 0] = (yi.x - fi.x) * weights[i];
                    error[i * 3 + 1] = (yi.y - fi.y) * weights[i];
                    error[i * 3 + 2] = (yi.z - fi.z) * weights[i];
                }

                // Calculate JtJ and JtError
                for (int i = 0; i < n; i++)
                {
                    JtError[i] = 0;
                    for (int j = 0; j < m * 3; j++)
                    {
                        JtError[i] += J[j, i] * error[j];
                    }
                    for (int j = 0; j < n; j++)
                    {
                        JtJ[i, j] = 0;
                        for (int l = 0; l < m * 3; l++)
                        {
                            JtJ[i, j] += J[l, i] * J[l, j];
                        }
                    }
                }

                // Add damping to JtJ
                for (int i = 0; i < n; i++)
                {
                    JtJ[i, i] += lambda;
                }

                // Solve for da
                da = SolveLinearSystem(JtJ, JtError);

                // Update parameters
                for (int i = 0; i < n; i++)
                {
                    a_[i] = a[i] + da[i];
                }

                // Calculate new error
                for (int i = 0; i < m; i++)
                {
                    Vector3 yi = y[i];
                    Vector3 fi = f(a_, x[i]);
                    error_[i * 3 + 0] = (yi.x - fi.x) * weights[i];
                    error_[i * 3 + 1] = (yi.y - fi.y) * weights[i];
                    error_[i * 3 + 2] = (yi.z - fi.z) * weights[i];
                }

                // Calculate chi2 and chi2_
                chi2 = 0;
                chi2_ = 0;
                for (int i = 0; i < m * 3; i++)
                {
                    chi2 += error[i] * error[i];
                    chi2_ += error_[i] * error_[i];
                }

                // Calculate rho
                float da_dot_JtError = 0;
                for (int i = 0; i < n; i++)
                {
                    da_dot_JtError += da[i] * (lambda * da[i] + JtError[i]);
                }
                rho = (chi2 - chi2_) / da_dot_JtError;

                // Update lambda
                if (rho > 0)
                {
                    a = a_;
                    lambda *= Mathf.Max(1.0f / 3.0f, 1 - Mathf.Pow(2 * rho - 1, 3));
                }
                else
                {
                    lambda *= 2;
                }

                // Check for termination
                if (chi2 < term)
                {
                    break;
                }
            }

            return a;
        }

        private static float[,] Jacobian(F f, float[] a, List<Vector3> x)
        {
            int n = a.Length;
            int m = x.Count;
            float[,] J = new float[m * 3, n];
            float da = 0.0001f;

            for (int i = 0; i < n; i++)
            {
                float[] a_ = (float[])a.Clone();
                a_[i] += da;
                for (int j = 0; j < m; j++)
                {
                    Vector3 y_ = f(a_, x[j]);
                    Vector3 y = f(a, x[j]);
                    J[j * 3 + 0, i] = (y_.x - y.x) / da;
                    J[j * 3 + 1, i] = (y_.y - y.y) / da;
                    J[j * 3 + 2, i] = (y_.z - y.z) / da;
                }
            }

            return J;
        }

        private static float[] SolveLinearSystem(float[,] A, float[] b)
        {
            int n = b.Length;
            float[] x = new float[n];

            // Forward elimination
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    float factor = A[j, i] / A[i, i];
                    for (int k = i; k < n; k++)
                    {
                        A[j, k] -= factor * A[i, k];
                    }
                    b[j] -= factor * b[i];
                }
            }

            // Backward substitution
            for (int i = n - 1; i >= 0; i--)
            {
                float sum = 0;
                for (int j = i + 1; j < n; j++)
                {
                    sum += A[i, j] * x[j];
                }
                x[i] = (b[i] - sum) / A[i, i];
            }

            return x;
        }
    }
}
