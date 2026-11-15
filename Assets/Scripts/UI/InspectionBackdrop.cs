using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>Fondos de UI con viñeta o desvanecido lateral, sin texturas adicionales.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class InspectionBackdrop : MaskableGraphic
    {
        public enum BackdropStyle
        {
            [InspectorName("Viñeta")] Vignette,
            [InspectorName("Desvanecido lateral")] LeftFade
        }

        [SerializeField] private BackdropStyle style;
        [SerializeField, Range(0, 1)] private float centerOpacity = .28f;
        [SerializeField, Range(0, 1)] private float edgeOpacity = .98f;
        [Header("Desvanecido lateral")]
        [Tooltip("Fracción del ancho donde empieza a desaparecer el fondo: 0.4 = 40 %.")]
        [SerializeField, Range(0, 1)] private float fadeStart = .4f;
        [Tooltip("Fracción del ancho donde el fondo ya es transparente: 0.62 = 62 %.")]
        [SerializeField, Range(0, 1)] private float fadeEnd = .62f;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            int columns = style == BackdropStyle.LeftFade ? 64 : 24;
            int rows = style == BackdropStyle.LeftFade ? 1 : 16;
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= columns; x++)
                {
                    float u = x / (float)columns, v = y / (float)rows;
                    Color c = color;
                    if (style == BackdropStyle.LeftFade)
                    {
                        float end = Mathf.Max(fadeStart + .001f, fadeEnd);
                        c.a *= 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(fadeStart, end, u));
                    }
                    else
                    {
                        float d = Mathf.Clamp01(new Vector2((u - .56f) * 1.9f, (v - .5f) * 1.8f).magnitude);
                        c.a *= Mathf.Lerp(centerOpacity, edgeOpacity, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, .9f, d)));
                    }
                    vh.AddVert(new Vector3(r.xMin + r.width * u, r.yMin + r.height * v), c, new Vector2(u, v));
                }
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    int i = y * (columns + 1) + x;
                    vh.AddTriangle(i, i + columns + 1, i + 1);
                    vh.AddTriangle(i + 1, i + columns + 1, i + columns + 2);
                }
        }
    }
}
