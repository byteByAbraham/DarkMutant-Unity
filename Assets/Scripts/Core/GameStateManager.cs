
using System;
using UnityEngine;

namespace DarkMutant
{
    public enum GameState
    {
        Playing,
        Paused,
        Reading,
        Captured,
        Victory
    }

    public class GameStateManager : MonoBehaviour
    {
        public static GameStateManager Instance { get; private set; }
        public static event Action<GameState> StateChanged;

        public GameState State { get; private set; } = GameState.Playing;

        private PlayerInputActions inputActions;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            inputActions = new PlayerInputActions();
        }

        private void OnEnable()
        {
            inputActions?.Session.Enable();
        }

        private void OnDisable()
        {
            inputActions?.Session.Disable();
        }

        private void Start()
        {
            ApplyState();
        }

        private void Update()
        {
            if (inputActions == null || !inputActions.Session.Pause.WasPressedThisFrame()) return;

            // Los paneles modales (opciones, confirmaciones) consumen Esc antes que la pausa.
            if (BackStackUI.TryHandleBack()) return;

            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused || State == GameState.Reading) Resume();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && State == GameState.Playing) Pause();
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused && State != GameState.Reading) return;
            SetState(GameState.Playing);
        }

        public bool OpenReading()
        {
            if (State != GameState.Playing) return false;
            SetState(GameState.Reading);
            return true;
        }

        public void CloseReading()
        {
            if (State != GameState.Reading) return;
            SetState(GameState.Playing);
        }

        public void SetCaptured()
        {
            if (State == GameState.Captured) return;
            SetState(GameState.Captured);
        }

        public void SetVictory()
        {
            if (State == GameState.Victory || State == GameState.Captured) return;
            SetState(GameState.Victory);
        }

        public void Restart()
        {
            if (State != GameState.Captured) return;
            SetState(GameState.Playing);
        }

        private void SetState(GameState newState)
        {
            if (State == newState) return;

            State = newState;
            ApplyState();
            StateChanged?.Invoke(State);
        }

        private void ApplyState()
        {
            bool playing = State == GameState.Playing;

            Time.timeScale = playing ? 1f : 0f;
            Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Time.timeScale = 1f;
            }

            inputActions?.Dispose();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            StateChanged = null;
            Instance = null;
        }
    }
}