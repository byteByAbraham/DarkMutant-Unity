using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    public sealed class HUDController : MonoBehaviour
    {
        [Header("Existing gameplay HUD")]
        [SerializeField] private CanvasGroup hudGroup;
        [SerializeField] private GameObject interactionPrompt;
        [SerializeField] private Image crosshair;
        [Header("Objective banner")]
        [SerializeField] private CanvasGroup objectiveGroup;
        [SerializeField] private TMP_Text objectiveLabel;
        [SerializeField, Min(0f)] private float objectiveDisplaySeconds = 4.5f;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.35f;
        [Header("Colors")]
        [SerializeField] private Color neutralDot = new Color(.82f, .9f, 1f, .72f);
        [SerializeField] private Color interactDot = new Color(.35f, .72f, 1f, 1f);
        private Coroutine objectiveRoutine;
        private bool isPlayingState = true;
        private bool crosshairStateKnown;
        private bool lastCrosshairInteractable;

        private void OnEnable()
        {
            crosshairStateKnown = false;
            GameStateManager.StateChanged += OnGameStateChanged;
            GameProgress.ObjectiveChanged += OnObjectiveChanged;
            if (GameStateManager.Instance != null)
                OnGameStateChanged(GameStateManager.Instance.State);
            else
                OnGameStateChanged(GameState.Playing);
            if (objectiveGroup != null) objectiveGroup.alpha = 0f;
        }

        private void OnDisable()
        {
            GameStateManager.StateChanged -= OnGameStateChanged;
            GameProgress.ObjectiveChanged -= OnObjectiveChanged;
            if (objectiveRoutine != null) StopCoroutine(objectiveRoutine);
            objectiveRoutine = null;
        }

        private void Update()
        {
            if (crosshair == null) return;
            bool canInteract = isPlayingState && interactionPrompt != null && interactionPrompt.activeInHierarchy;
            if (!crosshairStateKnown || lastCrosshairInteractable != canInteract)
            {
                crosshair.color = canInteract ? interactDot : neutralDot;
                lastCrosshairInteractable = canInteract;
                crosshairStateKnown = true;
            }
        }

        private void OnValidate()
        {
            crosshairStateKnown = false;
            if (crosshair != null)
                crosshair.color = Application.isPlaying && lastCrosshairInteractable ? interactDot : neutralDot;
        }

        private void OnGameStateChanged(GameState state)
        {
            isPlayingState = state == GameState.Playing;
            if (hudGroup != null)
            {
                hudGroup.alpha = isPlayingState ? 1f : 0f;
                hudGroup.interactable = false;
                hudGroup.blocksRaycasts = false;
            }
            if (!isPlayingState && objectiveGroup != null) objectiveGroup.alpha = 0f;
        }

        private void OnObjectiveChanged(string objective)
        {
            if (objectiveRoutine != null) StopCoroutine(objectiveRoutine);
            objectiveRoutine = null;
            if (objectiveGroup != null) objectiveGroup.alpha = 0f;
            if (string.IsNullOrWhiteSpace(objective) || objectiveLabel == null || objectiveGroup == null) return;
            objectiveLabel.text = objective;
            objectiveRoutine = StartCoroutine(ShowObjective());
        }

        private IEnumerator ShowObjective()
        {
            yield return FadeObjective(1f);
            float elapsed = 0f;
            while (elapsed < objectiveDisplaySeconds)
            {
                if (!isPlayingState) { yield return null; continue; }
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return FadeObjective(0f);
            objectiveRoutine = null;
        }

        private IEnumerator FadeObjective(float to)
        {
            float from = objectiveGroup.alpha;
            float time = 0f;
            while (time < fadeSeconds)
            {
                if (!isPlayingState) { objectiveGroup.alpha = 0f; yield return null; continue; }
                time += Time.unscaledDeltaTime;
                objectiveGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(time / fadeSeconds));
                yield return null;
            }
            objectiveGroup.alpha = isPlayingState ? to : 0f;
        }
    }
}
