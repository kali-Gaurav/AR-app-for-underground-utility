using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using GeospatialTesting;

namespace Tests.Editor
{
    public class AlignmentTests
    {
        private List<Vector3> GenerateRandomPoints(int n, float scale = 1f)
        {
            var rnd = new System.Random(12345);
            var pts = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                float x = (float)(rnd.NextDouble() * 10.0 - 5.0);
                float y = (float)(rnd.NextDouble() * 3.0 - 1.5);
                float z = (float)(rnd.NextDouble() * 10.0 - 5.0);
                pts.Add(new Vector3(x, y, z) * scale);
            }
            return pts;
        }

        private List<SurveyPoint> MakePlaceholderSurveyPoints(List<Vector3> pts)
        {
            var list = new List<SurveyPoint>();
            for (int i = 0; i < pts.Count; i++)
            {
                list.Add(new SurveyPoint { name = $"p{i}", latitude = 0, longitude = 0, altitude = 0, horizontalAccuracy = -1, verticalAccuracy = -1 });
            }
            return list;
        }

        [Test]
        public void FindAbsoluteOrientation_RecoversTransform_PerfectData()
        {
            var modelPts = GenerateRandomPoints(6);

            float trueScale = 1.2345f;
            Quaternion trueRot = Quaternion.Euler(12.3f, -34.5f, 5.6f);
            Vector3 trueTrans = new Vector3(10.0f, -2.5f, 4.2f);

            var worldPts = new List<Vector3>();
            foreach (var p in modelPts)
            {
                worldPts.Add(trueScale * (trueRot * p) + trueTrans);
            }

            float scale; Quaternion rot; Vector3 trans;
            var surveyPlaceholders = MakePlaceholderSurveyPoints(worldPts);

            AlignController.FindAbsoluteOrientation(modelPts, worldPts, surveyPlaceholders, out scale, out rot, out trans);

            Assert.That(scale, Is.EqualTo(trueScale).Within(1e-3f));
            float angle = Quaternion.Angle(rot, trueRot);
            Assert.Less(angle, 0.5f, $"Rotation error too large: {angle}");
            Assert.That(Vector3.Distance(trans, trueTrans), Is.LessThan(1e-3f));
        }

        [Test]
        public void Ransac_FindsTransform_WithOutliers()
        {
            // Create model points
            var modelPts = GenerateRandomPoints(12);

            float trueScale = 0.9f;
            Quaternion trueRot = Quaternion.Euler(3f, 45f, 10f);
            Vector3 trueTrans = new Vector3(-5f, 1.2f, 2.3f);

            var worldPts = new List<Vector3>();
            // First 9 are inliers
            for (int i = 0; i < modelPts.Count; i++)
            {
                if (i < 9)
                    worldPts.Add(trueScale * (trueRot * modelPts[i]) + trueTrans);
                else
                    worldPts.Add(new Vector3(100 + i, -50 + i, 200 + i)); // gross outliers
            }

            // Run RANSAC
            var best = GeospatialTesting.Ransac.FindBestTransform(modelPts, worldPts, 500, 0.5f, out List<Vector3> inliers);

            // Apply transform to model points and compute how many are within threshold
            int countedInliers = 0;
            double sumSq = 0;
            for (int i = 0; i < modelPts.Count; i++)
            {
                Vector3 tpt = best.MultiplyPoint3x4(modelPts[i]);
                float dist = Vector3.Distance(tpt, worldPts[i]);
                if (dist < 0.5f) { countedInliers++; sumSq += dist * dist; }
            }

            Assert.GreaterOrEqual(countedInliers, 8, $"Expected many inliers, found {countedInliers}");
            double rms = System.Math.Sqrt(sumSq / (double)countedInliers);
            Assert.Less(rms, 0.1, $"RMS too large: {rms}");
        }
    }
}
