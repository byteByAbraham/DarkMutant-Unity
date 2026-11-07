using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>
    /// Lluvia tenue para el fondo del menú: unas decenas de trazos verticales que caen
    /// lentamente. Se crea dentro del marco de diseño (1920x1080). Respeta "efectos reducidos".
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuRainOverlay : MonoBehaviour
    {
        [SerializeField] private Sprite streakSprite;
        [SerializeField, Min(1)] private int count = 26;
        [SerializeField] private Vector2 designSize = new Vector2(1920f, 1080f);
        [SerializeField] private Vector2 lengthRange = new Vector2(60f, 150f);
        [SerializeField] private Vector2 speedRange = new Vector2(320f, 560f);
        [SerializeField] private Vector2 alphaRange = new Vector2(0.10f, 0.42f);
        [SerializeField] private float width = 5f;
        [SerializeField] private Color tint = new Color(0.55f, 0.80f, 1f, 1f);

        private RectTransform[] streaks;
        private float[] speeds;
        private float[] lengths;
        private bool built;

        public void Configure(Sprite sprite, Vector2 size)
        {
            streakSprite = sprite;
            designSize = size;
        }

        private void Start() { Build(); }

        private void Build()
        {
            if (built || streakSprite == null) return;
            built = true;

            streaks = new RectTransform[count];
            speeds = new float[count];
            lengths = new float[count];
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("Streak", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.layer = gameObject.layer;
                RectTransform rt = (RectTransform)go.transform;
                rt.SetParent(transform, false);
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);

                Image img = go.GetComponent<Image>();
                img.sprite = streakSprite;
                img.raycastTarget = false;
                Color c = tint;
                c.a = Random.Range(alphaRange.x, alphaRange.y);
                img.color = c;

                streaks[i] = rt;
                Respawn(i, true);
            }
        }

        private void Respawn(int i, bool anywhere)
        {
            lengths[i] = Random.Range(lengthRange.x, lengthRange.y);
            speeds[i] = Random.Range(speedRange.x, speedRange.y);
            streaks[i].sizeDelta = new Vector2(width, lengths[i]);
            float x = Random.Range(0f, designSize.x);
            float y = anywhere ? Random.Range(0f, designSize.y) : -Random.Range(0f, 200f);
            streaks[i].anchoredPosition = new Vector2(x, -y);
        }

        private void Update()
        {
            if (!built) { Build(); return; }
            bool visible = !GameSettings.ReducedEffects;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (int i = 0; i < streaks.Length; i++)
            {
                if (streaks[i].gameObject.activeSelf != visible) streaks[i].gameObject.SetActive(visible);
                if (!visible) continue;

                Vector2 p = streaks[i].anchoredPosition;
                p.y -= speeds[i] * dt;
                p.x -= speeds[i] * dt * 0.02f;
                streaks[i].anchoredPosition = p;
                if (-p.y - lengths[i] > designSize.y) Respawn(i, false);
            }
        }
    }
}
