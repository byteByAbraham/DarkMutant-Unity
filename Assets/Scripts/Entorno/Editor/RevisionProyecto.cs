#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkMutant.EntornoEditor
{
    /// Revisión automática del proyecto: scripts faltantes, referencias rotas, objetos clave,
    /// escondites, objetivos y escenas del build. Escribe el resultado en Logs/Revision.txt.
    /// También trae atajos de prueba en Play (despertar a la criatura, activar la fogata).
    public static class RevisionProyecto
    {
        private static StringBuilder log;
        private static int problemas;

        [MenuItem("Dark Mutant/Entorno/Revisión del proyecto")]
        public static void Revisar()
        {
            log = new StringBuilder("[Revisión del proyecto]\n");
            problemas = 0;

            // Escenas del build
            var escenas = EditorBuildSettings.scenes;
            log.AppendLine("Escenas del build:");
            foreach (var e in escenas) log.AppendLine("  " + (e.enabled ? "[x] " : "[ ] ") + e.path);
            if (escenas.Length == 0) Mal("No hay escenas en Build Settings");

            var activa = EditorSceneManager.GetActiveScene();
            log.AppendLine("Escena abierta: " + activa.path);

            // Scripts faltantes y referencias rotas en la escena abierta
            int faltantes = 0, rotas = 0;
            foreach (GameObject root in activa.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    int m = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                    if (m > 0) { faltantes += m; Mal("Script faltante en " + Ruta(t)); }
                    foreach (Component c in t.GetComponents<Component>())
                    {
                        if (c == null) continue;
                        var so = new SerializedObject(c);
                        var p = so.GetIterator();
                        while (p.NextVisible(true))
                        {
                            if (p.propertyType != SerializedPropertyType.ObjectReference) continue;
                            if (p.objectReferenceValue == null && TieneId(p))
                            {
                                rotas++;
                                if (rotas <= 40) Mal("Referencia rota: " + Ruta(t) + " > " + c.GetType().Name + "." + p.propertyPath);
                            }
                        }
                    }
                }
            log.AppendLine("Scripts faltantes: " + faltantes + " · referencias rotas: " + rotas);

            if (activa.name == "Mundo") RevisarMundo();
            log.AppendLine(problemas == 0 ? "RESULTADO: todo en orden." : "RESULTADO: " + problemas + " problema(s).");
            Debug.Log(log.ToString());
            try { System.IO.File.WriteAllText("Logs/Revision.txt", log.ToString()); } catch { }
        }

        private static void RevisarMundo()
        {
            string[] clave = { "Jereth_World", "Criatura_Modelo", "Nino_Fogata", "Cooper_Lab", "ProgressionDirector_World",
                               "FiltroSangre_Canvas", "DialogoSubtitulos", "Escondites_Exteriores", "Player", "Terreno" };
            foreach (string n in clave) if (Buscar(n) == null) Mal("Falta el objeto " + n);

            // Criatura: solo el modelo debe verse (la cápsula de prueba va apagada)
            GameObject j = Buscar("Jereth_World");
            if (j != null)
            {
                Renderer raiz = j.GetComponent<Renderer>();
                if (raiz != null && raiz.enabled) Mal("La cápsula de prueba de Jereth_World está visible (MeshRenderer encendido)");
                foreach (string comp in new[] { "CreatureAI", "AnimadorCriatura", "LatenciaCriatura", "AvisosCriatura", "CreatureCaptureJumpscare" })
                    if (j.GetComponent(comp) == null) Mal("Jereth_World sin " + comp);
                Transform modelo = j.transform.Find("Criatura_Modelo");
                Animator an = modelo != null ? modelo.GetComponent<Animator>() : null;
                if (an == null || an.runtimeAnimatorController == null) Mal("Criatura_Modelo sin Animator/controlador");
                else log.AppendLine("Criatura: escala " + modelo.localScale.x.ToString("0.###") + ", controlador " + an.runtimeAnimatorController.name);
            }

            // Escondites exteriores
            int esc = 0;
            foreach (Component hs in Object.FindObjectsByType<HidingSpot>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(hs);
                if (so.FindProperty("hidePoint")?.objectReferenceValue == null || so.FindProperty("exitPoint")?.objectReferenceValue == null)
                    Mal("Escondite sin punto de entrada/salida: " + Ruta(hs.transform));
                esc++;
            }
            log.AppendLine("Escondites en la escena: " + esc);

            // Objetivos
            GameObject pd = Buscar("ProgressionDirector_World");
            if (pd != null)
            {
                Component dir = pd.GetComponent("ProgressionDirector");
                var steps = new SerializedObject(dir).FindProperty("steps");
                var ids = new List<string>();
                for (int i = 0; i < steps.arraySize; i++) ids.Add(steps.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue);
                log.AppendLine("Objetivos: " + string.Join(" > ", ids));
                if (!ids.Contains("go_campfire")) Mal("Falta el objetivo go_campfire");
            }
        }

        // ---------------------------------------------------------------- pruebas en Play

        [MenuItem("Dark Mutant/Entorno/Probar: despertar criatura (en Play)")]
        public static void DespertarCriatura()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Entra a Play primero."); return; }
            GameProgress.SetFlag(GameProgress.DoorOpenFlag("door.world.cabin02"));
            Debug.Log("[Prueba] Bandera de la puerta de la cabaña 2 activada: la criatura debe aparecer en su patrulla.");
        }

        [MenuItem("Dark Mutant/Entorno/Probar: activar fogata (en Play)")]
        public static void ActivarFogata()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Entra a Play primero."); return; }
            GameProgress.SetFlag(GameProgress.PickupFlag("key.world.cabin03"));
            Debug.Log("[Prueba] Llave de la cabaña 3 marcada: el niño debe aparecer en la fogata.");
        }

        // ---------------------------------------------------------------- utilidades

        // Referencia "Missing": el campo guarda un id pero el objeto ya no existe.
        // Se lee por reflexión para funcionar en Unity 6.6 (EntityId) y en versiones anteriores (int).
        private static readonly System.Reflection.PropertyInfo PropId =
            typeof(SerializedProperty).GetProperty("objectReferenceEntityIdValue") ??
            typeof(SerializedProperty).GetProperty("objectReferenceInstanceIDValue");

        private static bool TieneId(SerializedProperty p)
        {
            if (PropId == null) return false;
            object id = PropId.GetValue(p);
            if (id == null) return false;
            object vacio = id.GetType().IsValueType ? System.Activator.CreateInstance(id.GetType()) : null;
            return !id.Equals(vacio) && id.ToString() != "0";
        }

        private static void Mal(string s) { problemas++; log.AppendLine("  !! " + s); }

        private static GameObject Buscar(string n)
        {
            foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == n) return t.gameObject;
            return null;
        }

        private static string Ruta(Transform t)
        {
            string r = t.name;
            while (t.parent != null) { t = t.parent; r = t.name + "/" + r; }
            return r;
        }
    }
}
#endif
