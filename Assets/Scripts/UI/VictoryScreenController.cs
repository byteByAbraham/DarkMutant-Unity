using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    public sealed class VictoryScreenController : MonoBehaviour
    {
        [Header("Paneles")]
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject creditsPanel;
        [Header("Botones")]
        [SerializeField] private Button showCreditsButton;
        [SerializeField] private Button returnMenuButton;
        [SerializeField] private Button closeCreditsButton;
        [Header("Feedback")]
        [SerializeField] private TMP_Text statusText;

        private void Awake()
        {
            if (showCreditsButton != null) showCreditsButton.onClick.AddListener(ShowCredits);
            if (returnMenuButton != null) returnMenuButton.onClick.AddListener(ReturnToMenu);
            if (closeCreditsButton != null) closeCreditsButton.onClick.AddListener(CloseCredits);
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(false);
        }

        private void OnEnable()
        {
            GameStateManager.StateChanged += OnStateChanged;
            OnStateChanged(GameStateManager.Instance != null
                ? GameStateManager.Instance.State : GameState.Playing);
        }

        private void OnDisable()
        {
            GameStateManager.StateChanged -= OnStateChanged;
        }

        private void OnDestroy()
        {
            if (showCreditsButton != null) showCreditsButton.onClick.RemoveListener(ShowCredits);
            if (returnMenuButton != null) returnMenuButton.onClick.RemoveListener(ReturnToMenu);
            if (closeCreditsButton != null) closeCreditsButton.onClick.RemoveListener(CloseCredits);
        }

        private void OnStateChanged(GameState state)
        {
            bool won = state == GameState.Victory;
            if (victoryPanel != null) victoryPanel.SetActive(won);
            if (!won && creditsPanel != null) creditsPanel.SetActive(false);
            if (statusText != null) statusText.text = string.Empty;
        }

        public void ShowCredits()
        {
            if (GameStateManager.Instance == null || GameStateManager.Instance.State != GameState.Victory) return;
            if (creditsPanel == null) return;
            creditsPanel.SetActive(true);
            creditsPanel.transform.SetAsLastSibling();
        }

        public void CloseCredits()
        {
            if (creditsPanel != null) creditsPanel.SetActive(false);
        }

        public void ReturnToMenu()
        {
            if (GameStateManager.Instance == null || GameStateManager.Instance.State != GameState.Victory) return;
            if (!GameFlow.ReturnToMenu(out string error))
            {
                string feedback = string.IsNullOrEmpty(error) ? "No se pudo volver al menú principal." : error;
                Debug.LogWarning("[DarkMutant] " + feedback);
                if (statusText != null) statusText.text = feedback;
            }
        }

        [ContextMenu("Depuración / Activar victoria (solo Play Mode)")]
        public void DebugTriggerVictory()
        {
            if (!Application.isPlaying) return;
            var manager = GameStateManager.Instance;
            if (manager != null && manager.State == GameState.Playing) manager.SetVictory();
        }
    }
}
