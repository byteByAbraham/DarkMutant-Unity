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

        [Header("Colores")]
        [SerializeField] private Color activeText = Color.white;
        [SerializeField] private Color idleText = new Color(.88f, .92f, .95f, 1);
        [SerializeField] private Color activeIcon = new Color(.76f, 1, 1, 1);
        [SerializeField] private Color idleIcon = new Color(.47f, .84f, .98f, 1);

        public void SetSelected(bool selected)
        {
            if (selectedFill != null) selectedFill.enabled = selected;
            if (idleFill != null) idleFill.enabled = !selected;
            if (idleBorder != null) idleBorder.enabled = !selected;
            if (label != null) label.color = selected ? activeText : idleText;
            if (icon != null) icon.color = selected ? activeIcon : idleIcon;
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
