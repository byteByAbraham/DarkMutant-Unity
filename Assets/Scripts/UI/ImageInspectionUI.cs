using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DarkMutant
{
    /// <summary>Visor del Canvas de la escena; conserva el sprite y el estado de lectura.</summary>
    [DisallowMultipleComponent]
    public sealed class ImageInspectionUI : MonoBehaviour
    {
        [Header("Inspector de imágenes")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Image picture;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private Button closeButton;

        private static ImageInspectionUI instance;
        private bool visible;
        private int openedFrame;

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            Hide();
        }

        private void OnEnable()
        {
            instance = this;
            GameStateManager.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            GameStateManager.StateChanged -= OnStateChanged;
            if (instance == this) instance = null;
            Hide();
        }

        public static bool Show(Sprite sprite, string title)
        {
            GameStateManager manager = GameStateManager.Instance;
            if (sprite == null || manager == null || manager.State != GameState.Playing) return false;
            if (instance == null) instance = FindAnyObjectByType<ImageInspectionUI>();
            if (instance == null || !instance.isActiveAndEnabled || instance.panel == null ||
                instance.picture == null || instance.titleLabel == null || instance.closeButton == null) return false;
            if (!manager.OpenReading()) return false;
            instance.picture.sprite = sprite;
            instance.picture.preserveAspect = true;
            instance.titleLabel.text = string.IsNullOrWhiteSpace(title) ? "Imagen" : title;
            instance.openedFrame = Time.frameCount;
            instance.visible = true;
            instance.panel.transform.SetAsLastSibling();
            instance.panel.SetActive(true);
            return true;
        }

        private void Update()
        {
            // La pulsación que abre el visor no debe cerrarlo en ese mismo fotograma.
            if (!visible || Time.frameCount <= openedFrame) return;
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
            if (!visible) return;
            GameStateManager manager = GameStateManager.Instance;
            if (manager != null && manager.State == GameState.Reading) manager.CloseReading();
            else Hide();
        }

        private void Hide()
        {
            visible = false;
            if (panel != null) panel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            if (instance == this) instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;
    }
}
