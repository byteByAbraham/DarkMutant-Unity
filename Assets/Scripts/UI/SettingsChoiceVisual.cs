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

        public void Configure(Image borderImage, Image fillImage, TMP_Text text)
        {
            border = borderImage;
            fill = fillImage;
            label = text;
        }

        public void SetSelected(bool selected)
        {
            if (border != null) border.color = selected ? new Color(0.45f, 0.85f, 1f, 1f) : new Color(0.23f, 0.38f, 0.51f, 1f);
            if (fill != null) fill.color = selected ? new Color(0.02f, 0.30f, 0.62f, 0.95f) : new Color(0.008f, 0.05f, 0.075f, 0.9f);
            if (label != null) label.color = selected ? Color.white : new Color(0.66f, 0.76f, 0.84f, 1f);
        }
    }
}
