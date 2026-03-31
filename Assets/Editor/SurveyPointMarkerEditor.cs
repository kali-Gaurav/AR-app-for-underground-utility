using UnityEditor;
using UnityEngine;

namespace GeospatialTesting.Editor
{
    [CustomEditor(typeof(GeospatialTesting.SurveyPointMarker))]
    public class SurveyPointMarkerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var marker = (GeospatialTesting.SurveyPointMarker)target;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Validation", EditorStyles.boldLabel);

            if (GUILayout.Button("Validate Parenting"))
            {
                if (marker.IsChildOfModel())
                {
                    Debug.Log($"{marker.name}: OK - child of model root.");
                }
                else
                {
                    Debug.LogWarning($"{marker.name}: NOT a child of the model root assigned in AlignmentManager.");
                }
            }

            if (GUILayout.Button("Show Local Position"))
            {
                Debug.Log($"{marker.name} localPosition: {marker.transform.localPosition}");
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Actions", EditorStyles.boldLabel);
            if (GUILayout.Button("Capture Point (FLX100)"))
            {
                marker.CapturePoint();
            }
        }
    }
}
