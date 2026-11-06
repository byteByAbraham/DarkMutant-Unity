using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    public sealed class CodeLockCanvas : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text inputText;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private Button[] digitButtons = new Button[10];
        [SerializeField] private Button eraseButton;
        [SerializeField] private Button acceptButton;
        [SerializeField] private Button closeButton;

        private string digits = "";
        private CodeLockInteractable activeLock;
        private bool opened;
        private System.Action backHandler;

        private void Awake()
        {
            backHandler = Close;
            for (int i = 0; i < digitButtons.Length; i++)
            {
                int digit = i;
                if (digitButtons[i] != null) digitButtons[i].onClick.AddListener(() => EnterDigit(digit));
            }
            if (eraseButton != null) eraseButton.onClick.AddListener(Erase);
            if (acceptButton != null) acceptButton.onClick.AddListener(Accept);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (panel != null) panel.SetActive(false);
        }

        private void OnEnable() => GameStateManager.StateChanged += OnStateChanged;
        private void OnDisable()
        {
            GameStateManager.StateChanged -= OnStateChanged;
            if (backHandler != null) BackStackUI.Remove(backHandler);
        }

        public void Open(CodeLockInteractable source)
        {
            GameStateManager manager = GameStateManager.Instance;
            if (panel == null || source == null || manager == null || manager.State != GameState.Playing) return;
            if (!manager.OpenReading()) return;
            activeLock = source;
            digits = "";
            opened = true;
            if (feedbackText != null) feedbackText.text = "INTRODUCE LOS CUATRO DIGITOS";
            Refresh();
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            BackStackUI.Push(backHandler);
        }

        public void EnterDigit(int digit)
        {
            if (!opened || digit < 0 || digit > 9 || digits.Length >= 4) return;
            digits += digit.ToString();
            if (feedbackText != null) feedbackText.text = "";
            Refresh();
        }

        public void Erase()
        {
            if (!opened || digits.Length == 0) return;
            digits = digits.Substring(0, digits.Length - 1);
            if (feedbackText != null) feedbackText.text = "";
            Refresh();
        }

        public void Accept()
        {
            if (!opened) return;
            if (digits.Length != 4)
            {
                if (feedbackText != null) feedbackText.text = "NECESITAS 4 DIGITOS";
                return;
            }
            if (activeLock != null && activeLock.Submit(digits))
            {
                GameEvents.ShowMessage("Codigo correcto.");
                Close();
            }
            else
            {
                digits = "";
                if (feedbackText != null) feedbackText.text = "CODIGO INCORRECTO";
                Refresh();
            }
        }

        public void Close()
        {
            if (!opened) return;
            opened = false;
            activeLock = null;
            BackStackUI.Remove(backHandler);
            if (panel != null) panel.SetActive(false);
            GameStateManager manager = GameStateManager.Instance;
            if (manager != null && manager.State == GameState.Reading) manager.CloseReading();
        }

        private void OnStateChanged(GameState state)
        {
            if (state == GameState.Reading || !opened) return;
            opened = false;
            activeLock = null;
            BackStackUI.Remove(backHandler);
            if (panel != null) panel.SetActive(false);
        }

        private void Refresh()
        {
            if (inputText == null) return;
            string display = "";
            for (int i = 0; i < 4; i++) display += i < digits.Length ? digits[i].ToString() + "  " : "_  ";
            inputText.text = display.TrimEnd();
        }
    }
}
