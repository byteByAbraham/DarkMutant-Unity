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
        public bool LoadScene(string scene)
        {
            if (loading) return false;
            if (!Application.CanStreamedLevelBeLoaded(scene)) return false;
            StartCoroutine(Transition(scene));
            return true;
        }
        private IEnumerator Transition(string scene)
        {
            loading = true;
            Time.timeScale = 1f;
            if (fadeGroup != null) fadeGroup.blocksRaycasts = true;
            yield return FadeTo(1f);
            if (loadingText != null) loadingText.gameObject.SetActive(true);
            arrivingFromTransition = true;
            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            if (op == null)
            {
                arrivingFromTransition = false;
                loading = false;
                yield return FadeTo(0f);
                yield break;
            }
            while (!op.isDone) yield return null;
        }
        [ContextMenu("Depuración / Probar fade (Play Mode)")]
        private void TestFade()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Prueba el fade en Play Mode."); return; }
            if (fadeGroup == null) { Debug.LogWarning("SceneFader: falta asignar Fade Group."); return; }
            if (loading) return;
            StartCoroutine(FadePreview());
        }

        private IEnumerator FadePreview()
        {
            loading = true;
            yield return FadeTo(1f);
            yield return new WaitForSecondsRealtime(0.65f);
            yield return FadeTo(0f);
            loading = false;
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