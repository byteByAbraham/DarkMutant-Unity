using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace DarkMutant
{
    /// <summary>
    /// Controla el menú principal: nueva partida, continuar, opciones, créditos y salir.
    /// Reutiliza el guardado de la etapa 5 y los paneles Settings/Confirm ya conectados.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Botones principales")]
        [SerializeField] private Button continueButton;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button optionsButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button exitButton;

        [Header("Textos auxiliares")]
        [SerializeField] private TMP_Text continueMetaText;
        [SerializeField] private TMP_Text statusText;

        [Header("Paneles")]
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private Button closeCreditsButton;
        [SerializeField] private DMSettingsCanvas settings;
        [SerializeField] private DMConfirmCanvas confirm;

        private Action backCreditsHandler;

        private void Awake()
        {
            backCreditsHandler = CloseCredits;

            if (continueButton != null) continueButton.onClick.AddListener(ContinueGame);
            if (newGameButton != null) newGameButton.onClick.AddListener(NewGame);
            if (optionsButton != null) optionsButton.onClick.AddListener(OpenOptions);
            if (creditsButton != null) creditsButton.onClick.AddListener(OpenCredits);
            if (exitButton != null) exitButton.onClick.AddListener(ExitGame);
            if (closeCreditsButton != null) closeCreditsButton.onClick.AddListener(CloseCredits);

            if (creditsPanel != null) creditsPanel.SetActive(false);
        }

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            RefreshContinueState();
            SetStatus(string.Empty);
        }

        private void Update()
        {
            bool backPressed = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            backPressed = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            backPressed = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (backPressed) BackStackUI.TryHandleBack();
        }

        public void RefreshContinueState()
        {
            bool exists = SaveSystem.Exists;
            if (continueButton != null) continueButton.interactable = exists;

            if (continueMetaText == null) return;

            if (!exists)
            {
                continueMetaText.text = "SIN PARTIDA GUARDADA";
                continueMetaText.alpha = 0.72f;
                return;
            }

            if (SaveSystem.TryLoad(out SaveData data, out string error) && data != null)
            {
                string when = SaveSystem.FormatSavedAt(data);
                string scene = string.IsNullOrWhiteSpace(data.scene) ? "Escena desconocida" : data.scene;
                continueMetaText.text = string.IsNullOrWhiteSpace(when)
                    ? "ÚLTIMA PARTIDA DISPONIBLE"
                    : $"{scene}  ·  {when}";
                continueMetaText.alpha = 0.95f;
            }
            else
            {
                continueMetaText.text = string.IsNullOrWhiteSpace(error)
                    ? "NO FUE POSIBLE LEER EL GUARDADO"
                    : error.ToUpperInvariant();
                continueMetaText.alpha = 0.9f;
                if (continueButton != null) continueButton.interactable = false;
            }
        }

        public void ContinueGame()
        {
            if (!SaveSystem.Exists)
            {
                RefreshContinueState();
                SetStatus("No hay partida guardada.");
                return;
            }

            if (!GameFlow.ContinueGame(out string error))
            {
                SetStatus(string.IsNullOrWhiteSpace(error) ? "No se pudo continuar la partida." : error);
                RefreshContinueState();
                return;
            }

            SetStatus("Cargando partida...");
        }

        public void NewGame()
        {
            if (SaveSystem.Exists && confirm != null)
            {
                confirm.Show(
                    "NUEVA PARTIDA",
                    "Se reiniciará el progreso guardado actual. ¿Deseas continuar?",
                    "INICIAR",
                    StartNewGameInternal);
                return;
            }

            StartNewGameInternal();
        }

        private void StartNewGameInternal()
        {
            if (!GameFlow.StartNewGame(out string error))
            {
                SetStatus(string.IsNullOrWhiteSpace(error) ? "No se pudo iniciar una partida nueva." : error);
                return;
            }

            SetStatus("Iniciando partida nueva...");
        }

        public void OpenOptions()
        {
            if (settings == null)
            {
                SetStatus("SettingsCanvas no está asignado en el menú principal.");
                return;
            }

            settings.Open(DMSettingsCanvas.Tab.Audio, RefreshContinueState);
        }

        public void OpenCredits()
        {
            if (creditsPanel == null) return;
            BackStackUI.Remove(backCreditsHandler);
            creditsPanel.SetActive(true);
            creditsPanel.transform.SetAsLastSibling();
            BackStackUI.Push(backCreditsHandler);
        }

        public void CloseCredits()
        {
            BackStackUI.Remove(backCreditsHandler);
            if (creditsPanel != null) creditsPanel.SetActive(false);
        }

        public void ExitGame()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetStatus(string message)
        {
            if (statusText == null) return;
            statusText.text = message ?? string.Empty;
            statusText.gameObject.SetActive(!string.IsNullOrWhiteSpace(statusText.text));
        }

        private void OnDisable()
        {
            BackStackUI.Remove(backCreditsHandler);
        }
    }
}