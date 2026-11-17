using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>
    /// Resalte de los botones de los paneles modales (confirmación, cerradura, respuestas de diálogo):
    /// el borde, el relleno y el texto pasan suavemente al estado resaltado al pasar el ratón o seleccionar
    /// con teclado/mando. Comparte un único resaltado (ratón y teclado). Usa tiempo sin escala.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ModalButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color idleBorder = Color.white;
        [SerializeField] private Color hoverBorder = Color.white;
        [SerializeField] private Color idleFill = Color.black;
        [SerializeField] private Color hoverFill = Color.black;
        [SerializeField] private Color idleText = Color.white;
        [SerializeField] private Color hoverText = Color.white;

        [Tooltip("Resaltar solo mientras el ratón esté sobre el botón, conservando el foco de navegación.")]
        [SerializeField] private bool pointerHighlightOnly;

        [Header("Haz de luz (opcional)")]
        [Tooltip("Grupo del haz guardado en la jerarquía. Su opacidad sigue el resalte del botón.")]
        [SerializeField] private CanvasGroup hoverBeam;

        private bool pointerInside;
        private Button button;
        private bool highlighted;
        private float amount;

        public void Configure(Image borderImage, Image fillImage, TMP_Text text,
            Color borderIdle, Color borderHover, Color fillIdle, Color fillHover, Color textIdle, Color textHover)
        {
            border = borderImage;
            fill = fillImage;
            label = text;
            idleBorder = borderIdle;
            hoverBorder = borderHover;
            idleFill = fillIdle;
            hoverFill = fillHover;
            idleText = textIdle;
            hoverText = textHover;
        }

        private void Awake()
        {
            button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            pointerInside = false;
            highlighted = false;
            amount = 0f;
            Apply();
        }

        private void Update()
        {
            bool available = button == null || button.IsInteractable();
            // Los botones de pausa no deben resaltarse debajo de otro panel, usen o no un haz.
            bool unobstructed = (!pointerHighlightOnly && hoverBeam == null) || BackStackUI.Count == 0;
            float target = highlighted && available && unobstructed ? 1f : 0f;
            if (Mathf.Approximately(amount, target)) return;
            amount = Mathf.MoveTowards(amount, target, Time.unscaledDeltaTime * 10f);
            Apply();
        }

        private void Apply()
        {
            if (border != null) border.color = Color.Lerp(idleBorder, hoverBorder, amount);
            if (fill != null) fill.color = Color.Lerp(idleFill, hoverFill, amount);
            if (label != null) label.color = Color.Lerp(idleText, hoverText, amount);
            if (hoverBeam != null) hoverBeam.alpha = amount;
        }

        private void OnDisable() => ClearHighlight();

        private void OnApplicationFocus(bool focused) { if (!focused) ClearHighlight(); }

        private void ClearHighlight()
        {
            pointerInside = false;
            highlighted = false;
            amount = 0;
            Apply();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button != null && !button.IsInteractable()) return;
            pointerInside = true;
            highlighted = true;
            EventSystem es = EventSystem.current;
            if (es != null) es.SetSelectedGameObject(gameObject);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
            highlighted = false;
            EventSystem es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject == gameObject) es.SetSelectedGameObject(null);
        }

        public void OnSelect(BaseEventData eventData) { highlighted = !pointerHighlightOnly || pointerInside; }
        public void OnDeselect(BaseEventData eventData) { highlighted = pointerHighlightOnly && pointerInside; }
    }
}
