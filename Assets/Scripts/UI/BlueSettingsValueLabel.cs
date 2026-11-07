using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>Muestra el valor de un slider (porcentaje o multiplicador); no guarda ajustes.</summary>
    [DisallowMultipleComponent]
    public sealed class BlueSettingsValueLabel : MonoBehaviour
    {
        [SerializeField] private Slider slider;
        [SerializeField] private TMP_Text label;
        [Tooltip("Si está activo muestra el valor real como multiplicador (1.0x) en lugar de porcentaje.")]
        [SerializeField] private bool showMultiplier;

        public void Setup(Slider source, TMP_Text display) { Setup(source, display, false); }

        public void Setup(Slider source, TMP_Text display, bool multiplier)
        {
            slider = source;
            label = display;
            showMultiplier = multiplier;
            Refresh();
        }

        private void OnEnable()
        {
            if (slider != null) slider.onValueChanged.AddListener(OnChanged);
            Refresh();
        }

        private void OnDisable()
        {
            if (slider != null) slider.onValueChanged.RemoveListener(OnChanged);
        }

        private void OnChanged(float value) { Refresh(); }

        // SettingsCanvas sincroniza con SetValueWithoutNotify (sin evento): se revisa cada fotograma.
        private float lastValue = float.NaN;

        private void LateUpdate()
        {
            if (slider == null) return;
            if (!Mathf.Approximately(slider.value, lastValue))
            {
                lastValue = slider.value;
                Refresh();
            }
        }

        public void Refresh()
        {
            if (slider == null || label == null) return;
            if (showMultiplier)
            {
                label.text = slider.value.ToString("0.0#") + "x";
                return;
            }
            float range = slider.maxValue - slider.minValue;
            float fraction = range > 0.00001f ? (slider.value - slider.minValue) / range : 0f;
            label.text = Mathf.RoundToInt(fraction * 100f) + "%";
        }
    }
}
