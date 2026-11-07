using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DarkMutant
{
    /// <summary>
    /// Estado visual de una pestaña de configuración. SettingsCanvas lo invoca sin tocar
    /// su lógica de navegación. Seleccionada: relleno con salpicadura + borde brillante.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BlueSettingsTabVisual : MonoBehaviour
    {
        [SerializeField] private Image selectedFill;
        [SerializeField] private Image idleFill;
        [SerializeField] private Image idleBorder;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image icon;

        private static readonly Color IconActive = new Color(0.76f, 1f, 1f, 1f);
        private static readonly Color IconIdle = new Color(0.47f, 0.84f, 0.98f, 1f);

        public void SetSelected(bool selected)
        {
            if (selectedFill != null) selectedFill.enabled = selected;
            if (idleFill != null) idleFill.enabled = !selected;
            if (idleBorder != null) idleBorder.enabled = !selected;
            if (label != null) label.color = selected ? Color.white : new Color(0.88f, 0.92f, 0.95f, 1f);
            if (icon != null) icon.color = selected ? IconActive : IconIdle;
        }

        public void Configure(Image selected, Image idleBackground, Image idleOutline, TMP_Text text, Image iconImage)
        {
            selectedFill = selected;
            idleFill = idleBackground;
            idleBorder = idleOutline;
            label = text;
            icon = iconImage;
        }
    }
}
