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

        [Header("Audio del panel numerico")]
        [SerializeField] private AudioClip digitClip;
        [SerializeField] private AudioClip errorClip;
        [SerializeField, Range(0f, 1f)] private float audioVolume = 0.8f;
        [SerializeField, Range(0.5f, 2f)] private float digitPitch = 1f;
        [SerializeField, Range(0.5f, 2f)] private float errorPitch = 1f;
        [SerializeField] private AudioSource panelAudioSource;

        private string digits = "";
        private CodeLockInteractable activeLock;
        private bool opened;
        private System.Action backHandler;

        private void Awake()
        {
            backHandler = Close;
            if (panelAudioSource == null) panelAudioSource = GetComponent<AudioSource>();
            if (panelAudioSource == null) panelAudioSource = gameObject.AddComponent<AudioSource>();
            panelAudioSource.playOnAwake = false;
            panelAudioSource.loop = false;
            panelAudioSource.spatialBlend = 0f; // Sonido de interfaz 2D.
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

        private void Update()
        {
            if (!opened) return;
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            var top = new[] { kb.digit0Key, kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key, kb.digit5Key, kb.digit6Key, kb.digit7Key, kb.digit8Key, kb.digit9Key };
            var pad = new[] { kb.numpad0Key, kb.numpad1Key, kb.numpad2Key, kb.numpad3Key, kb.numpad4Key, kb.numpad5Key, kb.numpad6Key, kb.numpad7Key, kb.numpad8Key, kb.numpad9Key };
            for (int i = 0; i < 10; i++)
                if (top[i].wasPressedThisFrame || pad[i].wasPressedThisFrame) EnterDigit(i);
            if (kb.backspaceKey.wasPressedThisFrame) Erase();
            if (kb.numpadEnterKey.wasPressedThisFrame) Accept();
#elif ENABLE_LEGACY_INPUT_MANAGER
            for (int i = 0; i < 10; i++)
                if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i)) EnterDigit(i);
            if (Input.GetKeyDown(KeyCode.Backspace)) Erase();
            if (Input.GetKeyDown(KeyCode.KeypadEnter)) Accept();
#endif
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
            if (!source.CanInteract(PlayerRig.Instance, out string message))
            {
                if (!string.IsNullOrWhiteSpace(message)) GameEvents.ShowMessage(message);
                return;
            }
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
            PlayPanelSound(digitClip, digitPitch);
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
                PlayPanelSound(errorClip, errorPitch);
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
                PlayPanelSound(errorClip, errorPitch);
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
            StopPanelSound();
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
            StopPanelSound();
        }

        private void PlayPanelSound(AudioClip clip, float pitch)
        {
            if (clip == null || panelAudioSource == null) return;
            panelAudioSource.Stop();
            panelAudioSource.clip = clip;
            panelAudioSource.pitch = pitch;
            panelAudioSource.volume = audioVolume;
            panelAudioSource.Play();
        }

        private void StopPanelSound()
        {
            if (panelAudioSource != null) panelAudioSource.Stop();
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
