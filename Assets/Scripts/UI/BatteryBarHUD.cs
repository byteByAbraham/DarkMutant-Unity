using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    public sealed class BatteryBarHUD : MonoBehaviour
    {
        [SerializeField] private RectTransform fill;
        [SerializeField] private TMP_Text percentageLabel;
        [SerializeField] private Image fillImage;

        [Header("Colores")]
        [SerializeField] private Color normalColor = new Color(0.53f, 0.69f, 0.77f, 1f);
        [SerializeField] private Color lowBatteryColor = new Color(0.88f, 0.70f, 0.40f, 1f);
        [Tooltip("Porcentaje máximo que se considera batería baja.")]
        [SerializeField, Range(0f, 100f)] private float lowBatteryThreshold = 20f;

        private Flashlight flashlight;
        private float nextBindAttempt;
        private float lastPercentage = 100f;

        private void OnEnable()
        {
            ApplyColors();
            TryBind();
        }

        private void Update()
        {
            if (flashlight == null && Time.unscaledTime >= nextBindAttempt)
            {
                nextBindAttempt = Time.unscaledTime + 0.5f;
                TryBind();
            }
        }

        private void OnDisable()
        {
            if (flashlight != null)
                flashlight.BatteryChanged -= OnBatteryChanged;
            flashlight = null;
        }

        private void TryBind()
        {
            PlayerRig player = PlayerRig.Instance;
            if (player == null || player.Flashlight == null)
                return;

            if (flashlight == player.Flashlight)
                return;

            if (flashlight != null)
                flashlight.BatteryChanged -= OnBatteryChanged;

            flashlight = player.Flashlight;
            flashlight.BatteryChanged += OnBatteryChanged;
            OnBatteryChanged(flashlight.BatteryPercent);
        }

        private void OnBatteryChanged(float percentage)
        {
            lastPercentage = Mathf.Clamp(percentage, 0f, 100f);
            float amount = Mathf.Clamp01(percentage / 100f);
            if (fill != null)
            {
                // Fill ocupa la proporción horizontal de su contenedor.
                fill.anchorMin = Vector2.zero;
                fill.anchorMax = new Vector2(amount, 1f);
                fill.offsetMin = Vector2.zero;
                fill.offsetMax = Vector2.zero;
            }

            if (percentageLabel != null)
                percentageLabel.text = Mathf.CeilToInt(Mathf.Clamp(percentage, 0f, 100f)) + "%";

            ApplyColors();
        }

        private void ApplyColors()
        {
            if (fillImage != null)
                fillImage.color = lastPercentage <= lowBatteryThreshold ? lowBatteryColor : normalColor;
        }

        private void OnValidate()
        {
            lowBatteryThreshold = Mathf.Clamp(lowBatteryThreshold, 0f, 100f);
            ApplyColors();
        }
    }
}
