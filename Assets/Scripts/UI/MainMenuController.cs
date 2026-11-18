using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace DarkMutant
{
    /// <summary>
    /// Controla el menú principal: nueva partida, continuar, opciones, créditos y salir.
    /// Reutiliza el guardado persistente y los paneles de configuracion y confirmacion.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Botones principales")]
        [SerializeField] private Button continueButton;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button optionsButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button exitButton;

        [Header("CONTINUAR")]
        [Tooltip("Contenedor de CONTINUAR (botón + texto meta). Se oculta si no hay partida guardada.")]
        [SerializeField] private GameObject continueRoot;
        [SerializeField] private bool hideContinueWithoutSave = true;

        [Header("Textos auxiliares")]
        [SerializeField] private TMP_Text continueMetaText;
        [SerializeField] private TMP_Text statusText;

        [Header("Paneles")]
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private Button closeCreditsButton;
        [SerializeField] private SettingsCanvas settings;
        [SerializeField] private ConfirmCanvas confirm;

        [Header("Video introductorio - nueva partida")]
        [Tooltip("Overlay guardado en la jerarquia. El clip, el audio y el encuadre se editan en ese objeto.")]
        [SerializeField] private IntroVideoPlayer introPlayer;

        [Header("Introducción tipo cómic - nueva partida")]
        [Tooltip("Si está asignado, se muestra el cómic (páginas con clic) en lugar del video.")]
        [SerializeField] private IntroComic introComic;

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
            if (introPlayer != null) introPlayer.CancelWithoutStarting();
            if (introComic != null) introComic.CancelWithoutStarting();
        }

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            RefreshContinueState();
            SetStatus(string.Empty);
            StartCoroutine(SelectFirstOption());
        }

        // Deja resaltada la primera opción disponible (como en el diseño de referencia).
        private System.Collections.IEnumerator SelectFirstOption()
        {
            yield return null;
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null || eventSystem.currentSelectedGameObject != null) yield break;

            Button[] order = { continueButton, newGameButton, optionsButton, creditsButton, exitButton };
            foreach (Button candidate in order)
            {
                if (candidate == null || !candidate.gameObject.activeInHierarchy || !candidate.IsInteractable()) continue;
                eventSystem.SetSelectedGameObject(candidate.gameObject);
                yield break;
            }
        }

        private void Update()
        {
            if (introPlayer != null && introPlayer.IsPlaying) return;
            bool backPressed = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            backPressed = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            backPressed = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (backPressed) BackStackUI.TryHandleBack();

            RestoreNavigationFocus();
        }

        private void RestoreNavigationFocus()
        {
            if (BackStackUI.Count > 0) return; // hay un panel (opciones/créditos/confirmación) abierto

            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return;

            GameObject selected = eventSystem.currentSelectedGameObject;
            if (selected != null && selected.activeInHierarchy) return;
            if (!NavigationPressed()) return;

            Button[] order = { continueButton, newGameButton, optionsButton, creditsButton, exitButton };
            foreach (Button candidate in order)
            {
                if (candidate == null || !candidate.gameObject.activeInHierarchy || !candidate.IsInteractable()) continue;
                eventSystem.SetSelectedGameObject(candidate.gameObject);
                return;
            }
        }

        private static bool NavigationPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null &&
                (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame ||
                 keyboard.wKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame))
                return true;

            var gamepad = UnityEngine.InputSystem.Gamepad.current;
            return gamepad != null &&
                   (gamepad.dpad.up.wasPressedThisFrame || gamepad.dpad.down.wasPressedThisFrame ||
                    Mathf.Abs(gamepad.leftStick.y.ReadValue()) > 0.6f);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
                   Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.S) ||
                   Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.6f;
#else
            return false;
#endif
        }

        public void RefreshContinueState()
        {
            bool exists = SaveSystem.Exists;
            if (continueRoot != null) continueRoot.SetActive(exists || !hideContinueWithoutSave);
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
            if (introPlayer != null && introPlayer.IsPlaying) return;
            if (introComic != null && introComic.IsPlaying) return;

            if (SaveSystem.Exists && confirm != null)
            {
                confirm.Show(
                    "NUEVA PARTIDA",
                    "Se reiniciará el progreso guardado.\nEsta acción no se puede deshacer.",
                    "INICIAR",
                    StartNewGameInternal);
                return;
            }

            StartNewGameInternal();
        }

        private void StartNewGameInternal()
        {
            // Evita pulsaciones dobles mientras la introducción está en curso.
            if (introPlayer != null && introPlayer.IsPlaying) return;
            if (introComic != null && introComic.IsPlaying) return;

            // Comprueba la escena antes del video. No se elimina la partida guardada
            // hasta que finalice u omita la introducción.
            if (!Application.CanStreamedLevelBeLoaded(GameFlow.GameScene))
            {
                SetStatus("Añade la escena '" + GameFlow.GameScene + "' a Build Profiles > Scene List.");
                return;
            }

            // Cómic de introducción (páginas con clic y opción de omitir)
            if (introComic != null && introComic.HasPages)
            {
                SetStatus(string.Empty);
                if (introComic.TryPlay(StartGameAfterIntro, newGameButton != null ? newGameButton.gameObject : null)) return;
            }

            if (introPlayer == null)
            {
                SetStatus("Asigna IntroVideoOverlay en el MainMenuController.");
                return;
            }

            if (!introPlayer.HasClip)
            {
                Debug.LogWarning("[DarkMutant] No hay Intro Video asignado. Iniciando partida directamente.", this);
                StartGameAfterIntro();
                return;
            }

            SetStatus(string.Empty);
            if (!introPlayer.TryPlay(StartGameAfterIntro, newGameButton != null ? newGameButton.gameObject : null))
                SetStatus("Revisa las referencias de IntroVideoOverlay en el Inspector.");
        }

        private void StartGameAfterIntro()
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

            settings.Open(SettingsCanvas.Tab.Audio, RefreshContinueState);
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
            if (confirm != null)
            {
                confirm.Show(
                    "SALIR DEL JUEGO",
                    "¿Seguro que quieres abandonar\nesta sesión?",
                    "SALIR",
                    QuitApplication);
                return;
            }

            QuitApplication();
        }

        private void QuitApplication()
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
            if (introPlayer != null && introPlayer.IsPlaying) introPlayer.CancelWithoutStarting();
        }
    }
}
