using UnityEngine;

namespace DarkMutant
{
    /// <summary>
    /// Mantiene un marco de diseño fijo (por defecto 1920x1080) encajado dentro del panel
    /// que lo contiene, conservando la proporción. Así el menú se ve igual que la referencia
    /// en cualquier resolución o relación de aspecto (barras de fondo en vez de deformarse).
    /// Va en un RectTransform que ocupa toda la pantalla; "frame" es su hijo de diseño.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class ReferenceFrameFitter : MonoBehaviour
    {
        [SerializeField] private RectTransform frame;
        [SerializeField] private Vector2 designSize = new Vector2(1920f, 1080f);

        private RectTransform self;
        private Vector2 lastSize = new Vector2(-1f, -1f);

        public void Configure(RectTransform target, Vector2 size)
        {
            frame = target;
            designSize = size;
            lastSize = new Vector2(-1f, -1f);
            Apply();
        }

        private void OnEnable() { Apply(); }

        private void OnRectTransformDimensionsChange() { Apply(); }

        private void LateUpdate()
        {
            if (self == null) self = transform as RectTransform;
            if (self == null) return;
            Rect r = self.rect;
            if (!Mathf.Approximately(r.width, lastSize.x) || !Mathf.Approximately(r.height, lastSize.y)) Apply();
        }

        public void Apply()
        {
            if (frame == null) return;
            if (self == null) self = transform as RectTransform;
            if (self == null) return;

            Rect r = self.rect;
            if (r.width <= 0.01f || r.height <= 0.01f || designSize.x <= 0f || designSize.y <= 0f) return;
            lastSize = new Vector2(r.width, r.height);

            float scale = Mathf.Min(r.width / designSize.x, r.height / designSize.y);
            frame.anchorMin = new Vector2(0.5f, 0.5f);
            frame.anchorMax = new Vector2(0.5f, 0.5f);
            frame.pivot = new Vector2(0.5f, 0.5f);
            frame.anchoredPosition = Vector2.zero;
            frame.sizeDelta = designSize;
            frame.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
