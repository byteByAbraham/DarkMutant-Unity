using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

namespace DarkMutant
{
    /// <summary>
    /// Overlay temporal para la introducción de Nueva partida.
    /// Se crea desde MainMenuController; no requiere una escena adicional ni un prefab.
    /// </summary>
    public sealed class IntroVideoPlayer : MonoBehaviour
    {
        private VideoPlayer player;
        private RenderTexture renderTexture;
        private Action onComplete;
        private bool finishing;
        private bool prepared;
        private float prepareTimeout;

        public static IntroVideoPlayer Play(VideoClip clip, float volume, float timeout, Action onComplete, Button buttonTemplate = null)
        {
            GameObject host = new GameObject("IntroVideoOverlay");
            IntroVideoPlayer intro = host.AddComponent<IntroVideoPlayer>();
            intro.Setup(clip, volume, timeout, onComplete, buttonTemplate);
            return intro;
        }

        private void Setup(VideoClip clip, float volume, float timeout, Action completed, Button buttonTemplate)
        {
            onComplete = completed;
            prepareTimeout = Mathf.Max(3f, timeout);
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            // Pantalla negra que bloquea todos los controles del menú de fondo.
            RectTransform backdrop = CreateRect("FondoNegro", transform);
            Stretch(backdrop);
            Image background = backdrop.gameObject.AddComponent<Image>();
            background.color = Color.black;
            background.raycastTarget = true;

            RectTransform frame = CreateRect("ImagenIntro", transform);
            Stretch(frame);
            RawImage rawImage = frame.gameObject.AddComponent<RawImage>();
            rawImage.color = Color.white;
            rawImage.raycastTarget = false;
            AspectRatioFitter fitter = frame.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = clip != null && clip.height > 0
                ? (float)clip.width / clip.height : 16f / 9f;

            // Limitamos la memoria de video a resolución Full HD.
            int width = clip != null ? (int)Mathf.Min((float)clip.width, 1920f) : 1920;
            int height = clip != null ? (int)Mathf.Min((float)clip.height, 1080f) : 1080;
            width = Mathf.Max(16, width);
            height = Mathf.Max(16, height);
            renderTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            renderTexture.name = "DarkMutant_Intro_RT";
            renderTexture.Create();
            rawImage.texture = renderTexture;

            RectTransform buttonRect = CreateRect("BotonOmitir", transform);
            // Configurar antes de Awake para que el efecto capture la posicion inicial del texto.
            buttonRect.gameObject.SetActive(false);
            buttonRect.anchorMin = new Vector2(1f, 0f);
            buttonRect.anchorMax = new Vector2(1f, 0f);
            buttonRect.pivot = new Vector2(1f, 0f);
            buttonRect.anchoredPosition = new Vector2(-48f, 42f);
            buttonRect.sizeDelta = new Vector2(340f, 62f);
            Button skipButton;
            if (buttonTemplate != null)
            {
                skipButton = Instantiate(buttonTemplate, buttonRect, false);
                skipButton.name = "OmitirIntro";
                RectTransform clonedRect = (RectTransform)skipButton.transform;
                Stretch(clonedRect);
                clonedRect.localScale = Vector3.one;
                TMP_Text menuLabel = skipButton.GetComponentInChildren<TMP_Text>(true);
                if (menuLabel != null)
                {
                    menuLabel.text = "OMITIR INTRO   <size=75%>[ESC]</size>";
                    menuLabel.rectTransform.anchoredPosition = Vector2.zero;
                }
                // Sustituir tambien los callbacks persistentes del boton original.
                skipButton.onClick = new Button.ButtonClickedEvent();
                skipButton.interactable = true;
                Navigation navigation = new Navigation { mode = Navigation.Mode.None };
                skipButton.navigation = navigation;
                skipButton.gameObject.SetActive(true);
            }
            else
            {
            Image buttonBackground = buttonRect.gameObject.AddComponent<Image>();
            buttonBackground.color = new Color(0f, 0f, 0f, 0.65f);
            skipButton = buttonRect.gameObject.AddComponent<Button>();
            skipButton.targetGraphic = buttonBackground;

            RectTransform labelRect = CreateRect("TextoOmitir", buttonRect);
            Stretch(labelRect);
            TextMeshProUGUI label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = "OMITIR INTRO   [ESC]";
            label.fontSize = 26f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.78f, 0.84f, 0.87f, 1f);
            label.raycastTarget = false;
            }
            skipButton.onClick.AddListener(Finish);
            buttonRect.gameObject.SetActive(true);

            // El EventSystem del menú ya existe; permitir pulsar el botón con gamepad.
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(skipButton.gameObject);

            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = false;
            player.source = VideoSource.VideoClip;
            player.clip = clip;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = renderTexture;
            player.audioOutputMode = VideoAudioOutputMode.Direct;
            player.SetDirectAudioVolume(0, Mathf.Clamp01(volume));
            player.prepareCompleted += OnPrepared;
            player.loopPointReached += OnFinishedPlaying;
            player.errorReceived += OnVideoError;
            player.Prepare();
            StartCoroutine(WaitForPrepare());
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private IEnumerator WaitForPrepare()
        {
            float elapsed = 0f;
            while (!prepared && !finishing && elapsed < prepareTimeout)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            if (!prepared && !finishing)
            {
                Debug.LogWarning("[DarkMutant] Tiempo de preparación del video agotado. Se inicia el juego.", this);
                Finish();
            }
        }

        private void OnPrepared(VideoPlayer source)
        {
            if (finishing) return;
            prepared = true;
            source.Play();
        }

        private void OnFinishedPlaying(VideoPlayer source) => Finish();

        private void OnVideoError(VideoPlayer source, string message)
        {
            Debug.LogError("[DarkMutant] No se pudo reproducir la introducción: " + message, this);
            Finish();
        }

        private void Update()
        {
            if (finishing) return;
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
            if (finishing) return;
            finishing = true;
            Action callback = onComplete;
            onComplete = null;
            Cleanup();
            Destroy(gameObject);
            callback?.Invoke();
        }

        public void CancelWithoutStarting()
        {
            if (finishing) return;
            finishing = true;
            onComplete = null;
            Cleanup();
            Destroy(gameObject);
        }

        private void Cleanup()
        {
            StopAllCoroutines();
            if (player != null)
            {
                player.prepareCompleted -= OnPrepared;
                player.loopPointReached -= OnFinishedPlaying;
                player.errorReceived -= OnVideoError;
                player.Stop();
                player.targetTexture = null;
            }
            if (renderTexture != null)
            {
                renderTexture.Release();
                Destroy(renderTexture);
                renderTexture = null;
            }
        }

        private void OnDestroy()
        {
            if (!finishing) Cleanup();
        }
    }
}
