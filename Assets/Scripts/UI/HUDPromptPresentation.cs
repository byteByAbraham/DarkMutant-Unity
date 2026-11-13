using System;
using TMPro;
using UnityEngine;

namespace DarkMutant
{
    /// <summary>Separa visualmente la tecla del aviso sin cambiar el texto que escribe PlayerInteractor.</summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class HUDPromptPresentation : MonoBehaviour, ITextPreprocessor
    {
        [SerializeField] private RectTransform keyBadge;
        [SerializeField] private RectTransform leftRule;
        [SerializeField] private RectTransform rightRule;
        private TMP_Text label;
        private ITextPreprocessor previous;
        private string lastText;

        public void Configure(RectTransform key, RectTransform left, RectTransform right)
        {
            keyBadge = key; leftRule = left; rightRule = right;
            Bind(); Refresh();
        }

        private void OnEnable() { Bind(); lastText = null; Refresh(); }
        private void LateUpdate() { if (label != null && label.text != lastText) Refresh(); }

        private void Bind()
        {
            label = GetComponent<TMP_Text>();
            if (!ReferenceEquals(label.textPreprocessor, this))
            {
                previous = label.textPreprocessor;
                label.textPreprocessor = this;
            }
        }

        public string PreprocessText(string text)
        {
            const string suffix = " - [E]";
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return text.EndsWith(suffix, StringComparison.Ordinal)
                ? text.Substring(0, text.Length - suffix.Length).TrimEnd() : text;
        }

        public void Refresh()
        {
            if (label == null) Bind();
            lastText = label.text;
            float width = Mathf.Clamp(label.GetPreferredValues(PreprocessText(lastText)).x + 4, 128, 500);
            label.rectTransform.sizeDelta = new Vector2(width, 60);
            label.rectTransform.anchoredPosition = new Vector2(40, -29);
            if (keyBadge != null) keyBadge.anchoredPosition = new Vector2(-width / 2 - 12, -29);
            float edge = (width + 80) / 2 + 77;
            if (leftRule != null) leftRule.anchoredPosition = new Vector2(-edge, -29);
            if (rightRule != null) rightRule.anchoredPosition = new Vector2(edge, -29);
        }

        private void OnDestroy()
        {
            if (label != null && ReferenceEquals(label.textPreprocessor, this)) label.textPreprocessor = previous;
        }
    }
}
