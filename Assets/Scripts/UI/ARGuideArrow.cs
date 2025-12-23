// Assets/Scripts/UI/ARGuideArrow.cs
using UnityEngine;

namespace BTP.UI
{
    public class ARGuideArrow : MonoBehaviour
    {
        public Transform target;
        public Camera arCamera;
        public float arrowSize = 0.1f;
        private MeshRenderer arrowRenderer;

        private void Start()
        {
            arrowRenderer = GetComponent<MeshRenderer>();
            if (arCamera == null)
            {
                arCamera = Camera.main;
            }
        }

        private void Update()
        {
            if (target == null || arCamera == null || arrowRenderer == null)
            {
                return;
            }

            // Make the arrow look at the target
            transform.LookAt(target);

            // Hide the arrow if the target is visible
            Vector3 screenPoint = arCamera.WorldToViewportPoint(target.position);
            bool targetIsVisible = screenPoint.z > 0 && screenPoint.x > 0 && screenPoint.x < 1 && screenPoint.y > 0 && screenPoint.y < 1;
            arrowRenderer.enabled = !targetIsVisible;

            // Position the arrow at the edge of the screen
            if (!targetIsVisible)
            {
                Vector3 targetScreenPos = arCamera.WorldToScreenPoint(target.position);
                Vector3 edgePoint = new Vector3(
                    Mathf.Clamp(targetScreenPos.x, 0, Screen.width),
                    Mathf.Clamp(targetScreenPos.y, 0, Screen.height),
                    arCamera.nearClipPlane + 0.1f);

                transform.position = arCamera.ScreenToWorldPoint(edgePoint);
            }
        }
    }
}