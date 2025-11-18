using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.ARFoundation;
using System.Collections.Generic;

namespace GeospatialTesting
{
    public class GeospatialTestManager : MonoBehaviour
    {
        [Header("AR Components")]
        public ARRaycastManager arRaycastManager;
        public ARPlaneManager arPlaneManager;
        public GameObject modelToPlace;
        public Camera arCamera;

        [Header("UI Elements")]
        public Button alignButton;
        public GameObject joystickControls;
        public TMP_Text infoText;

        private GameState _currentState;
        private List<ARRaycastHit> _hits = new List<ARRaycastHit>();

        void Start()
        {
            if (arPlaneManager != null)
            {
                arPlaneManager.requestedDetectionMode = UnityEngine.XR.ARSubsystems.PlaneDetectionMode.Horizontal | UnityEngine.XR.ARSubsystems.PlaneDetectionMode.Vertical;
            }

            if (alignButton != null)
            {
                alignButton.onClick.AddListener(OnAlignButtonPressed);
            }

            MessageBus.Subscribe<GameStateChanged>(OnGameStateChanged);

            ChangeState(GameState.Testing);
        }

        void Update()
        {
            if (_currentState == GameState.Testing && Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                PlaceModelOnSurface(Input.GetTouch(0).position);
            }
        }

        private void PlaceModelOnSurface(Vector2 touchPosition)
        {
            if (arRaycastManager.Raycast(touchPosition, _hits, UnityEngine.XR.ARSubsystems.TrackableType.PlaneWithinPolygon))
            {
                var hitPose = _hits[0].pose;
                if (modelToPlace != null)
                {
                    modelToPlace.transform.position = hitPose.position;
                    modelToPlace.transform.rotation = hitPose.rotation;
                    modelToPlace.SetActive(true);
                    infoText.text = "TESTING MODE: Model placed. Tap to move.";
                }
            }
        }

        private void OnDestroy()
        {
            MessageBus.Unsubscribe<GameStateChanged>(OnGameStateChanged);
        }

        private void OnGameStateChanged(GameStateChanged message)
        {
            _currentState = message.NewState;

            switch (_currentState)
            {
                case GameState.Testing:
                    EnterTestingMode();
                    break;
                case GameState.Alignment:
                    EnterAlignmentMode();
                    break;
            }
        }

        private void ChangeState(GameState newState)
        {
            MessageBus.Publish(new GameStateChanged(newState));
        }

        void EnterTestingMode()
        {
            joystickControls.SetActive(true);
            infoText.text = "TESTING MODE: Tap to place model.";
            if (modelToPlace != null)
            {
                modelToPlace.SetActive(true);
            }
        }

        void EnterAlignmentMode()
        {
            infoText.text = "ALIGNMENT MODE: Aligning model to real-world coordinates.";
            if (modelToPlace != null)
            {
                modelToPlace.SetActive(false);
            }
        }

        void OnAlignButtonPressed()
        {
            ChangeState(GameState.Alignment);
        }
    }
}
