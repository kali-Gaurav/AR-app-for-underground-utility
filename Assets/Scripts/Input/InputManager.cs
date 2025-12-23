using UnityEngine;
using UnityEngine.InputSystem;

namespace GeospatialTesting
{
    public class InputManager : MonoBehaviour
    {
        public static bool GetTouch(out Vector2 position)
        {
            position = Vector2.zero;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                position = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }
            return false;
        }

        public static bool GetMouse(out Vector2 position)
        {
            position = Vector2.zero;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                position = Mouse.current.position.ReadValue();
                return true;
            }
            return false;
        }
    }
}
