using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>Displays normalized audio slider values; does not own or save settings.</summary>
    [DisallowMultipleComponent]
    public sealed class BlueSettingsValueLabel : MonoBehaviour
    {
        [SerializeField] private Slider slider;
        [SerializeField] private TMP_Text label;

        public void Setup(Slider source, TMP_Text display) { slider = source; label = display; Refresh(); }
        private void OnEnable()
        {
            if (slider != null) slider.onValueChanged.AddListener(OnChanged);
            Refresh();
        }
        private void OnDisable()
        {
            if (slider != null) slider.onValueChanged.RemoveListener(OnChanged);
        }
        private void OnChanged(float value) => Refresh();
        public void Refresh()
        {
            if (slider == null || label == null) return;
            float range = slider.maxValue - slider.minValue;
            float fraction = range > 0.00001f ? (slider.value - slider.minValue) / range : 0f;
            label.text = Mathf.RoundToInt(fraction * 100f) + "%";
        }
    }
}
