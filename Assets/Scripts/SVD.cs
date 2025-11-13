using UnityEngine;

/// <summary>
/// This script is a C# implementation of a public domain SVD algorithm.
/// Original source: https://github.com/zeux/ni/blob/master/src/svd.h
/// It is used by the KabschSolver to find the optimal rotation between two point sets.
/// </summary>
public static class SVD
{
    public static void Decompose(Matrix4x4 a, out Matrix4x4 u, out Vector3 s, out Matrix4x4 v)
    {
        u = Matrix4x4.identity;
        s = Vector3.one;
        v = Matrix4x4.identity;

        Vector3 e = Vector3.zero;
        Vector3[] q = new Vector3[3];

        for (int i = 0; i < 3; ++i)
        {
            q[i] = new Vector3(a[i, 0], a[i, 1], a[i, 2]);
        }

        for (int i = 0; i < 3; ++i)
        {
            float max_val = 0;
            for (int j = i; j < 3; ++j)
            {
                float len = q[j].magnitude;
                if (len > max_val)
                {
                    max_val = len;
                    if (j != i)
                    {
                        Vector3 temp = q[i];
                        q[i] = q[j];
                        q[j] = temp;
                        Matrix4x4.identity.SetColumn(i, u.GetColumn(j));
                        Matrix4x4.identity.SetColumn(j, u.GetColumn(i));
                    }
                }
            }

            s[i] = q[i].magnitude;
            if (s[i] > 1e-6f)
            {
                q[i] /= s[i];
            }

            if (i < 2)
            {
                e[i] = Vector3.Dot(q[i], q[i + 1]);
                q[i + 1] -= e[i] * q[i];
            }
        }

        for (int i = 0; i < 3; ++i)
        {
            v.SetRow(i, q[i]);
        }

        for (int k = 0; k < 100; ++k)
        {
            float c = 0, ss = 1;
            for (int i = 1; i >= 0; --i)
            {
                float f = ss * e[i];
                e[i] *= c;

                if (Mathf.Abs(f) + Mathf.Abs(s[i]) < 1e-6f) break;

                float g = s[i], h = Mathf.Sqrt(f * f + g * g);
                s[i] = h;
                c = g / h;
                ss = -f / h;

                for (int j = 0; j < 3; ++j)
                {
                    float u_j = u[j, i];
                    float u_j1 = u[j, i + 1];
                    u[j, i] = u_j * c + u_j1 * ss;
                    u[j, i + 1] = -u_j * ss + u_j1 * c;
                }
            }

            float g_val = s[2], h_val = Mathf.Sqrt(s[1] * s[1] + g_val * g_val);
            s[2] = h_val;
            c = g_val / h_val;
            ss = -s[1] / h_val;

            for (int j = 0; j < 3; ++j)
            {
                float v_j1 = v[1, j];
                float v_j2 = v[2, j];
                v[1, j] = v_j1 * c + v_j2 * ss;
                v[2, j] = -v_j1 * ss + v_j2 * c;
            }
        }
    }
}