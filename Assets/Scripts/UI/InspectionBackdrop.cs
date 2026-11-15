using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>Viñeta de UI sin texturas ni materiales adicionales.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class InspectionBackdrop : MaskableGraphic
    {
        [SerializeField, Range(0, 1)] private float centerOpacity = .28f;
        [SerializeField, Range(0, 1)] private float edgeOpacity = .98f;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            const int columns = 24, rows = 16;
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= columns; x++)
                {
                    float u = x / (float)columns, v = y / (float)rows;
                    float d = Mathf.Clamp01(new Vector2((u - .56f) * 1.9f, (v - .5f) * 1.8f).magnitude);
                    Color c = color;
                    c.a *= Mathf.Lerp(centerOpacity, edgeOpacity, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, .9f, d)));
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
