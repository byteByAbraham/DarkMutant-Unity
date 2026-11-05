#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DarkMutant.EditorTools
{
    /// <summary>
    /// Crea/reconstruye una escena MainMenu con composición de terror:
    /// título y botones a la izquierda, gran zona visual a la derecha,
    /// configuración, créditos y overlay de carga listos para usar.
    /// </summary>
    public static class MainMenuSceneBuilder
    {
        private static readonly Color Background = new Color(0.012f, 0.018f, 0.030f, 1f);
        private static readonly Color Panel = new Color(0.028f, 0.045f, 0.070f, 0.94f);
        private static readonly Color PanelSoft = new Color(0.040f, 0.070f, 0.105f, 0.88f);
        private static readonly Color Button = new Color(0.050f, 0.090f, 0.145f, 0.96f);
        private static readonly Color ButtonAlt = new Color(0.042f, 0.070f, 0.112f, 0.96f);
        private static readonly Color Accent = new Color(0.22f, 0.60f, 1f, 1f);
        private static readonly Color AccentSoft = new Color(0.67f, 0.83f, 1f, 1f);
        private static readonly Color Text = new Color(0.92f, 0.95f, 1f, 1f);
        private static readonly Color Muted = new Color(0.53f, 0.64f, 0.78f, 1f);
        private static TMP_FontAsset Font => TMP_Settings.defaultFontAsset;
        private const string ScenePath = "Assets/Scenes/MainMenu.unity";

        [MenuItem("Dark Mutant/Etapa 6/Crear o reconstruir escena MainMenu")]
        public static void BuildMainMenuScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (Font == null)
            {
                EditorUtility.DisplayDialog(
                    "Dark Mutant",
                    "TextMeshPro no tiene fuente predeterminada. Importa TMP Essential Resources primero.",
                    "Aceptar");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            CreateEventSystem();
            Canvas canvas = CreateCanvas();

            // Menú minimalista (logo + opciones de solo texto) y capa vacía para tu fondo.
            // Ver MainMenuLayoutBuilder / ventana "Dark Mutant > UI > Main Menu Layout".
            MainMenuLayoutBuilder.Build(canvas, new MainMenuLayoutBuilder.Options());
            BuildCredits(canvas);
            BuildConfirm(canvas);
            BuildSettings(canvas);
            BuildLoadingOverlay(canvas);

            string scenesDir = System.IO.Path.GetDirectoryName(ScenePath);
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!string.IsNullOrEmpty(scenesDir) && !AssetDatabase.IsValidFolder(scenesDir))
            {
                string[] parts = scenesDir.Split('/');
                string current = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    string next = current + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                    current = next;
                }
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeGameObject = canvas.gameObject;

            MaybeAddSceneToBuildSettings(ScenePath);

            EditorUtility.DisplayDialog(
                "Dark Mutant",
                "La escena MainMenu quedó creada/reconstruida y guardada en Assets/Scenes/MainMenu.unity.",
                "Aceptar");
        }

        private static void CreateCamera()
        {
            GameObject go = new GameObject("Main Camera");
            Camera camera = go.AddComponent<Camera>();
            go.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.fieldOfView = 60f;
            go.transform.position = new Vector3(0f, 0f, -10f);
        }

        private static void CreateEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;

            GameObject es = new GameObject("EventSystem", typeof(EventSystem));

            Type inputSystemModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSystemModule != null) es.AddComponent(inputSystemModule);
            else es.AddComponent<StandaloneInputModule>();

            Selection.activeGameObject = es;
        }

        private static Canvas CreateCanvas()
        {
            GameObject go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static void BuildCredits(Canvas canvas)
        {
            GameObject panel = CreateNode("CreditsPanel", canvas.transform);
            SetStretch(Rt(panel));

            var overlay = CreateImage("Overlay", panel.transform, new Color(0f, 0f, 0f, 0.78f));
            Stretch(overlay.rectTransform);

            var window = CreateImage("Window", panel.transform, Panel);
            SetAnchoredRect(window.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(860f, 560f));

            var line = CreateImage("TopAccent", window.transform, Accent);
            SetAnchoredRect(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(780f, 3f));

            var title = CreateText("Title", window.transform, "CRÉDITOS", 38, Text, TextAlignmentOptions.TopLeft);
            SetAnchoredRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -40f), new Vector2(320f, 46f));

            var body = CreateText("Body", window.transform,
                "DARK MUTANT\n\nProyecto académico de survival horror.\n\nDesarrollo: Ian Gael Fernández Andrade\nUniversidad Tecnológica de Cancún\n\nUsa este panel para reemplazar después por créditos completos, agradecimientos y licencias.",
                24, Text, TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            SetAnchoredRect(body.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -118f), new Vector2(760f, 310f));

            Button closeButton = CreateFilledButton("CloseButton", window.transform, "CERRAR", 0f, -220f, 220f, 50f, Button);

            panel.SetActive(false);

            var controller = canvas.GetComponent<MainMenuController>();
            var so = new SerializedObject(controller);
            Set(so, "creditsPanel", panel);
            Set(so, "closeCreditsButton", closeButton);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildConfirm(Canvas canvas)
        {
            var confirm = canvas.GetComponent<DMConfirmCanvas>();
            if (confirm == null) confirm = canvas.gameObject.AddComponent<DMConfirmCanvas>();

            GameObject panel = CreateNode("ConfirmPanel", canvas.transform);
            SetStretch(Rt(panel));

            var overlay = CreateImage("Overlay", panel.transform, new Color(0f, 0f, 0f, 0.80f));
            Stretch(overlay.rectTransform);

            var window = CreateImage("Window", panel.transform, Panel);
            SetAnchoredRect(window.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(760f, 300f));

            var title = CreateText("Title", window.transform, "CONFIRMAR", 34, Text, TextAlignmentOptions.TopLeft);
            SetAnchoredRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -38f), new Vector2(300f, 42f));

            var message = CreateText("Message", window.transform, "¿Deseas continuar?", 24, Text, TextAlignmentOptions.TopLeft);
            message.textWrappingMode = TextWrappingModes.Normal;
            SetAnchoredRect(message.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -112f), new Vector2(680f, 72f));

            Button confirmButton = CreateFilledButton("ConfirmButton", window.transform, "ACEPTAR", -130f, -90f, 220f, 50f, Accent);
            Button cancelButton = CreateFilledButton("CancelButton", window.transform, "CANCELAR", 130f, -90f, 220f, 50f, ButtonAlt);
            TMP_Text confirmLabel = confirmButton.GetComponentInChildren<TMP_Text>(true);

            panel.SetActive(false);

            var so = new SerializedObject(confirm);
            Set(so, "panel", panel);
            Set(so, "titleText", title);
            Set(so, "messageText", message);
            Set(so, "confirmLabel", confirmLabel);
            Set(so, "confirmButton", confirmButton);
            Set(so, "cancelButton", cancelButton);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildSettings(Canvas canvas)
        {
            var settings = canvas.GetComponent<DMSettingsCanvas>();
            if (settings == null) settings = canvas.gameObject.AddComponent<DMSettingsCanvas>();
            var confirm = canvas.GetComponent<DMConfirmCanvas>();

            GameObject panel = CreateNode("SettingsPanel", canvas.transform);
            SetStretch(Rt(panel));

            var overlay = CreateImage("Overlay", panel.transform, new Color(0f, 0f, 0f, 0.76f));
            Stretch(overlay.rectTransform);

            var window = CreateImage("Window", panel.transform, Panel);
            SetAnchoredRect(window.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1080f, 700f));

            var topLine = CreateImage("TopAccent", window.transform, Accent);
            SetAnchoredRect(topLine.rectTransform, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -24f), new Vector2(980f, 3f));

            var title = CreateText("Title", window.transform, "CONFIGURACIÓN", 40, Text, TextAlignmentOptions.TopLeft);
            SetAnchoredRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -42f), new Vector2(430f, 48f));

            var subtitle = CreateText("Subtitle", window.transform, "DARK MUTANT / OPCIONES", 16, Muted, TextAlignmentOptions.TopLeft);
            SetAnchoredRect(subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(54f, -88f), new Vector2(330f, 24f));

            Button closeButton = CreateFilledButton("CloseButton", window.transform, "CERRAR", 400f, 287f, 170f, 48f, Button);
            Button resetButton = CreateFilledButton("ResetButton", window.transform, "RESTABLECER", 332f, -286f, 238f, 48f, ButtonAlt);

            Button[] tabButtons = new Button[3];
            string[] names = { "AUDIO", "VIDEO", "CONTROLES" };
            GameObject[] tabs = new GameObject[3];
            float[] tabX = { -288f, -8f, 272f };
            for (int i = 0; i < names.Length; i++)
            {
                tabButtons[i] = CreateFilledButton(names[i] + "Button", window.transform, names[i], tabX[i], 200f, 240f, 52f, i == 0 ? Accent : ButtonAlt);
                tabs[i] = CreateNode("Tab_" + names[i], window.transform);
                SetAnchoredRect(Rt(tabs[i]), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, -30f), new Vector2(940f, 330f));
                var tabBg = CreateImage("TabBackground", tabs[i].transform, PanelSoft);
                Stretch(tabBg.rectTransform);
                if (i != 0) tabs[i].SetActive(false);
            }

            Slider master = AddSliderRow(tabs[0].transform, "Master", "Volumen general", 90f);
            Slider ambient = AddSliderRow(tabs[0].transform, "Ambient", "Ambiente", 0f);
            Slider voices = AddSliderRow(tabs[0].transform, "Voices", "Voces", -90f);

            Button[] modeButtons = new Button[3];
            CreateText("ScreenModeLabel", tabs[1].transform, "Modo de pantalla", 24, Text, TextAlignmentOptions.MidlineLeft);
            SetAnchoredRect(Rt(tabs[1].transform.Find("ScreenModeLabel").gameObject), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-250f, 86f), new Vector2(360f, 40f));
            modeButtons[0] = CreateFilledButton("WindowedButton", tabs[1].transform, "VENTANA", -170f, 16f, 180f, 46f, ButtonAlt);
            modeButtons[1] = CreateFilledButton("BorderlessButton", tabs[1].transform, "SIN BORDES", 20f, 16f, 180f, 46f, ButtonAlt);
            modeButtons[2] = CreateFilledButton("FullscreenButton", tabs[1].transform, "PANTALLA COMPLETA", 225f, 16f, 250f, 46f, ButtonAlt);
            Toggle vsync = AddToggleRow(tabs[1].transform, "VSync", "Sincronización vertical", -92f);

            Slider sensitivity = AddSliderRow(tabs[2].transform, "Sensitivity", "Sensibilidad de cámara", 46f);
            Toggle invert = AddToggleRow(tabs[2].transform, "InvertY", "Invertir eje vertical", -48f);

            panel.SetActive(false);

            var so = new SerializedObject(settings);
            Set(so, "root", panel);
            SetArray(so, "tabs", tabs);
            SetArray(so, "tabButtons", tabButtons);
            Set(so, "closeButton", closeButton);
            Set(so, "resetButton", resetButton);
            Set(so, "confirm", confirm);
            Set(so, "master", master);
            Set(so, "ambient", ambient);
            Set(so, "voices", voices);
            SetArray(so, "screenModeButtons", modeButtons);
            Set(so, "vsync", vsync);
            Set(so, "sensitivity", sensitivity);
            Set(so, "invertY", invert);
            so.ApplyModifiedPropertiesWithoutUndo();

            var controller = canvas.GetComponent<MainMenuController>();
            var cso = new SerializedObject(controller);
            Set(cso, "settings", settings);
            Set(cso, "confirm", confirm);
            cso.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildLoadingOverlay(Canvas canvas)
        {
            var fader = canvas.GetComponent<SceneFader>();
            if (fader == null) fader = canvas.gameObject.AddComponent<SceneFader>();

            GameObject panel = CreateNode("LoadingOverlay", canvas.transform);
            SetStretch(Rt(panel));
            panel.transform.SetAsLastSibling();

            CanvasGroup group = panel.GetComponent<CanvasGroup>();
            if (group == null) group = panel.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var bg = CreateImage("Fade", panel.transform, new Color(0f, 0f, 0f, 0.92f));
            Stretch(bg.rectTransform);

            var title = CreateText("Title", panel.transform, "DARK MUTANT", 36, Text, TextAlignmentOptions.Center);
            SetAnchoredRect(title.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, -4f), new Vector2(460f, 40f));

            var loading = CreateText("LoadingText", panel.transform, "CARGANDO...", 24, AccentSoft, TextAlignmentOptions.Center);
            SetAnchoredRect(loading.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, 54f), new Vector2(360f, 34f));
            loading.gameObject.SetActive(false);

            var so = new SerializedObject(fader);
            Set(so, "fadeGroup", group);
            Set(so, "loadingText", loading);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Slider AddSliderRow(Transform parent, string name, string label, float y)
        {
            TMP_Text text = CreateText(name + "Label", parent, label, 24, Text, TextAlignmentOptions.MidlineLeft);
            SetAnchoredRect(text.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-250f, y), new Vector2(360f, 40f));

            GameObject root = CreateNode(name + "Slider", parent);
            SetAnchoredRect(Rt(root), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(155f, y), new Vector2(410f, 34f));

            Image track = CreateImage("Background", root.transform, new Color(0.06f, 0.10f, 0.16f, 1f));
            SetAnchorOffsets(track.rectTransform, new Vector2(0f, .5f), new Vector2(1f, .5f), new Vector2(0f, 0f), new Vector2(0f, 10f));

            GameObject fillArea = CreateNode("Fill Area", root.transform);
            SetStretch(Rt(fillArea));
            Image fill = CreateImage("Fill", fillArea.transform, Accent);
            SetAnchorOffsets(fill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            GameObject handleArea = CreateNode("Handle Slide Area", root.transform);
            SetStretch(Rt(handleArea));
            Image handle = CreateImage("Handle", handleArea.transform, AccentSoft);
            SetAnchoredRect(handle.rectTransform, new Vector2(0f, .5f), new Vector2(0f, .5f), Vector2.zero, new Vector2(18f, 24f));

            Slider slider = root.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        private static Toggle AddToggleRow(Transform parent, string name, string label, float y)
        {
            TMP_Text text = CreateText(name + "Label", parent, label, 24, Text, TextAlignmentOptions.MidlineLeft);
            SetAnchoredRect(text.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-250f, y), new Vector2(360f, 40f));

            GameObject root = CreateNode(name + "Toggle", parent);
            SetAnchoredRect(Rt(root), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(175f, y), new Vector2(86f, 40f));

            Image bg = CreateImage("Background", root.transform, new Color(0.06f, 0.10f, 0.16f, 1f));
            SetAnchoredRect(bg.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(70f, 28f));
            Image check = CreateImage("Checkmark", bg.transform, Accent);
            SetAnchoredRect(check.rectTransform, new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(13f, 0f), new Vector2(24f, 18f));

            Toggle toggle = root.AddComponent<Toggle>();
            toggle.targetGraphic = bg;
            toggle.graphic = check;
            toggle.isOn = false;
            return toggle;
        }

        private static Button CreateFilledButton(string name, Transform parent, string label, float x, float y, float w, float h, Color background)
        {
            GameObject root = CreateNode(name, parent);
            RectTransform rt = Rt(root);
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);

            Image image = root.AddComponent<Image>();
            image.color = background;

            Button button = root.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = Color.white;
            colors.selectedColor = Color.white;
            button.colors = colors;

            TMP_Text text = CreateText("Text", root.transform, label, 22, Text, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            return button;
        }

        private static TMP_Text CreateText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align)
        {
            GameObject go = CreateNode(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (Font != null) tmp.font = Font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            return tmp;
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            GameObject go = CreateNode(name, parent);
            Image image = go.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static GameObject CreateNode(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static RectTransform Rt(GameObject go) => (RectTransform)go.transform;

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private static void SetStretch(RectTransform rect) => Stretch(rect);

        private static void SetAnchoredRect(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
        }

        private static void SetAnchorOffsets(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            rect.localScale = Vector3.one;
        }

        private static void Set(SerializedObject so, string property, UnityEngine.Object value)
        {
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null) throw new Exception("No existe el campo serializado: " + property);
            prop.objectReferenceValue = value;
        }

        private static void SetArray<T>(SerializedObject so, string property, T[] values) where T : UnityEngine.Object
        {
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null) throw new Exception("No existe el arreglo serializado: " + property);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static void MaybeAddSceneToBuildSettings(string path)
        {
            if (!EditorUtility.DisplayDialog(
                    "Dark Mutant",
                    "¿Quieres añadir MainMenu a Build Profiles > Scene List?",
                    "Sí",
                    "No")) return;

            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            foreach (var entry in current)
                if (entry.path == path) return;

            Array.Resize(ref current, current.Length + 1);
            current[current.Length - 1] = new EditorBuildSettingsScene(path, true);
            EditorBuildSettings.scenes = current;
        }
    }
}
#endif