using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>
    /// Feedback visual para botones de menú de solo texto (sin fondo):
    ///  - Color: normal / resaltado / desactivado.
    ///  - Desplazamiento horizontal suave del texto al resaltar.
    ///  - Entrada escalonada (fade + deslizamiento) al abrir el menú.
    ///
    /// El ratón y el teclado/gamepad comparten UN solo estado resaltado: al pasar el
    /// puntero se selecciona el botón, y al salir se deselecciona. Así nunca hay dos
    /// opciones iluminadas a la vez.
    ///
    /// El Button debe tener Transition = None: este componente controla todo el aspecto.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class MainMenuButtonFX : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [Header("Referencias")]
        [SerializeField] private TMP_Text label;

        [Header("Resalte (opcional)")]
        [Tooltip("Grupo con el relleno texturizado/borde que aparece al resaltar la opción.")]
        [SerializeField] private CanvasGroup highlight;

        [Header("Colores")]
        [SerializeField] private Color normalColor = new Color(0.91f, 0.85f, 0.65f, 1f);
        [SerializeField] private Color hoverColor = new Color(1f, 0.74f, 0.32f, 1f);
        [SerializeField] private Color disabledColor = new Color(0.91f, 0.85f, 0.65f, 0.28f);

        [Header("Movimiento")]
        [Tooltip("Cuánto se desplaza el texto (en unidades de canvas) hacia la derecha al resaltarse.")]
        [SerializeField, Min(0f)] private float hoverShift = 16f;
        [Tooltip("Velocidad de la transición de color y desplazamiento. Más alto = más rápido.")]
        [SerializeField, Min(0.1f)] private float smoothing = 16f;

        [Header("Entrada")]
        [SerializeField] private bool playIntro = true;
        [SerializeField, Min(0f)] private float introDelay = 0.15f;
        [SerializeField, Min(0.01f)] private float introDuration = 0.55f;
        [Tooltip("Desplazamiento inicial en X (negativo = entra desde la izquierda).")]
        [SerializeField] private float introShift = -28f;

        private Button button;
        private CanvasGroup group;
        private RectTransform labelRect;
        private float baseX;
        private float currentShift;
        private float introClock;
        private bool highlighted;

        /// <summary>Configura el componente por código (lo usa el builder del Editor).</summary>
        public void Configure(TMP_Text targetLabel, Color normal, Color hover, Color disabled, float delay)
        {
            label = targetLabel;
            normalColor = normal;
            hoverColor = hover;
            disabledColor = disabled;
            introDelay = Mathf.Max(0f, delay);
        }

        /// <summary>Asigna el grupo de resalte y el desplazamiento al resaltar (lo usa el builder del Editor).</summary>
        public void ConfigureHighlight(CanvasGroup highlightGroup, float shift)
        {
            highlight = highlightGroup;
            hoverShift = Mathf.Max(0f, shift);
        }

        private void Awake()
        {
            button = GetComponent<Button>();
            group = GetComponent<CanvasGroup>();
            if (label == null) label = GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                labelRect = label.rectTransform;
                baseX = labelRect.anchoredPosition.x;
            }
        }

        private void OnEnable()
        {
            highlighted = false;
            currentShift = 0f;
            introClock = 0f;

            if (group != null) group.alpha = playIntro ? 0f : 1f;
            if (highlight != null) highlight.alpha = 0f;
            if (label != null && button != null)
                label.color = button.IsInteractable() ? normalColor : disabledColor;
        }

        private void OnDisable()
        {
            highlighted = false;
        }

        private void Update()
        {
            if (label == null || button == null || group == null) return;

            // Se limita el delta para que un hitch al cargar la escena no se "coma" la animación.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            bool interactable = button.IsInteractable();

            float intro = 1f;
            if (playIntro)
            {
                introClock += dt;
                float t = Mathf.Clamp01((introClock - introDelay) / introDuration);
                float inv = 1f - t;
                intro = 1f - inv * inv * inv; // ease-out cúbico
            }
            if (!Mathf.Approximately(group.alpha, intro)) group.alpha = intro;

            float k = 1f - Mathf.Exp(-smoothing * dt);

            if (highlight != null)
            {
                float targetAlpha = (highlighted && interactable) ? 1f : 0f;
                float nextAlpha = Mathf.Lerp(highlight.alpha, targetAlpha, k);
                if (Mathf.Abs(nextAlpha - targetAlpha) < 0.01f) nextAlpha = targetAlpha;
                highlight.alpha = nextAlpha;
            }

            float targetShift = (highlighted && interactable) ? hoverShift : 0f;
            currentShift = Mathf.Lerp(currentShift, targetShift, k);

            Color targetColor = !interactable ? disabledColor : (highlighted ? hoverColor : normalColor);
            Color next = Color.Lerp(label.color, targetColor, k);
            if (next != label.color) label.color = next;

            float x = baseX + currentShift + Mathf.Lerp(introShift, 0f, intro);
            Vector2 position = labelRect.anchoredPosition;
            if (!Mathf.Approximately(position.x, x))
            {
                position.x = x;
                labelRect.anchoredPosition = position;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button == null || !button.IsInteractable()) return;
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem != null) eventSystem.SetSelectedGameObject(gameObject);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem != null && eventSystem.currentSelectedGameObject == gameObject)
                eventSystem.SetSelectedGameObject(null);
        }

        public void OnSelect(BaseEventData eventData) => highlighted = true;

        public void OnDeselect(BaseEventData eventData) => highlighted = false;
    }
}
