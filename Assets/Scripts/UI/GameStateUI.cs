using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DarkMutant
{
    public class GameStateUI : MonoBehaviour
    {
        [Header("Paneles existentes")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject capturedPanel;

        [Header("Botones originales (compatibilidad)")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button capturedQuitButton;

        [Header("Pausa")]
        [SerializeField] private Button saveButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button returnToMenuButton;
        [SerializeField] private TMP_Text saveStatusText;

        [Header("Captura")]
        [SerializeField] private Button capturedMenuButton;

        [Header("Controladores existentes en Canvas")]
        [SerializeField] private DMSettingsCanvas settings;
        [SerializeField] private DMConfirmCanvas confirm;

        private void Awake()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(OnResume);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuit);
            if (retryButton != null) retryButton.onClick.AddListener(OnRetry);
            if (capturedQuitButton != null) capturedQuitButton.onClick.AddListener(OnQuit);
            if (saveButton != null) saveButton.onClick.AddListener(OnSave);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettings);
            if (returnToMenuButton != null) returnToMenuButton.onClick.AddListener(OnReturnToMenu);
            if (capturedMenuButton != null) capturedMenuButton.onClick.AddListener(OnReturnToMenu);
        }

        private void OnEnable()
        {
            GameStateManager.StateChanged += OnStateChanged;
            if (GameStateManager.Instance != null)
                OnStateChanged(GameStateManager.Instance.State);
            else
                OnStateChanged(GameState.Playing);
        }

        private void OnDisable()
        {
            GameStateManager.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged(GameState state)
        {
            // GameStateManager es la única fuente de verdad del estado del juego.
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (state == GameState.Paused && saveStatusText != null) saveStatusText.text = string.Empty;
            if (capturedPanel != null) capturedPanel.SetActive(state == GameState.Captured);
        }

        public void OnResume()
        {
            if (settings != null && settings.IsOpen) settings.Close();
            if (GameStateManager.Instance != null)
                GameStateManager.Instance.Resume();
        }

        public void OnRetry()
        {
            if (CheckpointManager.Instance != null)
                CheckpointManager.Instance.Retry();
        }

        public void OnSave()
        {
            GameStateManager state = GameStateManager.Instance;
            if (state == null || state.State != GameState.Paused) return;

            bool saved = CheckpointManager.Instance != null
                && CheckpointManager.Instance.SaveCurrentPositionToDisk();

            if (saveStatusText != null) saveStatusText.text = saved ? "PARTIDA GUARDADA" : "ERROR AL GUARDAR";
            GameEvents.ShowMessage(saved ? "Partida guardada." : "No se pudo guardar la partida.");
            Debug.Log(saved ? "[DarkMutant] Partida guardada en posición actual." :
                "[DarkMutant] No se pudo guardar la partida.");
        }

        public void OnSettings()
        {
            if (GameStateManager.Instance == null || GameStateManager.Instance.State != GameState.Paused)
                return;
            if (settings == null)
            {
                Debug.LogWarning("[DarkMutant] SettingsCanvas no está conectado.");
                return;
            }
            settings.Open();
        }

        public void OnReturnToMenu()
        {
            GameStateManager game = GameStateManager.Instance;
            if (game == null || (game.State != GameState.Paused && game.State != GameState.Captured)) return;

            if (confirm == null)
            {
                Debug.LogWarning("[DarkMutant] ConfirmCanvas no está conectado. No se cambió de escena.");
                return;
            }
            confirm.Show("VOLVER AL MENÚ", "El progreso posterior al último guardado se perderá. ¿Quieres salir?",
                "SALIR", ReturnToMenuConfirmed);
        }

        private void ReturnToMenuConfirmed()
        {
            if (!GameFlow.ReturnToMenu(out string error))
                Debug.LogWarning("[DarkMutant] " + error);
        }

        // Sólo compatibilidad con botones antiguos; la nueva interfaz ya no usa salir de la aplicación.
        public void OnQuit()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDestroy()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(OnResume);
            if (quitButton != null) quitButton.onClick.RemoveListener(OnQuit);
            if (retryButton != null) retryButton.onClick.RemoveListener(OnRetry);
            if (capturedQuitButton != null) capturedQuitButton.onClick.RemoveListener(OnQuit);
            if (saveButton != null) saveButton.onClick.RemoveListener(OnSave);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(OnSettings);
            if (returnToMenuButton != null) returnToMenuButton.onClick.RemoveListener(OnReturnToMenu);
            if (capturedMenuButton != null) capturedMenuButton.onClick.RemoveListener(OnReturnToMenu);
        }
    }
}