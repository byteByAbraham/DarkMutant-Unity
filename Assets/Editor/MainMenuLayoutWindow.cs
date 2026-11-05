#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkMutant.EditorTools
{
    /// <summary>
    /// Ventana para reconstruir SOLO el layout del menú principal en la escena abierta,
    /// sin recrear la escena completa (no pisa tu fondo, personajes, cámara, ajustes, etc.).
    /// Menú: Dark Mutant > UI > Main Menu Layout (minimalista)
    /// </summary>
    public sealed class MainMenuLayoutWindow : EditorWindow
    {
        [SerializeField] private MainMenuLayoutBuilder.Options options = new MainMenuLayoutBuilder.Options();

        private SerializedObject serialized;
        private Vector2 scroll;

        [MenuItem("Dark Mutant/UI/Main Menu Layout (minimalista)")]
        private static void Open()
        {
            var window = GetWindow<MainMenuLayoutWindow>("Main Menu Layout");
            window.minSize = new Vector2(380f, 560f);
            window.Show();
        }

        private void OnEnable()
        {
            serialized = new SerializedObject(this);
        }

        private void OnGUI()
        {
            if (serialized == null) serialized = new SerializedObject(this);
            serialized.Update();

            EditorGUILayout.HelpBox(
                "Abre la escena MainMenu y pulsa \"Reconstruir\". Solo se reemplaza MenuRoot; " +
                "Créditos, Confirmación, Ajustes y Fade no se tocan. Todo es reversible con Ctrl+Z.\n\n" +
                "Tip: asigna aquí tus fuentes TMP (logo y opciones) antes de reconstruir.",
                MessageType.Info);

            scroll = EditorGUILayout.BeginScrollView(scroll);

            SerializedProperty property = serialized.FindProperty("options");
            SerializedProperty end = property.GetEndProperty();
            bool enterChildren = true;
            while (property.NextVisible(enterChildren) && !SerializedProperty.EqualContents(property, end))
            {
                enterChildren = false;
                EditorGUILayout.PropertyField(property, true);
            }

            EditorGUILayout.EndScrollView();
            serialized.ApplyModifiedProperties();

            EditorGUILayout.Space(4f);
            if (GUILayout.Button("Reconstruir menú en la escena abierta", GUILayout.Height(34f)))
                Rebuild();

            if (GUILayout.Button("Restablecer valores por defecto"))
            {
                Undo.RecordObject(this, "Restablecer opciones");
                options = new MainMenuLayoutBuilder.Options();
                serialized = new SerializedObject(this);
                GUI.FocusControl(null);
            }
            EditorGUILayout.Space(4f);
        }

        private void Rebuild()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            MainMenuController controller = null;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                controller = root.GetComponentInChildren<MainMenuController>(true);
                if (controller != null) break;
            }

            if (controller == null)
            {
                EditorUtility.DisplayDialog(
                    "Dark Mutant",
                    "No encontré un MainMenuController en la escena activa.\n\n" +
                    "Abre Assets/Scenes/MainMenu.unity y vuelve a intentarlo.",
                    "Aceptar");
                return;
            }

            Canvas canvas = controller.GetComponentInParent<Canvas>(true);
            if (canvas == null)
            {
                EditorUtility.DisplayDialog("Dark Mutant", "El MainMenuController no está dentro de un Canvas.", "Aceptar");
                return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Reconstruir Main Menu Layout");
            int undoGroup = Undo.GetCurrentGroup();

            RectTransform menuRoot = MainMenuLayoutBuilder.Build(canvas, options);

            Selection.activeGameObject = menuRoot.gameObject;
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(undoGroup);

            Debug.Log("[Dark Mutant] Main Menu Layout reconstruido. Guarda la escena (Ctrl+S).", menuRoot);
        }
    }
}
#endif
