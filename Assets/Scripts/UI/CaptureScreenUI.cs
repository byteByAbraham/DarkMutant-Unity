
using UnityEngine;

namespace DarkMutant
{
    public class CaptureScreenUI : MonoBehaviour
    {
        [SerializeField] private GameObject capturePanel;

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
            if (capturePanel != null)
                capturePanel.SetActive(state == GameState.Captured);
        }

        public void Retry()
        {
            if (GameStateManager.Instance == null) return;
            if (GameStateManager.Instance.State != GameState.Captured) return;
            if (CheckpointManager.Instance == null) return;

            CheckpointManager.Instance.Retry();
        }
    }
}