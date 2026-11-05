using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    public sealed class DMConfirmCanvas : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text confirmLabel;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;

        private Action pending;
        private Action backHandler;
        public bool IsOpen => panel != null && panel.activeSelf;

        private void Awake()
        {
            backHandler = Close;
            confirmButton.onClick.AddListener(Confirm);
            cancelButton.onClick.AddListener(Close);
            panel.SetActive(false);
        }

        public void Show(string title, string message, string confirmText, Action confirmAction)
        {
            if (IsOpen) BackStackUI.Remove(backHandler);
            pending = confirmAction;
            titleText.text = title;
            messageText.text = message;
            confirmLabel.text = confirmText;
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            BackStackUI.Push(backHandler);
        }

        public void Close()
        {
            BackStackUI.Remove(backHandler);
            pending = null;
            if (panel != null) panel.SetActive(false);
        }

        private void Confirm()
        {
            Action action = pending;
            Close();
            action?.Invoke();
        }
        private void OnDisable() => BackStackUI.Remove(backHandler);
    }
}
