using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>Aspecto de un botón de opción (modo de pantalla): resalta cuando está elegido.</summary>
    [DisallowMultipleComponent]
    public sealed class SettingsChoiceVisual : MonoBehaviour
    {
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image selectedIndicator;
        [Header("Colores")]
        [SerializeField] private Color selectedBorderColor = new Color(.45f, .85f, 1, 1);
        [SerializeField] private Color idleBorderColor = new Color(.23f, .38f, .51f, 1);
        [SerializeField] private Color selectedFillColor = new Color(.02f, .30f, .62f, .95f);
        [SerializeField] private Color idleFillColor = new Color(.008f, .05f, .075f, .9f);
        [SerializeField] private Color selectedTextColor = Color.white;
        [SerializeField] private Color idleTextColor = new Color(.66f, .76f, .84f, 1);

        public void Configure(Image borderImage, Image fillImage, TMP_Text text)
        {
            border = borderImage;
            fill = fillImage;
            label = text;
        }

        public void SetSelected(bool selected)
        {
            if (border != null) border.color = selected ? selectedBorderColor : idleBorderColor;
            if (fill != null) fill.color = selected ? selectedFillColor : idleFillColor;
            if (label != null) label.color = selected ? selectedTextColor : idleTextColor;
            if (selectedIndicator != null) selectedIndicator.enabled = selected;
        }
    }
}
