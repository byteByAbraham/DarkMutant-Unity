using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>
    /// Aspecto de un Toggle de configuración (caja con "SÍ" / "NO"). Solo visual: consulta
    /// el estado del Toggle cada fotograma, así también refleja SetIsOnWithoutNotify.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SettingsToggleVisual : MonoBehaviour
    {
        [SerializeField] private Toggle toggle;
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text label;
        [SerializeField] private string onText = "SÍ";
        [SerializeField] private string offText = "NO";
        [Header("Interruptor (opcional)")]
        [SerializeField] private RectTransform thumb;
        [SerializeField] private Vector2 offPosition = new Vector2(14, 0);
        [SerializeField] private Vector2 onPosition = new Vector2(40, 0);

        private static readonly Color OnBorder = new Color(0.45f, 0.85f, 1f, 1f);
        private static readonly Color OffBorder = new Color(0.23f, 0.38f, 0.51f, 1f);
        private static readonly Color OnFill = new Color(0.02f, 0.30f, 0.62f, 0.95f);
        private static readonly Color OffFill = new Color(0.008f, 0.05f, 0.075f, 0.9f);

        private int lastState = -1;

        public void Configure(Toggle target, Image borderImage, Image fillImage, TMP_Text text)
        {
            toggle = target;
            border = borderImage;
            fill = fillImage;
            label = text;
            lastState = -1;
            Refresh();
        }

        private void OnEnable() { lastState = -1; Refresh(); }

        private void Update() { Refresh(); }

        private void Refresh()
        {
            if (toggle == null) return;
            int state = toggle.isOn ? 1 : 0;
            if (state == lastState) return;
            lastState = state;
            bool on = state == 1;
            if (thumb != null)
            {
                thumb.anchoredPosition = on ? onPosition : offPosition;
                if (border != null) border.color = on ? new Color(0, .62f, .84f, 1) : new Color(.4f, .46f, .51f, 1);
                if (fill != null) fill.color = on ? new Color(.92f, .9f, .83f, 1) : new Color(.53f, .59f, .64f, 1);
            }
            else
            {
                if (border != null) border.color = on ? OnBorder : OffBorder;
                if (fill != null) fill.color = on ? OnFill : OffFill;
            }
            if (label != null)
            {
                label.text = on ? onText : offText;
                label.color = on ? Color.white : new Color(0.62f, 0.72f, 0.80f, 1f);
            }
        }
    }
}
