using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>Fila de la lista del inventario (la instancia el propio InventoryScreen a partir de una plantilla).</summary>
    [DisallowMultipleComponent]
    public sealed class InventoryRowView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private BlueSettingsTabVisual visual;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image icon;

        public Button Button => button;
        public Image Icon => icon;
        public TMP_Text Label => label;

        public void Configure(Button rowButton, BlueSettingsTabVisual rowVisual, TMP_Text rowLabel, Image rowIcon)
        {
            button = rowButton;
            visual = rowVisual;
            label = rowLabel;
            icon = rowIcon;
        }

        public void SetSelected(bool selected)
        {
            if (visual != null) visual.SetSelected(selected);
        }
    }
}
