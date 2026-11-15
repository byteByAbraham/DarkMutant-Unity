using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    public sealed class SettingsCanvas : MonoBehaviour
    {
        public enum Tab { Audio = 0, Video = 1, Controls = 2, Accessibility = 3 }

        [Header("Ventana y navegacion")]
        [SerializeField] private GameObject root;
        [SerializeField] private GameObject[] tabs = new GameObject[3];
        [SerializeField] private Button[] tabButtons = new Button[3];
        [SerializeField] private Button closeButton;
        [Tooltip("Botones adicionales que también cierran (p. ej. el 'Esc Cerrar' del pie).")]
        [SerializeField] private Button[] extraCloseButtons = new Button[0];
        [SerializeField] private Button resetButton;
        [SerializeField] private ConfirmCanvas confirm;

        [Header("Audio")]
        [SerializeField] private Slider master;
        [SerializeField] private Slider ambient;
        [SerializeField] private Slider music;

        [Header("Video")]
        [SerializeField] private Button[] screenModeButtons = new Button[3];
        [SerializeField] private Toggle vsync;

        [Header("Controles")]
        [SerializeField] private Slider sensitivity;
        [SerializeField] private Toggle invertY;

        private bool syncing;
        private Tab current;
        private Action onClosed;
        private Action backHandler;

        public bool IsOpen => root != null && root.activeSelf;

        private void Awake()
        {
            backHandler = Close;
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (extraCloseButtons != null)
                foreach (Button extra in extraCloseButtons)
                    if (extra != null) extra.onClick.AddListener(Close);
            if (resetButton != null) resetButton.onClick.AddListener(AskReset);

            for (int i = 0; i < tabButtons.Length; i++)
            {
                int tabIndex = i;
                if (tabButtons[i] != null)
                    tabButtons[i].onClick.AddListener(() => ShowTab((Tab)tabIndex));
            }
            for (int i = 0; i < screenModeButtons.Length; i++)
            {
                int modeIndex = i;
                if (screenModeButtons[i] != null)
                    screenModeButtons[i].onClick.AddListener(() =>
                    {
                        GameSettings.ScreenModeIndex = modeIndex;
                        RefreshModeButtons();
                    });
            }

            if (master != null) master.onValueChanged.AddListener(v => { if (!syncing) GameSettings.MasterVolume = v; });
            if (ambient != null) ambient.onValueChanged.AddListener(v => { if (!syncing) GameSettings.AmbientVolume = v; });
            if (music != null) music.onValueChanged.AddListener(v => { if (!syncing) GameSettings.MusicVolume = v; });
            if (vsync != null) vsync.onValueChanged.AddListener(v => { if (!syncing) GameSettings.VSync = v; });
            if (sensitivity != null) sensitivity.onValueChanged.AddListener(v => { if (!syncing) GameSettings.SensitivityMultiplier = v; });
            if (invertY != null) invertY.onValueChanged.AddListener(v => { if (!syncing) GameSettings.InvertY = v; });

            if (root != null) root.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (confirm != null && confirm.IsOpen) return;

            bool resetPressed = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            resetPressed = keyboard != null && keyboard.rKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            resetPressed = Input.GetKeyDown(KeyCode.R);
#endif
            if (resetPressed) AskReset();
        }

        public void OpenSettings() => Open();

        public void Open(Tab tab = Tab.Audio, Action onClosedCallback = null)
        {
            if (root == null) return;
            if (IsOpen) BackStackUI.Remove(backHandler);
            onClosed = onClosedCallback;
            SyncFromSettings();
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            ShowTab((int)tab <= 2 ? tab : Tab.Audio);
            BackStackUI.Push(backHandler);
        }

        public void Close()
        {
            if (!IsOpen) return;
            BackStackUI.Remove(backHandler);
            GameSettings.Save();
            root.SetActive(false);
            var callback = onClosed;
            onClosed = null;
            callback?.Invoke();
        }

        public void ShowTab(Tab tab)
        {
            int selected = Mathf.Clamp((int)tab, 0, 2);
            current = (Tab)selected;
            for (int i = 0; i < tabs.Length; i++)
                if (tabs[i] != null) tabs[i].SetActive(i == selected);
            for (int i = 0; i < tabButtons.Length; i++)
            {
                if (tabButtons[i] == null) continue;
                tabButtons[i].interactable = i != selected;
                var blueStyle = tabButtons[i].GetComponent<BlueSettingsTabVisual>();
                if (blueStyle != null) blueStyle.SetSelected(i == selected);
                else if (tabButtons[i].targetGraphic is Image image)
                    image.color = i == selected ? new Color(.07f, .20f, .31f, 1f) : new Color(.055f, .09f, .14f, 1f);
            }
        }

        private void SyncFromSettings()
        {
            syncing = true;
            if (master != null) master.SetValueWithoutNotify(GameSettings.MasterVolume);
            if (ambient != null) ambient.SetValueWithoutNotify(GameSettings.AmbientVolume);
            if (music != null) music.SetValueWithoutNotify(GameSettings.MusicVolume);
            if (sensitivity != null)
            {
                sensitivity.minValue = GameSettings.MinSensitivity;
                sensitivity.maxValue = GameSettings.MaxSensitivity;
                sensitivity.SetValueWithoutNotify(GameSettings.SensitivityMultiplier);
            }
            if (invertY != null) invertY.SetIsOnWithoutNotify(GameSettings.InvertY);
            if (vsync != null) vsync.SetIsOnWithoutNotify(GameSettings.VSync);
            syncing = false;
            // SetValueWithoutNotify does not invoke the slider percent readouts.
            if (root != null)
                foreach (var readout in root.GetComponentsInChildren<BlueSettingsValueLabel>(true))
                    readout.Refresh();
            RefreshModeButtons();
        }

        private void RefreshModeButtons()
        {
            int selected = GameSettings.ScreenModeIndex;
            for (int i = 0; i < screenModeButtons.Length; i++)
            {
                var button = screenModeButtons[i];
                if (button == null) continue;
                var choice = button.GetComponent<SettingsChoiceVisual>();
                if (choice != null)
                {
                    choice.SetSelected(i == selected);
                    continue;
                }
                if (button.targetGraphic is Image image)
                    image.color = i == selected ? new Color(.075f, .27f, .42f, 1f) : new Color(.055f, .10f, .16f, 1f);
                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.color = i == selected
                    ? new Color(.65f, .84f, 1f, 1f)
                    : new Color(.67f, .73f, .80f, 1f);
            }
        }

        private void AskReset()
        {
            if (confirm == null)
            {
                Debug.LogWarning("Dark Mutant: ConfirmCanvas no esta asignado.");
                return;
            }
            confirm.Show("¿Restablecer opciones?", "Audio, vídeo y controles volverán a sus valores originales. Tus cambios actuales se perderán.", "RESTABLECER", () =>
            {
                GameSettings.ResetToDefaults();
                SyncFromSettings();
                ShowTab(current);
            });
        }

        private void OnDisable()
        {
            if (backHandler != null) BackStackUI.Remove(backHandler);
        }
    }
}
