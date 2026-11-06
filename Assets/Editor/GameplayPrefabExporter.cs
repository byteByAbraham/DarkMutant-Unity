#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DarkMutant.EditorTools
{
    /// <summary>
    /// Exporta un objeto de pruebas como prefab sin reemplazar ni reconectar el objeto original.
    /// Bloquea exportaciones con referencias a otros objetos de escena que se perderian.
    /// </summary>
    public static class GameplayPrefabExporter
    {
        private const string Folder = "Assets/Prefabs/Gameplay";

        [MenuItem("Dark Mutant/Prefabs/Auditar objeto seleccionado", false, 200)]
        private static void Audit()
        {
            GameObject root = Selection.activeGameObject;
            if (!ValidateRoot(root)) return;
            List<string> issues = FindExternalSceneReferences(root);
            if (issues.Count == 0)
            {
                EditorUtility.DisplayDialog("Dark Mutant", "Sin referencias externas a otros objetos de escena. Verifica los IDs persistentes antes de reutilizar.", "Aceptar");
                Debug.Log("[Dark Mutant] Prefab auditable: " + root.name, root);
                return;
            }
            foreach (string issue in issues) Debug.LogWarning("[Dark Mutant] " + issue, root);
            EditorUtility.DisplayDialog("Referencias externas", "Se encontraron " + issues.Count + " referencias de escena que no viajarian con el prefab. Revisa la consola.", "Aceptar");
        }

        [MenuItem("Dark Mutant/Prefabs/Crear prefab del objeto seleccionado...", false, 201)]
        private static void Export()
        {
            GameObject root = Selection.activeGameObject;
            if (!ValidateRoot(root)) return;
            List<string> issues = FindExternalSceneReferences(root);
            if (issues.Count > 0)
            {
                foreach (string issue in issues) Debug.LogWarning("[Dark Mutant] " + issue, root);
                EditorUtility.DisplayDialog("Exportacion detenida", "Hay " + issues.Count + " referencias a otros objetos de escena. Arreglalas o prepara un objeto autocontenido; luego vuelve a exportar. Revisa la consola.", "Aceptar");
                return;
            }

            EnsureFolder();
            string suggested = Sanitize(root.name);
            string path = EditorUtility.SaveFilePanelInProject("Guardar prefab de gameplay", suggested, "prefab", "Se creara un prefab sin alterar la escena original.", Folder);
            if (string.IsNullOrEmpty(path)) return;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                EditorUtility.DisplayDialog("Nombre en uso", "Ya existe un prefab en esa ruta. Elige otro nombre para no sobreescribir assets.", "Aceptar");
                return;
            }

            bool success;
            GameObject asset = PrefabUtility.SaveAsPrefabAsset(root, path, out success);
            if (!success || asset == null)
            {
                EditorUtility.DisplayDialog("Error", "Unity no pudo guardar el prefab. Revisa la consola.", "Aceptar");
                return;
            }
            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(asset);
            Debug.Log("[Dark Mutant] Prefab creado: " + path + ". El objeto original NO fue reemplazado. Asigna IDs unicos a cada instancia.", asset);
        }

        [MenuItem("Dark Mutant/Prefabs/Auditar objeto seleccionado", true)]
        [MenuItem("Dark Mutant/Prefabs/Crear prefab del objeto seleccionado...", true)]
        private static bool MenuValidate() => Selection.activeGameObject != null && !EditorApplication.isPlaying;

        private static bool ValidateRoot(GameObject root)
        {
            if (root == null || EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Seleccion invalida", "Selecciona un GameObject de la escena y sal de Play Mode.", "Aceptar");
                return false;
            }
            if (EditorUtility.IsPersistent(root) || !root.scene.IsValid() || !root.scene.isLoaded)
            {
                EditorUtility.DisplayDialog("Seleccion invalida", "Selecciona un objeto de la jerarquia de una escena abierta, no un asset del Project.", "Aceptar");
                return false;
            }
            if (PrefabUtility.IsPartOfPrefabInstance(root) && !PrefabUtility.IsOutermostPrefabInstanceRoot(root))
            {
                EditorUtility.DisplayDialog("Seleccion invalida", "Selecciona la raiz del prefab existente o desempaqueta una COPIA antes de exportarla.", "Aceptar");
                return false;
            }
            return true;
        }

        private static List<string> FindExternalSceneReferences(GameObject root)
        {
            var issues = new List<string>();
            var components = root.GetComponentsInChildren<Component>(true);
            foreach (Component component in components)
            {
                if (component == null)
                {
                    issues.Add("Componente Missing Script en " + root.name);
                    continue;
                }
                SerializedObject serialized;
                try { serialized = new SerializedObject(component); }
                catch (Exception ex) { issues.Add("No se pudo revisar " + component.GetType().Name + ": " + ex.Message); continue; }
                SerializedProperty property = serialized.GetIterator();
                if (!property.NextVisible(true)) continue;
                do
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    UnityEngine.Object reference = property.objectReferenceValue;
                    if (reference == null || EditorUtility.IsPersistent(reference)) continue;
                    GameObject referencedObject = reference as GameObject;
                    if (referencedObject == null && reference is Component referencedComponent)
                        referencedObject = referencedComponent.gameObject;
                    if (referencedObject == null) continue;
                    if (!referencedObject.scene.IsValid()) continue;
                    if (referencedObject == root || referencedObject.transform.IsChildOf(root.transform)) continue;
                    issues.Add(component.GetType().Name + "." + property.propertyPath + " -> " + referencedObject.name);
                }
                while (property.NextVisible(false));
            }
            return issues;
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Gameplay");
        }

        private static string Sanitize(string name)
        {
            foreach (char invalid in Path.GetInvalidFileNameChars()) name = name.Replace(invalid, '_');
            return string.IsNullOrWhiteSpace(name) ? "GameplayObject" : name;
        }
    }
}
#endif
