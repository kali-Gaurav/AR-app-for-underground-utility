using UnityEngine;
using UnityEngine.EventSystems;

namespace GeospatialTesting
{
    public class ObjectSelector : MonoBehaviour
    {
        [Header("AR Components")]
        public Camera arCamera;

        private GameObject _lastSelectedObject = null;

        void Update()
        {
            if (arCamera == null)
            {
                Debug.LogWarning("[ObjectSelector] AR Camera is not assigned.");
                return;
            }

            if (InputManager.GetTouch(out var touchPosition))
            {
                if (!EventSystem.current.IsPointerOverGameObject())
                {
                    HandleSelection(touchPosition);
                }
            }
            else if (InputManager.GetMouse(out var mousePosition))
            {
                if (!EventSystem.current.IsPointerOverGameObject())
                {
                    HandleSelection(mousePosition);
                }
            }
        }

        void HandleSelection(Vector2 screenPosition)
        {
            Ray ray = arCamera.ScreenPointToRay(screenPosition);
            if (Physics.Raycast(ray, out var hit))
            {
                var selectable = hit.collider.GetComponent<SelectableObjectInfo>();
                if (selectable != null)
                {
                    if (_lastSelectedObject != null && _lastSelectedObject != selectable.gameObject)
                    {
                        _lastSelectedObject.GetComponent<SelectableObjectInfo>().OnDeselect();
                    }

                    selectable.OnSelect();
                    _lastSelectedObject = selectable.gameObject;
                }
                else
                {
                    if (_lastSelectedObject != null)
                    {
                        _lastSelectedObject.GetComponent<SelectableObjectInfo>().OnDeselect();
                        _lastSelectedObject = null;
                    }
                }
            }
            else
            {
                if (_lastSelectedObject != null)
                {
                    _lastSelectedObject.GetComponent<SelectableObjectInfo>().OnDeselect();
                    _lastSelectedObject = null;
                }
            }
        }
    }
}
