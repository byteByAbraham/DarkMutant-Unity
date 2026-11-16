using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>Confina la navegación a la ventana superior y restaura el foco al cerrarla.</summary>
    [DisallowMultipleComponent]
    public sealed class UINavigationScope : MonoBehaviour
    {
        [SerializeField] private Selectable firstSelected;
        private static readonly List<UINavigationScope> OpenScopes = new List<UINavigationScope>();
        private readonly Dictionary<Selectable, Navigation> original = new Dictionary<Selectable, Navigation>();
        private readonly List<Selectable> controls = new List<Selectable>();
        private readonly List<Selectable> hierarchyControls = new List<Selectable>();
        private Selectable[] selectableBuffer = new Selectable[32];
        private GameObject previous;
        private int signature;

        public void Configure(Selectable first) => firstSelected = first;

        private void OnEnable()
        {
            previous = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            OpenScopes.Remove(this);
            OpenScopes.Add(this);
            signature = 0;
            StartCoroutine(FocusAfterLayout());
        }

        private IEnumerator FocusAfterLayout()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            Rebuild();
            // DialogueCanvas ya selecciona su primera respuesta al generar el nodo.
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == null || !selected.activeInHierarchy || !selected.transform.IsChildOf(transform))
                Focus();
        }

        private void LateUpdate()
        {
            if (OpenScopes.Count == 0 || OpenScopes[OpenScopes.Count - 1] != this) return;
            int current = CurrentSignature();
            if (signature != current) { signature = current; Rebuild(); }
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            Selectable selectable = selected != null ? selected.GetComponent<Selectable>() : null;
            if (selected == null || !selected.activeInHierarchy || !selected.transform.IsChildOf(transform) ||
                (selectable != null && !selectable.IsInteractable())) Focus();
        }

        private void Rebuild()
        {
            controls.Clear();
            GetComponentsInChildren<Selectable>(false, hierarchyControls);
            foreach (Selectable control in hierarchyControls)
            {
                if (!control.IsActive() || !control.IsInteractable() || control.navigation.mode == Navigation.Mode.None) continue;
                if (!original.ContainsKey(control)) original.Add(control, control.navigation);
                controls.Add(control);
            }
            foreach (Selectable control in controls)
            {
                Navigation nav = new Navigation { mode = Navigation.Mode.Explicit };
                nav.selectOnUp = Nearest(control, Vector2.up);
                nav.selectOnDown = Nearest(control, Vector2.down);
                nav.selectOnLeft = Nearest(control, Vector2.left);
                nav.selectOnRight = Nearest(control, Vector2.right);
                if (control is Slider slider)
                {
                    if (slider.direction == Slider.Direction.LeftToRight || slider.direction == Slider.Direction.RightToLeft)
                        nav.selectOnLeft = nav.selectOnRight = null;
                    else nav.selectOnUp = nav.selectOnDown = null;
                }
                control.navigation = nav;
            }
            signature = CurrentSignature();
        }

        private int CurrentSignature()
        {
            int total = Selectable.allSelectableCount;
            if (total > selectableBuffer.Length)
                System.Array.Resize(ref selectableBuffer, Mathf.NextPowerOfTwo(total));
            int count = Selectable.AllSelectablesNoAlloc(selectableBuffer);
            int current = 17;
            for (int i = 0; i < count; i++)
            {
                Selectable control = selectableBuffer[i];
                if (!control.IsInteractable() || control.navigation.mode == Navigation.Mode.None ||
                    !control.transform.IsChildOf(transform)) continue;
                // El registro cambia de orden al cerrar otros paneles. La firma depende
                // de los controles de esta ventana, no de ese orden global.
                current = unchecked(current + control.GetEntityId().GetHashCode());
            }
            return current;
        }

        private Selectable Nearest(Selectable from, Vector2 direction)
        {
            RectTransform rect = (RectTransform)from.transform;
            Vector2 origin = rect.TransformPoint(rect.rect.center);
            Selectable best = null;
            float score = 0f;
            foreach (Selectable candidate in controls)
            {
                if (candidate == from) continue;
                RectTransform other = (RectTransform)candidate.transform;
                Vector2 delta = (Vector2)other.TransformPoint(other.rect.center) - origin;
                float forward = Vector2.Dot(direction, delta);
                if (forward <= 0.01f) continue;
                float value = forward / Mathf.Max(delta.sqrMagnitude, 0.01f);
                if (value > score) { score = value; best = candidate; }
            }
            return best;
        }

        private void Focus()
        {
            if (EventSystem.current == null || OpenScopes.Count == 0 || OpenScopes[OpenScopes.Count - 1] != this) return;
            Selectable target = firstSelected != null && firstSelected.IsActive() && firstSelected.IsInteractable()
                ? firstSelected : (controls.Count > 0 ? controls[0] : null);
            if (target != null) EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        private void OnDisable()
        {
            bool wasTop = OpenScopes.Count > 0 && OpenScopes[OpenScopes.Count - 1] == this;
            OpenScopes.Remove(this);
            foreach (var entry in original) if (entry.Key != null) entry.Key.navigation = entry.Value;
            original.Clear();
            controls.Clear();
            hierarchyControls.Clear();
            System.Array.Clear(selectableBuffer, 0, selectableBuffer.Length);
            if (wasTop && previous != null && previous.activeInHierarchy && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(previous);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => OpenScopes.Clear();
    }
}
