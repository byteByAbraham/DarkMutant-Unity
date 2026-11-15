using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>Haz de linterna con nucleo brillante, caida suave y tinte calido sobre la superficie del boton.</summary>
    [AddComponentMenu("UI/Dark Mutant/Menu Flashlight Beam")]
    public sealed class MenuFlashlightGraphic : MaskableGraphic
    {
        [SerializeField] private Vector2 originOffset = new Vector2(104f, 0f);
        [SerializeField, Range(-90f, 90f)] private float direction;
        [SerializeField, Range(1f, 100f)] private float reachPercent = 100f;
        [SerializeField, Min(0f)] private float sourceHeight = 16f;
        [SerializeField, Min(0f)] private float openingDistance = 80f;
        [SerializeField, Range(0.1f, 2f)] private float heightMultiplier = 1f;
        [SerializeField, Range(0f, 1f)] private float intensity = 1f;
        [SerializeField, Range(0f, 1f)] private float sourceBrightness = 0.38f;
        [SerializeField, Range(0f, 1f)] private float endBrightness = 0.23f;
        [SerializeField, Range(0f, 1f)] private float edgeSoftness = 0.35f;
        [SerializeField, Min(0f)] private float endFadeDistance = 144f;

        [Header("Calidad visual")]
        [SerializeField] private Color warmTint = new Color(1f, 0.93f, 0.80f, 1f);
        [SerializeField, Range(0.5f, 4f)] private float lengthFalloff = 1.6f;
        [SerializeField, Range(0f, 1f)] private float coreStrength = 0.5f;

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            sourceHeight = Mathf.Max(0f, sourceHeight);
            openingDistance = Mathf.Max(0f, openingDistance);
            endFadeDistance = Mathf.Max(0f, endFadeDistance);
            SetVerticesDirty();
        }
#endif

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect bounds = rectTransform.rect;
            float lensX = bounds.xMin + originOffset.x;
            float centerY = bounds.center.y + originOffset.y;
            float halfHeight = bounds.height * 0.5f * heightMultiplier;
            float length = Mathf.Max(0f, bounds.xMax - lensX) * reachPercent * 0.01f;
            if (length <= 0f || intensity <= 0f) return;

            float radians = direction * Mathf.Deg2Rad;
            Vector2 forward = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            Vector2 up = new Vector2(-forward.y, forward.x);
            Vector2 origin = new Vector2(lensX, centerY);
            Color baseColor = color * warmTint;
            float edgePower = 0.6f + edgeSoftness * 3f;

            const int columns = 64;
            const int rows = 32;
            for (int x = 0; x <= columns; x++)
            {
                float t = (float)x / columns;
                float distance = length * t;
                float opening = openingDistance > 0f ? Mathf.Clamp01(distance / openingDistance) : 1f;
                float spread = Mathf.Lerp(sourceHeight * 0.5f, halfHeight, opening);
                float endFade = endFadeDistance > 0f ? Mathf.Clamp01((length - distance) / endFadeDistance) : 1f;
                float longitudinal = endBrightness + (sourceBrightness - endBrightness) * Mathf.Pow(1f - t, lengthFalloff);
                float strength = intensity * longitudinal * Mathf.SmoothStep(0f, 1f, endFade);

                for (int y = 0; y <= rows; y++)
                {
                    float v = 2f * y / rows - 1f;
                    float bell = Mathf.Pow(Mathf.Clamp01(1f - v * v), edgePower);
                    float core = 1f + coreStrength * Mathf.Exp(-8f * v * v) * (1f - t);
                    Color tint = baseColor;
                    tint.a = Mathf.Clamp01(baseColor.a * strength * bell * core);
                    Vector2 position = origin + forward * distance + up * (v * spread);
                    mesh.AddVert(new Vector3(position.x, position.y, 0f), tint, Vector2.zero);
                    if (x == columns || y == rows) continue;
                    int index = x * (rows + 1) + y;
                    mesh.AddTriangle(index, index + 1, index + rows + 1);
                    mesh.AddTriangle(index + 1, index + rows + 2, index + rows + 1);
                }
            }
        }
    }
}