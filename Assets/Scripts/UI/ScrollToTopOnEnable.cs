using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>Devuelve un ScrollRect al principio cada vez que se abre el panel (lector de documentos).</summary>
    [DisallowMultipleComponent]
    public sealed class ScrollToTopOnEnable : MonoBehaviour
    {
        [SerializeField] private ScrollRect scroll;

        public void Configure(ScrollRect target) { scroll = target; }

        private void OnEnable()
        {
            if (scroll == null || scroll.content == null) return;
            scroll.StopMovement();
            Vector2 pos = scroll.content.anchoredPosition;
            pos.y = 0f;
            scroll.content.anchoredPosition = pos;
        }
    }
}
