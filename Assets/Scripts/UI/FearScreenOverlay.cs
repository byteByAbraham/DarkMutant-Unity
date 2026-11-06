using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>Viñeta de miedo sobre el mundo 3D pero detrás de la UI convencional.</summary>
    [DisallowMultipleComponent]
    public sealed class FearScreenOverlay : MonoBehaviour
    {
        [SerializeField] private Image vignette;
        [SerializeField, Range(0f, 1f)] private float nearOpacity = 0.40f;
        [SerializeField, Range(0f, 1f)] private float chaseOpacity = 0.78f;
        [SerializeField, Range(0f, 1f)] private float maxOpacity = 0.8f;

        private void Awake()
        {
            if (vignette == null) vignette = GetComponentInChildren<Image>(true);
            if (vignette != null) vignette.raycastTarget = false;
        }

        public void SetFear(float danger, float chase)
        {
            if (vignette == null) return;
            float alpha = Mathf.Min(maxOpacity, Mathf.Max(Mathf.Clamp01(danger) * nearOpacity,
                                                         Mathf.Clamp01(chase) * chaseOpacity));
            Color color = vignette.color;
            color.a = alpha;
            vignette.color = color;
        }

        private void OnDisable()
        {
            SetFear(0f, 0f);
        }
    }
}
