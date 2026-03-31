using UnityEngine;
using BTP.Managers;

namespace GeospatialTesting
{
    [DisallowMultipleComponent]
    public class SurveyPointMarker : MonoBehaviour
    {
        [Tooltip("Name of the survey point. Must exactly match CSV/FLX100 point name.")]
        public string pointName;

        private void OnValidate()
        {
            // Prevent accidental non-uniform scaling which breaks alignment math
            if (transform.localScale != Vector3.one)
            {
                transform.localScale = Vector3.one;
                Debug.LogWarning($"{name}: Reset local scale to (1,1,1) to avoid alignment issues.");
            }

            // Warn if this marker isn't a child of the model root configured in AlignmentManager
            if (AlignmentManager.Instance != null && AlignmentManager.Instance.modelToAlign != null)
            {
                if (!IsChildOfModel())
                {
                    Debug.LogWarning($"{name}: Survey point should be a child of the model root assigned to AlignmentManager.modelToAlign.");
                }
            }
        }

        public bool IsChildOfModel()
        {
            var modelRoot = AlignmentManager.Instance?.modelToAlign;
            if (modelRoot == null) return false;
            Transform t = transform;
            while (t != null)
            {
                if (t == modelRoot) return true;
                t = t.parent;
            }
            return false;
        }

        [ContextMenu("Capture Point (FLX100)")]
        public void CapturePoint()
        {
            if (AlignmentManager.Instance == null)
            {
                Debug.LogError("AlignmentManager.Instance is null. Cannot capture point.");
                return;
            }
            string result = AlignmentManager.Instance.CapturePoint(pointName);
            Debug.Log($"CapturePoint result for '{pointName}': {result}");
        }
    }
}
