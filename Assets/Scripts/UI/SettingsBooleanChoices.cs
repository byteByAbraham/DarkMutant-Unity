using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>Presenta SI/NO sin sustituir el Toggle ni sus eventos existentes.</summary>
    [DisallowMultipleComponent]
    public sealed class SettingsBooleanChoices : MonoBehaviour
    {
        [SerializeField] private Toggle source;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;
        [SerializeField] private Image yesFill;
        [SerializeField] private Image noFill;
        private int lastState = -1;

        public void Configure(Toggle toggle, Button yes, Button no)
        {
            source = toggle;
            yesButton = yes;
            noButton = no;
            yesFill = yes.GetComponent<Image>();
            noFill = no.GetComponent<Image>();
            lastState = -1;
            Refresh();
        }

        private void OnEnable()
        {
            if (yesButton != null) yesButton.onClick.AddListener(SelectYes);
            if (noButton != null) noButton.onClick.AddListener(SelectNo);
            lastState = -1;
            Refresh();
        }

        private void OnDisable()
        {
            if (yesButton != null) yesButton.onClick.RemoveListener(SelectYes);
            if (noButton != null) noButton.onClick.RemoveListener(SelectNo);
        }

        private void SelectYes() { if (source != null) source.isOn = true; }
        private void SelectNo() { if (source != null) source.isOn = false; }
        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            if (source == null) return;
            int state = source.isOn ? 1 : 0;
            if (state == lastState) return;
            lastState = state;
            Color selected = new Color(0.40f, 0.63f, 0.70f, 1f);
            Color idle = new Color(0.035f, 0.075f, 0.09f, 1f);
            if (yesFill != null) yesFill.color = state == 1 ? selected : idle;
            if (noFill != null) noFill.color = state == 0 ? selected : idle;
        }
    }
}
