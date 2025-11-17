using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace GeospatialTesting
{
    public class GeospatialTestManager : MonoBehaviour
    {
        [Header("UI Elements")]
        public Button alignButton;
        public GameObject joystickControls;
        public TMP_Text infoText;

        private GameState _currentState;

        void Start()
        {
            if (alignButton != null)
            {
                alignButton.onClick.AddListener(OnAlignButtonPressed);
            }

            MessageBus.Subscribe<GameStateChanged>(OnGameStateChanged);

            ChangeState(GameState.Testing);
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
        }

        void EnterAlignmentMode()
        {
            joystickControls.SetActive(false);
            infoText.text = "ALIGNMENT MODE: Model will be positioned automatically. Press Back to return to testing.";
        }

        void OnAlignButtonPressed()
        {
            ChangeState(GameState.Alignment);
        }
    }
}
