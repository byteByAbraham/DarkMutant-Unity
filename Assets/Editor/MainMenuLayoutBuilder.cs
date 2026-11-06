#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant.EditorTools
{
    /// <summary>
    /// Construye la composición del menú principal (logo arriba a la izquierda, opciones
    /// de solo texto debajo, todo alineado a una misma columna) dejando el resto del
    /// canvas libre para tu fondo/personajes.
    ///
    /// Estructura que genera dentro del Canvas:
    ///
    ///   BackgroundLayer      (vacío, pantalla completa, al fondo: pon aquí tu fondo/personajes)
    ///   MenuRoot
    ///     LeftColumn         (columna izquierda con el margen de la composición)
    ///       LogoText         (TMP)  /  LogoImage (Image, desactivado: para tu logo en sprite)
    ///       Buttons          (VerticalLayoutGroup: se reajusta solo si se oculta CONTINUAR)
    ///         ContinueRoot   (ContinueButton + ContinueMeta; oculto si no hay partida)
    ///         NewGameButton / OptionsButton / CreditsButton / ExitButton
    ///       StatusText
    ///
    /// Reconecta MainMenuController. No toca Créditos, Confirmación, Ajustes ni el Fade.
    /// </summary>
    public static class MainMenuLayoutBuilder
    {
        public const string MenuRootName = "MenuRoot";
        public const string BackgroundLayerName = "BackgroundLayer";

        // Nodos del layout anterior (decorativos) que se desactivan para dejar libre el fondo.
        private static readonly string[] LegacyBackgroundNames =
        {
            "Background", "Vignette", "LeftScrim", "HeroPlaceholder", "TopAccent", "MistA", "MistB"
        };

        [Serializable]
        public sealed class Options
        {
            [Header("Logo")]
            public string logoText = "DARK MUTANT";
            [Tooltip("Si es null se usa la fuente por defecto de TextMeshPro.")]
            public TMP_FontAsset logoFont;
            public Color logoColor = new Color(0.93f, 0.89f, 0.78f, 1f);
            [Tooltip("El logo se autoajusta al recuadro hasta este tamaño máximo.")]
            public float logoMaxFontSize = 150f;
            public float logoCharacterSpacing = 4f;
            [Tooltip("Negrita simulada por TMP. Desactívala si tu fuente ya es gruesa.")]
            public bool logoBold = true;

            [Header("Opciones del menú")]
            [Tooltip("Si es null se usa la fuente por defecto de TextMeshPro.")]
            public TMP_FontAsset menuFont;
            public float itemFontSize = 42f;
            [Tooltip("Espaciado entre letras (en centésimas de em, como en TMP).")]
            public float itemCharacterSpacing = 8f;
            [Tooltip("Negrita simulada por TMP. Desactívala si tu fuente ya es gruesa.")]
            public bool itemsBold = true;
            public Color normalColor = new Color(0.91f, 0.85f, 0.65f, 1f);
            public Color hoverColor = new Color(1f, 0.74f, 0.32f, 1f);
            public Color disabledColor = new Color(0.91f, 0.85f, 0.65f, 0.28f);

            [Header("Textos")]
            public string continueLabel = "CONTINUAR";
            public string playLabel = "JUGAR";
            public string optionsLabel = "OPCIONES";
            public string creditsLabel = "CRÉDITOS";
            public string exitLabel = "SALIR";

            [Header("Composición (referencia 1920x1080)")]
            [Range(0.02f, 0.2f)] public float leftMargin = 0.058f;
            [Range(0.2f, 0.6f)] public float columnWidth = 0.40f;
            [Tooltip("Borde inferior y superior del logo, como fracción de la altura de pantalla.")]
            [Range(0.5f, 1f)] public float logoBottom = 0.795f;
            [Range(0.5f, 1f)] public float logoTop = 0.935f;
            [Tooltip("Posición vertical (fracción de la altura) donde empieza la primera opción.")]
            [Range(0.3f, 0.9f)] public float menuTop = 0.6685f;
            public float rowHeight = 60f;
            public float rowGap = 22f;

            [Header("Comportamiento")]
            [Tooltip("Oculta CONTINUAR mientras no exista partida guardada (el menú queda con 4 opciones).")]
            public bool hideContinueWithoutSave = true;
            [Tooltip("Desactiva Background / Vignette / LeftScrim del layout anterior.")]
            public bool disableLegacyBackground = true;
            public bool playIntro = true;
        }

        /// <summary>Crea (si no existe) la capa vacía donde irá tu fondo y la deja al fondo del Canvas.</summary>
        public static RectTransform EnsureBackgroundLayer(Transform canvasTransform)
        {
            Transform existing = canvasTransform.Find(BackgroundLayerName);
            if (existing != null) return (RectTransform)existing;

            RectTransform layer = CreateRect(BackgroundLayerName, canvasTransform);
            Stretch(layer);
            layer.SetAsFirstSibling();
            return layer;
        }

        /// <summary>
        /// Reconstruye MenuRoot dentro del canvas y reconecta MainMenuController.
        /// Devuelve el nuevo MenuRoot.
        /// </summary>
        public static RectTransform Build(Canvas canvas, Options options)
        {
            if (canvas == null) throw new ArgumentNullException(nameof(canvas));
            Options o = options ?? new Options();
            Transform canvasT = canvas.transform;

            EnsureBackgroundLayer(canvasT);
            if (o.disableLegacyBackground) DisableLegacyBackground(canvasT);

            // Sustituye el MenuRoot anterior en la misma posición del orden (para que
            // Créditos/Confirmación/Ajustes/Fade sigan dibujándose por encima).
            int insertIndex = canvasT.childCount;
            Transform old = canvasT.Find(MenuRootName);
            if (old != null)
            {
                insertIndex = old.GetSiblingIndex();
                Undo.DestroyObjectImmediate(old.gameObject);
            }

            RectTransform menuRoot = CreateRect(MenuRootName, canvasT);
            Stretch(menuRoot);
            menuRoot.SetSiblingIndex(Mathf.Clamp(insertIndex, 0, canvasT.childCount - 1));

            // Columna izquierda: único sitio donde se define el margen de la composición.
            RectTransform column = CreateRect("LeftColumn", menuRoot);
            column.anchorMin = new Vector2(o.leftMargin, 0f);
            column.anchorMax = new Vector2(Mathf.Min(o.leftMargin + o.columnWidth, 0.95f), 1f);
            column.offsetMin = Vector2.zero;
            column.offsetMax = Vector2.zero;

            BuildLogo(column, o);

            // Pila de botones: anclada arriba-izquierda, crece hacia abajo.
            RectTransform stack = CreateRect("Buttons", column);
            stack.anchorMin = new Vector2(0f, o.menuTop);
            stack.anchorMax = new Vector2(1f, o.menuTop);
            stack.pivot = new Vector2(0f, 1f);
            stack.anchoredPosition = Vector2.zero;
            stack.sizeDelta = Vector2.zero;

            VerticalLayoutGroup stackLayout = stack.gameObject.AddComponent<VerticalLayoutGroup>();
            ConfigureLayout(stackLayout, o.rowGap);
            ContentSizeFitter fitter = stack.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            float delay = 0.20f;
            const float stagger = 0.07f;

            RectTransform continueRoot = CreateRect("ContinueRoot", stack);
            VerticalLayoutGroup continueLayout = continueRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            ConfigureLayout(continueLayout, 0f);

            Button continueButton = CreateRow("ContinueButton", continueRoot, o.continueLabel, o, delay);
            delay += stagger;

            TextMeshProUGUI continueMeta = CreateText("ContinueMeta", continueRoot, "SIN PARTIDA GUARDADA",
                o.menuFont, Mathf.Round(o.itemFontSize * 0.52f), o.normalColor,
                TextAlignmentOptions.MidlineLeft, 2f);
            continueMeta.textWrappingMode = TextWrappingModes.NoWrap;
            continueMeta.overflowMode = TextOverflowModes.Ellipsis;
            LayoutElement metaLayout = continueMeta.gameObject.AddComponent<LayoutElement>();
            metaLayout.minHeight = 28f;
            metaLayout.preferredHeight = 28f;

            Button newGameButton = CreateRow("NewGameButton", stack, o.playLabel, o, delay);
            delay += stagger;
            Button optionsButton = CreateRow("OptionsButton", stack, o.optionsLabel, o, delay);
            delay += stagger;
            Button creditsButton = CreateRow("CreditsButton", stack, o.creditsLabel, o, delay);
            delay += stagger;
            Button exitButton = CreateRow("ExitButton", stack, o.exitLabel, o, delay);

            // Mensajes de estado (errores de carga, etc.): abajo a la izquierda, discreto.
            TextMeshProUGUI status = CreateText("StatusText", column, string.Empty,
                o.menuFont, 22f, o.hoverColor, TextAlignmentOptions.BottomLeft, 1f);
            RectTransform statusRect = status.rectTransform;
            statusRect.anchorMin = new Vector2(0f, 0.04f);
            statusRect.anchorMax = new Vector2(1f, 0.04f);
            statusRect.pivot = new Vector2(0f, 0f);
            statusRect.anchoredPosition = Vector2.zero;
            statusRect.sizeDelta = new Vector2(0f, 64f);
            status.gameObject.SetActive(false);

            if (!o.playIntro) DisableIntro(menuRoot);

            WireController(canvas, o, continueButton, newGameButton, optionsButton, creditsButton,
                exitButton, continueMeta, continueRoot.gameObject, status);

            return menuRoot;
        }

        /// <summary>Desactiva (reversible con Ctrl+Z) las capas decorativas del layout anterior.</summary>
        public static void DisableLegacyBackground(Transform canvasTransform)
        {
            foreach (string childName in LegacyBackgroundNames)
            {
                Transform child = canvasTransform.Find(childName);
                if (child == null || !child.gameObject.activeSelf) continue;
                Undo.RecordObject(child.gameObject, "Desactivar fondo anterior");
                child.gameObject.SetActive(false);
            }
        }

        // ------------------------------------------------------------------ piezas

        private static void BuildLogo(RectTransform column, Options o)
        {
            TextMeshProUGUI logo = CreateText("LogoText", column, o.logoText, o.logoFont, o.logoMaxFontSize,
                o.logoColor, TextAlignmentOptions.MidlineLeft, o.logoCharacterSpacing);
            logo.textWrappingMode = TextWrappingModes.NoWrap;
            logo.fontStyle = o.logoBold ? FontStyles.Bold : FontStyles.Normal;
            logo.enableAutoSizing = true;
            logo.fontSizeMin = 36f;
            logo.fontSizeMax = o.logoMaxFontSize;
            SetLogoRect(logo.rectTransform, o);

            // Alternativa para cuando tengas el logo como sprite: asígnale el Sprite,
            // actívalo y desactiva LogoText.
            RectTransform imageRect = CreateRect("LogoImage", column);
            SetLogoRect(imageRect, o);
            Image logoImage = imageRect.gameObject.AddComponent<Image>();
            logoImage.preserveAspect = true;
            logoImage.raycastTarget = false;
            imageRect.gameObject.SetActive(false);
        }

        private static void SetLogoRect(RectTransform rect, Options o)
        {
            rect.anchorMin = new Vector2(0f, Mathf.Min(o.logoBottom, o.logoTop - 0.02f));
            rect.anchorMax = new Vector2(1f, o.logoTop);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Fila de menú: hitbox transparente + etiqueta TMP. Sin ningún color de fondo.
        /// </summary>
        private static Button CreateRow(string name, Transform parent, string labelText, Options o, float introDelay)
        {
            RectTransform row = CreateRect(name, parent);

            // Image totalmente transparente: solo existe para recibir clics/hover en toda la fila.
            Image hitArea = row.gameObject.AddComponent<Image>();
            hitArea.color = new Color(1f, 1f, 1f, 0f);
            hitArea.raycastTarget = true;

            LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = o.rowHeight;
            layout.preferredHeight = o.rowHeight;

            Button button = row.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hitArea;

            TextMeshProUGUI label = CreateText("Label", row, labelText, o.menuFont, o.itemFontSize,
                o.normalColor, TextAlignmentOptions.MidlineLeft, o.itemCharacterSpacing);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.fontStyle = o.itemsBold ? FontStyles.Bold : FontStyles.Normal;
            Stretch(label.rectTransform);

            MainMenuButtonFX fx = row.gameObject.AddComponent<MainMenuButtonFX>();
            fx.Configure(label, o.normalColor, o.hoverColor, o.disabledColor, introDelay);
            EditorUtility.SetDirty(fx);

            return button;
        }

        private static void DisableIntro(RectTransform menuRoot)
        {
            foreach (MainMenuButtonFX fx in menuRoot.GetComponentsInChildren<MainMenuButtonFX>(true))
            {
                var so = new SerializedObject(fx);
                SerializedProperty intro = so.FindProperty("playIntro");
                if (intro != null) intro.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void WireController(
            Canvas canvas, Options o,
            Button continueButton, Button newGameButton, Button optionsButton, Button creditsButton,
            Button exitButton, TMP_Text continueMeta, GameObject continueRoot, TMP_Text status)
        {
            MainMenuController controller = canvas.GetComponent<MainMenuController>();
            if (controller == null) controller = Undo.AddComponent<MainMenuController>(canvas.gameObject);

            var so = new SerializedObject(controller);
            SetReference(so, "continueButton", continueButton);
            SetReference(so, "newGameButton", newGameButton);
            SetReference(so, "optionsButton", optionsButton);
            SetReference(so, "creditsButton", creditsButton);
            SetReference(so, "exitButton", exitButton);
            SetReference(so, "continueMetaText", continueMeta);
            SetReference(so, "statusText", status);
            SetReference(so, "continueRoot", continueRoot);

            SerializedProperty hide = so.FindProperty("hideContinueWithoutSave");
            if (hide != null) hide.boolValue = o.hideContinueWithoutSave;
            else Debug.LogWarning("MainMenuController no tiene el campo 'hideContinueWithoutSave'. ¿Copiaste el MainMenuController.cs actualizado?");

            so.ApplyModifiedProperties();
        }

        private static void SetReference(SerializedObject so, string field, UnityEngine.Object value)
        {
            SerializedProperty property = so.FindProperty(field);
            if (property == null)
            {
                Debug.LogWarning($"MainMenuController no tiene el campo '{field}'. ¿Copiaste el MainMenuController.cs actualizado?");
                return;
            }
            property.objectReferenceValue = value;
        }

        // ------------------------------------------------------------------ helpers UI

        private static void ConfigureLayout(VerticalLayoutGroup layout, float spacing)
        {
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, TMP_FontAsset font,
            float size, Color color, TextAlignmentOptions alignment, float characterSpacing)
        {
            RectTransform rect = CreateRect(name, parent);
            TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();

            TMP_FontAsset resolved = font != null ? font : TMP_Settings.defaultFontAsset;
            if (resolved != null) tmp.font = resolved;

            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.characterSpacing = characterSpacing;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Crear " + name);
            go.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
#endif
