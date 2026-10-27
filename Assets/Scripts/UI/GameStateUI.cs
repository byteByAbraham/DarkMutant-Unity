using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DarkMutant
{
    public class GameStateUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject capturedPanel;

        [Header("Pause buttons")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button quitButton;

        [Header("Captured buttons")]
        [SerializeField] private Button retryButton;
        [SerializeField] private Button capturedQuitButton;

        private void Awake()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(OnResume);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuit);
            if (retryButton != null) retryButton.onClick.AddListener(OnRetry);
            if (capturedQuitButton != null) capturedQuitButton.onClick.AddListener(OnQuit);
        }

        private void OnEnable()
        {
            GameStateManager.StateChanged += OnStateChanged;

            if (GameStateManager.Instance != null)
                OnStateChanged(GameStateManager.Instance.State);
        }

        private void OnDisable()
        {
            GameStateManager.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged(GameState state)
        {
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (capturedPanel != null) capturedPanel.SetActive(state == GameState.Captured);
        }

        public void OnResume()
        {
            if (GameStateManager.Instance != null)
                GameStateManager.Instance.Resume();
        }

        public void OnRetry()
        {
            if (CheckpointManager.Instance != null)
                CheckpointManager.Instance.Retry();
        }

        public void OnQuit()
        {
            Time.timeScale = 1f;
            Application.Quit();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private void OnDestroy()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(OnResume);
            if (quitButton != null) quitButton.onClick.RemoveListener(OnQuit);
            if (retryButton != null) retryButton.onClick.RemoveListener(OnRetry);
            if (capturedQuitButton != null) capturedQuitButton.onClick.RemoveListener(OnQuit);
        }
    }
}