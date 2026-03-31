using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GeospatialTesting.Editor
{
    public class SurveyPointWizard : EditorWindow
    {
        private GameObject modelRoot;
        private string csvFileName = "SurveyPoints.csv";
        private Vector2 scroll;

        [MenuItem("Window/Geospatial/Survey Point Wizard")]
        public static void ShowWindow()
        {
            GetWindow<SurveyPointWizard>("Survey Point Wizard");
        }

        private void OnGUI()
        {
            GUILayout.Label("Survey Point Auto-Assign", EditorStyles.boldLabel);

            modelRoot = (GameObject)EditorGUILayout.ObjectField("Model Root", modelRoot, typeof(GameObject), true);
            csvFileName = EditorGUILayout.TextField("CSV File (StreamingAssets)", csvFileName);

            EditorGUILayout.Space();
            if (GUILayout.Button("Load CSV and Assign"))
            {
                if (modelRoot == null)
                {
                    EditorUtility.DisplayDialog("Error", "Please assign the Model Root GameObject.", "OK");
                }
                else
                {
                    AssignFromCsv();
                }
            }

            EditorGUILayout.Space();
            GUILayout.Label("Instructions:", EditorStyles.label);
            EditorGUILayout.HelpBox("Place your CSV named in the StreamingAssets folder. CSV header must start with 'name' as first column. The wizard will look for child GameObjects under Model Root with matching names and attach/assign SurveyPointMarker.pointName.", MessageType.Info);
        }

        private void AssignFromCsv()
        {
            string filePath = Path.Combine(Application.streamingAssetsPath, csvFileName);
            if (!File.Exists(filePath))
            {
                EditorUtility.DisplayDialog("File not found", $"CSV not found at: {filePath}", "OK");
                return;
            }

            string[] lines = File.ReadAllLines(filePath).Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();
            if (lines.Length <= 1)
            {
                EditorUtility.DisplayDialog("No data", "CSV contains no data rows.", "OK");
                return;
            }

            // Parse header to find name column index (prefer 'name')
            var headers = lines[0].Split(',').Select(h => h.Trim()).ToArray();
            int nameIdx = 0; // default to first column
            for (int i = 0; i < headers.Length; i++) if (headers[i].Equals("name", System.StringComparison.OrdinalIgnoreCase)) { nameIdx = i; break; }

            var names = lines.Skip(1).Select(l => l.Split(',')).Where(cols => cols.Length > nameIdx).Select(cols => cols[nameIdx].Trim()).Where(s => !string.IsNullOrEmpty(s)).Distinct().ToList();

            int assigned = 0;
            var missing = new System.Collections.Generic.List<string>();

            foreach (var n in names)
            {
                var t = FindDeepChild(modelRoot.transform, n);
                if (t != null)
                {
                    var marker = t.GetComponent<GeospatialTesting.SurveyPointMarker>();
                    if (marker == null) marker = t.gameObject.AddComponent<GeospatialTesting.SurveyPointMarker>();
                    marker.pointName = n;
                    EditorUtility.SetDirty(marker);
                    assigned++;
                }
                else
                {
                    missing.Add(n);
                }
            }

            string report = $"Assigned {assigned} names to child GameObjects. {missing.Count} missing.";
            if (missing.Count > 0)
            {
                report += "\nMissing names:\n" + string.Join("\n", missing);
            }

            EditorUtility.DisplayDialog("Survey Point Wizard", report, "OK");
        }

        private Transform FindDeepChild(Transform parent, string name)
        {
            var q = new System.Collections.Generic.Queue<Transform>();
            q.Enqueue(parent);
            while (q.Count > 0)
            {
                var t = q.Dequeue();
                if (t.name == name) return t;
                foreach (Transform c in t) q.Enqueue(c);
            }
            return null;
        }
    }
}
