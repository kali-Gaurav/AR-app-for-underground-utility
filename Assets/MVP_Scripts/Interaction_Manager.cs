// In file: Assets/MVP_Scripts/Interaction_Manager.cs
using UnityEngine;

public class Interaction_Manager : MonoBehaviour
{
    public Camera arCamera;
    public UI_Manager uiManager; // To display the name of the tapped object

    void Update()
    {
        if (arCamera == null) return; // Don't do anything if the camera isn't set

        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            HandleInteraction(Input.GetTouch(0).position);
        }
        // Also handle mouse clicks for testing in the editor
        if (Input.GetMouseButtonDown(0))
        {
            HandleInteraction(Input.mousePosition);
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
