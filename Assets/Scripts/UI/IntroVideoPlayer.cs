using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

namespace DarkMutant
{
    /// <summary>Reproduce la introduccion usando el overlay y los recursos guardados en la escena.</summary>
    [DisallowMultipleComponent]
    public sealed class IntroVideoPlayer : MonoBehaviour
    {
        [Header("Referencias de la escena")]
        [SerializeField] private VideoPlayer player;
        [SerializeField] private RawImage screen;
        [SerializeField] private Button skipButton;
        [SerializeField] private AspectRatioFitter aspectFitter;

        [Header("Preparacion y encuadre")]
        [Tooltip("Tiempo maximo de espera antes de continuar al juego si el video no se prepara.")]
        [SerializeField, Min(3f)] private float prepareTimeout = 15f;
        [Tooltip("Ajusta Aspect Ratio al clip asignado. Desactivalo para configurar el encuadre manualmente.")]
        [SerializeField] private bool fitVideoAspect = true;

        private Action onComplete;
        private GameObject returnSelection;
        private bool playing;
        private bool prepared;
        private int startFrame;

        public bool IsPlaying => playing;
        public bool HasClip => player != null && player.clip != null;

        public bool TryPlay(Action completed, GameObject selectionAfterPlayback = null)
        {
            if (playing) return false;
            if (!HasClip || screen == null || player.targetTexture == null)
            {
                Debug.LogError("[DarkMutant] Asigna Video Player, su clip y Render Texture, y la imagen del IntroVideoOverlay.", this);
                return false;
            }

            onComplete = completed;
            returnSelection = selectionAfterPlayback != null ? selectionAfterPlayback
                : EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            playing = true;
            prepared = false;
            startFrame = Time.frameCount;
            player.prepareCompleted += OnPrepared;
            player.loopPointReached += OnFinishedPlaying;
            player.errorReceived += OnVideoError;
            if (skipButton != null) skipButton.onClick.AddListener(Finish);
            gameObject.SetActive(true);

            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            screen.texture = player.targetTexture;
            if (fitVideoAspect && aspectFitter != null && player.clip.height > 0)
                aspectFitter.aspectRatio = (float)player.clip.width / player.clip.height;

            // La textura es un asset persistente: limpiar el ultimo fotograma al reutilizarlo.
            RenderTexture target = player.targetTexture;
            if (!target.IsCreated()) target.Create();
            RenderTexture previous = RenderTexture.active;
            try
            {
                RenderTexture.active = target;
                GL.Clear(false, true, Color.black);
            }
            finally { RenderTexture.active = previous; }

            if (skipButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(skipButton.gameObject);
            player.Prepare();
            if (playing) StartCoroutine(WaitForPrepare());
            return true;
        }

        private IEnumerator WaitForPrepare()
        {
            float elapsed = 0f;
            while (playing && !prepared && elapsed < Mathf.Max(3f, prepareTimeout))
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            if (playing && !prepared)
            {
                Debug.LogWarning("[DarkMutant] Tiempo de preparacion del video agotado. Se inicia el juego.", this);
                Finish();
            }
        }

        private void OnPrepared(VideoPlayer source)
        {
            if (!playing) return;
            prepared = true;
            source.Play();
        }

        private void OnFinishedPlaying(VideoPlayer source) => Finish();

        private void OnVideoError(VideoPlayer source, string message)
        {
            if (!playing) return;
            Debug.LogError("[DarkMutant] No se pudo reproducir la introduccion: " + message, this);
            Finish();
        }

        private void Update()
        {
            if (!playing || Time.frameCount == startFrame) return;
            bool skip = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            var gamepad = UnityEngine.InputSystem.Gamepad.current;
            skip = (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                || (gamepad != null && (gamepad.buttonEast.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame));
#elif ENABLE_LEGACY_INPUT_MANAGER
            skip = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space);
#endif
            if (skip) Finish();
        }

        private void Finish()
        {
            if (!playing) return;
            Action callback = onComplete;
            CancelWithoutStarting();
            callback?.Invoke();
        }

        public void CancelWithoutStarting()
        {
            ResetPlayback();
            gameObject.SetActive(false);
        }

        private void ResetPlayback()
        {
            bool restoreFocus = playing;
            playing = false;
            prepared = false;
            onComplete = null;
            StopAllCoroutines();
            if (skipButton != null) skipButton.onClick.RemoveListener(Finish);
            if (player != null)
            {
                player.prepareCompleted -= OnPrepared;
                player.loopPointReached -= OnFinishedPlaying;
                player.errorReceived -= OnVideoError;
                player.Stop();
            }
            if (restoreFocus && EventSystem.current != null)
            {
                if (returnSelection != null && returnSelection.activeInHierarchy)
                    EventSystem.current.SetSelectedGameObject(returnSelection);
                else if (skipButton != null && EventSystem.current.currentSelectedGameObject == skipButton.gameObject)
                    EventSystem.current.SetSelectedGameObject(null);
            }
            returnSelection = null;
        }

        private void OnDisable() => ResetPlayback();
    }
}
