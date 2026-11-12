using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkMutant
{
    public sealed class SceneFader : MonoBehaviour
    {
        public static SceneFader Instance { get; private set; }
        [SerializeField] private CanvasGroup fadeGroup;
        [SerializeField] private TMP_Text loadingText;
        [SerializeField] private float fadeDuration = 0.45f;
        [Header("Audio de pantalla de carga")]
        [SerializeField] private AudioClip loadingClip;
        [SerializeField, Range(0f, 1f)] private float loadingVolume = 0.8f;
        [SerializeField, Range(0.5f, 2f)] private float loadingPitch = 1f;
        [SerializeField, Min(0f)] private float minimumLoadingScreenTime = 1.5f;
        private AudioSource loadingAudioSource;
        private bool loading;
        private static bool arrivingFromTransition;

        private void Awake()
        {
            if (Instance != null && Instance != this) { enabled = false; return; }
            Instance = this;
            if (fadeGroup != null)
            {
                fadeGroup.alpha = arrivingFromTransition ? 1f : 0f;
                fadeGroup.blocksRaycasts = arrivingFromTransition;
                fadeGroup.interactable = false;
            }
            if (loadingText != null) loadingText.gameObject.SetActive(false);
        }
        private void Start()
        {
            if (arrivingFromTransition)
            {
                arrivingFromTransition = false;
                StartCoroutine(FadeTo(0f));
            }
        }
        // Reproducir el audio únicamente al cargar una partida; no al regresar al menú.
        public bool LoadScene(string scene, bool showLoadingAudio = false)
        {
            if (loading) return false;
            if (!Application.CanStreamedLevelBeLoaded(scene)) return false;
            StartCoroutine(Transition(scene, showLoadingAudio));
            return true;
        }

        private IEnumerator Transition(string scene, bool showLoadingAudio)
        {
            loading = true;
            Time.timeScale = 1f;
            if (fadeGroup != null) fadeGroup.blocksRaycasts = true;
            yield return FadeTo(1f);
            if (loadingText != null) loadingText.gameObject.SetActive(true);

            // La música empieza cuando la pantalla de carga ya está visible.
            if (showLoadingAudio) PlayLoadingSound();
            float startedAt = Time.unscaledTime;
            arrivingFromTransition = true;
            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            if (op == null)
            {
                StopLoadingSound();
                arrivingFromTransition = false;
                loading = false;
                if (loadingText != null) loadingText.gameObject.SetActive(false);
                yield return FadeTo(0f);
                yield break;
            }

            // Se evita activar la nueva escena antes de mostrar la pantalla un tiempo mínimo.
            // Es configurable; a cero no introduce una espera artificial.
            if (showLoadingAudio && fadeGroup != null)
            {
                op.allowSceneActivation = false;
                while (op.progress < 0.9f ||
                       Time.unscaledTime - startedAt < minimumLoadingScreenTime)
                    yield return null;
                op.allowSceneActivation = true;
            }
            while (!op.isDone) yield return null;
            // La fuente pertenece a esta escena y se destruye al completarse la transición.
        }

        private void PlayLoadingSound()
        {
            if (loadingClip == null) return;
            if (loadingAudioSource == null)
            {
                loadingAudioSource = gameObject.AddComponent<AudioSource>();
                loadingAudioSource.playOnAwake = false;
                loadingAudioSource.spatialBlend = 0f;
            }
            loadingAudioSource.Stop();
            loadingAudioSource.clip = loadingClip;
            loadingAudioSource.volume = loadingVolume;
            loadingAudioSource.pitch = loadingPitch;
            loadingAudioSource.loop = true;
            loadingAudioSource.Play();
        }

        private void StopLoadingSound()
        {
            if (loadingAudioSource != null) loadingAudioSource.Stop();
        }


        private IEnumerator FadeTo(float target)
        {
            if (fadeGroup == null) yield break;
            float start = fadeGroup.alpha;
            float time = 0f;
            float duration = Mathf.Max(0.01f, fadeDuration);
            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                fadeGroup.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(time / duration));
                yield return null;
            }
            fadeGroup.alpha = target;
            fadeGroup.blocksRaycasts = target > 0.99f;
        }
        private void OnDestroy() { if (Instance == this) Instance = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Instance = null; arrivingFromTransition = false; }
    }
}