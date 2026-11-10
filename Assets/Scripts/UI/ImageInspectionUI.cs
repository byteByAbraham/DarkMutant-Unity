using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DarkMutant
{
    /// <summary>Visor ampliado temporal; no altera el inventario ni guarda sprites.</summary>
    public sealed class ImageInspectionUI : MonoBehaviour
    {
        private static ImageInspectionUI instance;
        private Canvas canvas;
        private Image picture;
        private RectTransform imageRect;
        private Button closeButton;
        private bool visible;

        public static bool Show(Sprite sprite, string title)
        {
            if (sprite == null || GameStateManager.Instance == null ||
                GameStateManager.Instance.State != GameState.Playing) return false;
            if (instance == null)
            {
                GameObject root = new GameObject("ImageInspectionCanvas", typeof(RectTransform));
                instance = root.AddComponent<ImageInspectionUI>();
                instance.Build();
            }
            if (!GameStateManager.Instance.OpenReading()) return false;
            instance.picture.sprite = sprite;
            instance.picture.preserveAspect = true;
            instance.visible = true;
            instance.canvas.gameObject.SetActive(true);
            return true;
        }

        private void Build()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            gameObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            gameObject.AddComponent<GraphicRaycaster>();
            RectTransform rootRect = (RectTransform)transform;
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;

            GameObject shade = new GameObject("DarkBackground", typeof(RectTransform), typeof(Image));
            shade.transform.SetParent(transform, false);
            Stretch((RectTransform)shade.transform, Vector2.zero, Vector2.one);
            shade.GetComponent<Image>().color = new Color(0.015f, 0.025f, 0.06f, 0.97f);

            GameObject imageObject = new GameObject("InspectedImage", typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(transform, false);
            imageRect = (RectTransform)imageObject.transform;
            imageRect.anchorMin = new Vector2(.08f, .08f);
            imageRect.anchorMax = new Vector2(.92f, .92f);
            imageRect.offsetMin = imageRect.offsetMax = Vector2.zero;
            picture = imageObject.GetComponent<Image>();
            picture.raycastTarget = false;

            GameObject buttonObject = new GameObject("CloseInspection", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(transform, false);
            RectTransform buttonRect = (RectTransform)buttonObject.transform;
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(.95f, .95f);
            buttonRect.sizeDelta = new Vector2(52, 52);
            buttonRect.anchoredPosition = new Vector2(-16, -16);
            buttonObject.GetComponent<Image>().color = new Color(.09f, .24f, .42f, 1);
            closeButton = buttonObject.GetComponent<Button>();
            closeButton.onClick.AddListener(Close);
            // El botón muestra una X sin depender de TMP ni de prefabs externos.
            GameObject cross = new GameObject("CloseCross", typeof(RectTransform));
            cross.transform.SetParent(buttonObject.transform, false);
            RectTransform crossRect = (RectTransform)cross.transform;
            Stretch(crossRect, Vector2.zero, Vector2.one);
            AddStroke(cross.transform, 45f);
            AddStroke(cross.transform, -45f);
            GameStateManager.StateChanged += OnStateChanged;
            gameObject.SetActive(false);
        }
        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        private static void AddStroke(Transform parent, float angle)
        {
            GameObject line = new GameObject("X", typeof(RectTransform), typeof(Image));
            line.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)line.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(25, 3);
            rect.localEulerAngles = new Vector3(0, 0, angle);
            line.GetComponent<Image>().color = Color.white;
        }
        private void Update()
        {
            if (!visible) return;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame)) Close();
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E)) Close();
#endif
        }
        private void OnStateChanged(GameState state)
        {
            if (visible && state != GameState.Reading) Hide();
        }
        public void Close()
        {
            Hide();
            if (GameStateManager.Instance != null && GameStateManager.Instance.State == GameState.Reading)
                GameStateManager.Instance.CloseReading();
        }
        private void Hide()
        {
            visible = false;
            if (canvas != null) canvas.gameObject.SetActive(false);
        }
        private void OnDestroy()
        {
            GameStateManager.StateChanged -= OnStateChanged;
            if (instance == this) instance = null;
        }
    }
}
