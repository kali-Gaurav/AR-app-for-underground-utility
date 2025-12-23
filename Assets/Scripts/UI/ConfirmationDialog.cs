// Assets/Scripts/UI/ConfirmationDialog.cs
using System;
using UnityEngine;
using UnityEngine.UI;

namespace BTP.UI
{
    public class ConfirmationDialog : MonoBehaviour
    {
        public Text messageText;
        public Button confirmButton;
        public Button cancelButton;

        private Action onConfirm;

        public void Show(string message, Action onConfirm)
        {
            this.onConfirm = onConfirm;
            messageText.text = message;
            gameObject.SetActive(true);
        }

        private void Start()
        {
            confirmButton.onClick.AddListener(OnConfirm);
            cancelButton.onClick.AddListener(OnCancel);
        }

        private void OnConfirm()
        {
            onConfirm?.Invoke();
            gameObject.SetActive(false);
        }

        private void OnCancel()
        {
            gameObject.SetActive(false);
        }
    }
}