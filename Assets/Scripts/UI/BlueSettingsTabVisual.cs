using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DarkMutant
{
    /// <summary>Visual-only state, called by SettingsCanvas without modifying its navigation logic.</summary>
    [DisallowMultipleComponent]
    public sealed class BlueSettingsTabVisual : MonoBehaviour
    {
        [SerializeField] private Image indicator;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image icon;
        [SerializeField] private Image background;
        private static readonly Color Active = new Color(.15f, .70f, 1f, .95f);
        private static readonly Color Idle = new Color(.37f, .59f, .71f, .7f);

        public void SetSelected(bool selected)
        {
            if (indicator != null) indicator.enabled = selected;
            if (label != null) label.color = selected ? Color.white : new Color(.61f, .76f, .84f, 1f);
            if (icon != null) icon.color = selected ? Active : Idle;
            if (background != null) background.color = selected
                ? new Color(.025f, .12f, .19f, .84f)
                : new Color(.012f, .035f, .055f, .74f);
        }

        public void Configure(Image marker, TMP_Text text, Image graphic, Image bg)
        {
            indicator = marker; label = text; icon = graphic; background = bg;
        }
    }
}
