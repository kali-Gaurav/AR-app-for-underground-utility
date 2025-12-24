// In file: Assets/Scripts/Input/Interaction_Manager.cs
using UnityEngine;

namespace BTP.Input
{
    public class Interaction_Manager : MonoBehaviour
    {
        public Camera arCamera;
        public BTP.UI.UI_Manager uiManager; // To display the name of the tapped object

        void Update()
        {
            if (arCamera == null) return; // Don't do anything if the camera isn't set

            if (UnityEngine.Input.touchCount > 0 && UnityEngine.Input.GetTouch(0).phase == TouchPhase.Began)
            {
                HandleInteraction(UnityEngine.Input.GetTouch(0).position);
            }
            // Also handle mouse clicks for testing in the editor
            if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                HandleInteraction(UnityEngine.Input.mousePosition);
            }
        }

        private void HandleInteraction(Vector2 screenPosition)
        {
            Ray ray = arCamera.ScreenPointToRay(screenPosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                // We hit something!
                GameObject tappedObject = hit.collider.gameObject;
                Debug.Log($"Tapped on: {tappedObject.name}");

                // Display the name on the UI
                if (uiManager != null && uiManager.statusText != null)
                {
                    uiManager.statusText.text = $"Selected: {tappedObject.name}";
                }
            }
        }
    }
}