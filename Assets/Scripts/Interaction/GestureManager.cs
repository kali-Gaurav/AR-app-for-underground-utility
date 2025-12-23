// Assets/Scripts/Interaction/GestureManager.cs
using UnityEngine;
using UnityEngine.InputSystem;

namespace BTP.Interaction
{
    public class GestureManager : MonoBehaviour
    {
        public Transform modelToManipulate;
        public float scaleSpeed = 0.1f;
        public float rotationSpeed = 0.1f;

        private InputAction touch0Contact;
        private InputAction touch1Contact;
        private InputAction touch0Position;
        private InputAction touch1Position;
        private bool isManipulating;

        private void Awake()
        {
            var playerInput = GetComponent<PlayerInput>();
            if (playerInput == null)
            {
                Debug.LogError("PlayerInput component not found on this GameObject.");
                return;
            }

            touch0Contact = playerInput.actions["Touch0Contact"];
            touch1Contact = playerInput.actions["Touch1Contact"];
            touch0Position = playerInput.actions["Touch0Position"];
            touch1Position = playerInput.actions["Touch1Position"];
        }

        private void OnEnable()
        {
            touch0Contact.Enable();
            touch1Contact.Enable();
            touch0Position.Enable();
            touch1Position.Enable();
        }

        private void OnDisable()
        {
            touch0Contact.Disable();
            touch1Contact.Disable();
            touch0Position.Disable();
            touch1Position.Disable();
        }

        private void Update()
        {
            if (modelToManipulate == null)
            {
                return;
            }

            bool touch0Pressed = touch0Contact.ReadValue<float>() > 0;
            bool touch1Pressed = touch1Contact.ReadValue<float>() > 0;

            if (touch0Pressed && touch1Pressed)
            {
                if (!isManipulating)
                {
                    isManipulating = true;
                }

                Vector2 touch0PrevPos = touch0Position.ReadValue<Vector2>() - touch0Position.ReadValue<Vector2>();
                Vector2 touch1PrevPos = touch1Position.ReadValue<Vector2>() - touch1Position.ReadValue<Vector2>();

                float prevMagnitude = (touch0PrevPos - touch1PrevPos).magnitude;
                float currentMagnitude = (touch0Position.ReadValue<Vector2>() - touch1Position.ReadValue<Vector2>()).magnitude;
                float difference = currentMagnitude - prevMagnitude;

                // Scale
                modelToManipulate.localScale += Vector3.one * difference * scaleSpeed * Time.deltaTime;

                // Rotation
                Vector2 prevDir = (touch1PrevPos - touch0PrevPos).normalized;
                Vector2 currDir = (touch1Position.ReadValue<Vector2>() - touch0Position.ReadValue<Vector2>()).normalized;
                float angle = Vector2.SignedAngle(prevDir, currDir);
                modelToManipulate.Rotate(Vector3.up, angle * rotationSpeed * Time.deltaTime, Space.World);
            }
            else
            {
                isManipulating = false;
            }
        }
    }
}