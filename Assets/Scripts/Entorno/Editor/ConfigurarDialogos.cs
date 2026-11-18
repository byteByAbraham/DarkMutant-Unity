#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkMutant.EntornoEditor
{
    /// Herramienta de entorno: diálogos de la fogata (Jereth) y del Dr. Cooper, y ajustes para publicar en itch.io.
    /// Menú: Dark Mutant > Entorno > Configurar Diálogos / Preparar para itch.io. Se puede ejecutar varias veces.
    public static class ConfigurarDialogos
    {
        private const string V = "VADRIK", J = "JERETH", C = "DR. COOPER", N = "—";
        private static StringBuilder log;

        private struct Op { public string t; public int n; public Op(string t, int n) { this.t = t; this.n = n; } }
        private struct Nodo { public string who, text; public Op[] ops; }

        private static Nodo L(string who, string text, params Op[] ops)
            => new Nodo { who = who, text = text, ops = ops.Length > 0 ? ops : new[] { new Op("Continuar", -1) } };
        private static Op O(string t, int n) => new Op(t, n);
        private static Op Sig(int n) => new Op("Continuar", n);

        [MenuItem("Dark Mutant/Entorno/Configurar Diálogos")]
        public static void Run()
        {
            log = new StringBuilder("[Diálogos] Resultado:\n");
            Undo.IncrementCurrentGroup();
            int g = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configurar Diálogos");
            Fogata();
            Cooper();
            Objetivo();
            Undo.CollapseUndoOperations(g);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log(log.ToString());
            try { System.IO.Directory.CreateDirectory("Logs"); System.IO.File.WriteAllText("Logs/ConfigurarDialogos.txt", log.ToString()); } catch { }
        }

        // ------------------------------------------------------------------ fogata

        private static void Fogata()
        {
            GameObject nino = Find("Nino_Fogata");
            if (nino == null) { Fail("Nino_Fogata"); return; }
            Op a3 = O("Vámonos de aquí. No estamos seguros.", 6), b3 = O("Ven, hijo. Quiero abrazarte.", 6);
            Op a2 = O("¿Qué pasó después de que me dormí?", 4), b2 = O("¿Cómo lograste salir del laboratorio?", 5);
            Nodo[] nodos =
            {
                /*0*/ L(V, "¿Jereth...? ¡Hijo! ¿De verdad eres tú?", Sig(1)),
                /*1*/ L(J, "¡Papá! Sabía que vendrías.", O("¿Estás bien? ¿Te hicieron daño?", 2), O("¡Gracias a Dios! Te he estado buscando.", 3)),
                /*2*/ L(J, "Estoy bien, papá. Ya no me duele nada.", a2, b2),
                /*3*/ L(J, "Yo también te buscaba. Te escuchaba llamarme entre los árboles.", a2, b2),
                /*4*/ L(J, "El doctor me dio otra medicina... y después todo se puso oscuro.", a3, b3),
                /*5*/ L(J, "La puerta se abrió sola. Corrí y corrí hasta llegar aquí.", a3, b3),
                /*6*/ L(N, "<i>Jereth se levanta y extiende los brazos. Vadrik se acerca para abrazarlo...</i>", O("Abrazarlo", -1)),
            };
            ConversationInteractable conv = SetupConversation(nino, "Jereth", "fogata.jereth", "event.fogata.finished", nodos);

            Transform modelo = nino.transform.Find("Nino_Modelo");
            EventoTrasDialogo ev = nino.GetComponent<EventoTrasDialogo>();
            if (ev == null) ev = Undo.AddComponent<EventoTrasDialogo>(nino);
            SerializedObject so = new SerializedObject(ev);
            so.FindProperty("conversacion").objectReferenceValue = conv;
            so.FindProperty("retraso").floatValue = 0.6f;
            SetObjects(so.FindProperty("ocultar"), modelo != null ? new Object[] { modelo.gameObject } : new Object[0]);
            Collider col = nino.GetComponent<Collider>();
            SetObjects(so.FindProperty("collidersAQuitar"), col != null ? new Object[] { col } : new Object[0]);
            so.FindProperty("animator").objectReferenceValue = null;
            so.FindProperty("triggerAnimacion").stringValue = "";
            so.FindProperty("estadoFinal").stringValue = "";
            so.FindProperty("desactivarConversacion").boolValue = true;
            SetStrings(so.FindProperty("mensajes"), new[] { "Vadrik: ¡¿QUÉ DEMONIOS?!", "Vadrik: Jereth... ¿Qué está pasando conmigo?" });
            so.FindProperty("intervaloMensajes").floatValue = 3f;
            so.ApplyModifiedProperties();
            Ok("Fogata: diálogo de 3 elecciones con Jereth; al terminar desaparece y Vadrik reacciona (evento 'Al Terminar' listo para el jumpscare)");
        }

        // ------------------------------------------------------------------ Cooper

        private static void Cooper()
        {
            GameObject coo = Find("Cooper_Lab");
            if (coo == null) { Fail("Cooper_Lab"); return; }
            Nodo[] nodos =
            {
                /*0*/  L(V, "¿Doctor Cooper? ¿Qué pasó aquí?", Sig(1)),
                /*1*/  L(C, "Vadrik... ¿Cómo llegó hasta aquí?", O("Eso no importa. ¿Dónde está mi hijo?", 2), O("¿Qué pasó con el laboratorio?", 3)),
                /*2*/  L(C, "Jereth... Necesito explicarle algo.", Sig(4)),
                /*3*/  L(C, "Hubo un problema con el experimento...", Sig(4)),
                /*4*/  L(C, "El tratamiento no funcionó como esperaba.", O("¿Qué quiere decir con eso?", 5), O("¿Le pasó algo a Jereth?", 6)),
                /*5*/  L(C, "Su cuerpo empezó a cambiar. Intenté detenerlo, pero no pude.", Sig(7)),
                /*6*/  L(C, "Sí... Su organismo reaccionó mal al tratamiento.", Sig(7)),
                /*7*/  L(V, "¿Dónde está ahora?", Sig(8)),
                /*8*/  L(C, "Salió del laboratorio después de atacarme.", O("¿Jereth le hizo eso?", 9), O("¿Por qué lo atacó?", 10)),
                /*9*/  L(C, "Sí. Pero ya no tenía el mismo aspecto.", Sig(11)),
                /*10*/ L(C, "No lo sé. Dejó de responder a todo lo que le decía.", Sig(11)),
                /*11*/ L(C, "¿Se encontró con algo extraño mientras venía?", O("Sí, algo me estuvo siguiendo por el bosque.", 12), O("Vi una criatura. ¿Qué tiene que ver con Jereth?", 13)),
                /*12*/ L(C, "Era Jereth, Vadrik.", Sig(14)),
                /*13*/ L(C, "Esa criatura... es su hijo.", Sig(14)),
                /*14*/ L(V, "No entiendo... ¿Cómo pudo pasar eso?", Sig(15)),
                /*15*/ L(C, "El experimento cambió su cuerpo. No sé cómo revertirlo.", O("¿Entonces no puede hacer nada?", 16), O("¿Mi hijo sigue vivo?", 17)),
                /*16*/ L(C, "No... Lo intenté, pero no encontré una solución.", Sig(18)),
                /*17*/ L(C, "Sí, pero ya no es como antes.", Sig(18)),
                /*18*/ L(C, "Dejé los resultados del experimento en el escritorio.", O("¿Por qué no me dijo lo que estaba haciendo?", 19), O("¿Y ahora qué se supone que haga?", 20)),
                /*19*/ L(C, "Pensé que podría funcionar. Me equivoqué.", Sig(21)),
                /*20*/ L(C, "No lo sé, Vadrik... Lo siento.", Sig(21)),
                /*21*/ L(N, "<i>Cooper baja la cabeza y deja de responder.</i>", Sig(22)),
                /*22*/ L(V, "¿Doctor...?", Sig(23)),
                /*23*/ L(N, "<i>No hay respuesta.</i>", Sig(24)),
                /*24*/ L(V, "Mierda...", O("Terminar", -1)),
            };
            ConversationInteractable conv = SetupConversation(coo, "Dr. Cooper", "lab.cooper", "dialogue.cooper.done", nodos);

            Transform modelo = coo.transform.Find("Cooper_Modelo");
            Animator an = modelo != null ? modelo.GetComponent<Animator>() : null;
            EventoTrasDialogo ev = coo.GetComponent<EventoTrasDialogo>();
            if (ev == null) ev = Undo.AddComponent<EventoTrasDialogo>(coo);
            SerializedObject so = new SerializedObject(ev);
            so.FindProperty("conversacion").objectReferenceValue = conv;
            so.FindProperty("retraso").floatValue = 0f;
            SetObjects(so.FindProperty("ocultar"), new Object[0]);
            SetObjects(so.FindProperty("collidersAQuitar"), new Object[0]);
            so.FindProperty("animator").objectReferenceValue = an;
            so.FindProperty("triggerAnimacion").stringValue = "Morir";
            so.FindProperty("estadoFinal").stringValue = "Morir";
            so.FindProperty("desactivarConversacion").boolValue = true;
            SetStrings(so.FindProperty("mensajes"), new string[0]);
            so.ApplyModifiedProperties();
            Ok("Cooper: diálogo de 6 elecciones; al terminar reproduce su animación de muerte");
        }

        /// Paso de progreso: hablar con Cooper antes de buscar el expediente.
        private static void Objetivo()
        {
            GameObject go = Find("ProgressionDirector_World");
            Component pd = go != null ? go.GetComponent("ProgressionDirector") : null;
            if (pd == null) { Fail("ProgressionDirector_World"); return; }
            SerializedObject so = new SerializedObject(pd);
            SerializedProperty steps = so.FindProperty("steps");
            int old = Index(steps, "talk_cooper");
            if (old >= 0) steps.DeleteArrayElementAtIndex(old);
            int at = Index(steps, "enter_lab");
            if (at < 0) { Fail("paso enter_lab"); return; }
            steps.InsertArrayElementAtIndex(at);
            SerializedProperty e = steps.GetArrayElementAtIndex(at + 1);
            e.FindPropertyRelative("id").stringValue = "talk_cooper";
            e.FindPropertyRelative("objective").stringValue = "Habla con el Dr. Cooper.";
            SerializedProperty r = e.FindPropertyRelative("requirements");
            r.arraySize = 1;
            r.GetArrayElementAtIndex(0).FindPropertyRelative("kind").enumValueIndex = 2; // Flag
            r.GetArrayElementAtIndex(0).FindPropertyRelative("id").stringValue = "dialogue.cooper.done";
            int truth = Index(steps, "find_truth");
            if (truth >= 0) steps.GetArrayElementAtIndex(truth).FindPropertyRelative("objective").stringValue = "Busca los resultados del experimento en el quirofano.";
            so.ApplyModifiedProperties();
            Ok("Objetivo nuevo: 'Habla con el Dr. Cooper' antes de buscar el expediente");
        }

        private static int Index(SerializedProperty steps, string id)
        {
            for (int i = 0; i < steps.arraySize; i++)
                if (steps.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id) return i;
            return -1;
        }

        [MenuItem("Dark Mutant/Entorno/Probar diálogo: fogata (en Play)")]
        public static void ProbarFogata() => Probar("Nino_Fogata");

        [MenuItem("Dark Mutant/Entorno/Probar diálogo: Cooper (en Play)")]
        public static void ProbarCooper() => Probar("Cooper_Lab");

        private static void Probar(string name)
        {
            if (!Application.isPlaying) { Debug.LogWarning("[Diálogos] Entra a Play primero."); return; }
            GameObject go = GameObject.Find(name);
            ConversationInteractable c = go != null ? go.GetComponent<ConversationInteractable>() : null;
            if (c == null || DialogueCanvas.Instance == null) { Debug.LogWarning("[Diálogos] No se pudo abrir " + name); return; }
            if (GameStateManager.Instance != null && GameStateManager.Instance.State == GameState.Paused) GameStateManager.Instance.Resume();
            DialogueCanvas.Instance.Open(c);
        }

        // ------------------------------------------------------------------ itch.io

        [MenuItem("Dark Mutant/Entorno/Preparar para itch.io")]
        public static void Itch()
        {
            log = new StringBuilder("[itch.io] Ajustes:\n");
            PlayerSettings.productName = "Dark Mutant";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SplashScreen.showUnityLogo = true;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.darkmutant.game");
            Ok("Nombre: Dark Mutant, versión 1.0.0, 1920x1080 pantalla completa");

            // Ícono: el fondo del menú principal si existe
            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Testing/UI/Menu/MenuLogo.png")
                ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Testing/UI/Menu/Bg_MainMenu.png");
            if (icon != null) { PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any); Ok("Ícono: " + icon.name); }
            else Ok("Ícono: no se encontró imagen de fondo, se queda el de Unity");

            // Escenas del build: menú y mundo, en ese orden
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Mundo.unity", true),
            };
            Ok("Escenas del build: MainMenu (0) y Mundo (1)");
            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString());
            try { System.IO.File.WriteAllText("Logs/PrepararItch.txt", log.ToString()); } catch { }
        }

        [MenuItem("Dark Mutant/Entorno/Construir para itch.io (Windows)")]
        public static void Construir()
        {
            Itch();
            string dir = "Builds/DarkMutant_Windows";
            // Si a la instalación de Unity le falta el reproductor final (Mono, no Development), se avisa
            // y se construye en modo Development para poder probar (muestra la marca "Development Build").
            string variante = EditorApplication.applicationContentsPath + "/PlaybackEngines/WindowsStandaloneSupport/Variations/win64_player_nondevelopment_mono/WindowsPlayer.exe";
            bool falta = !System.IO.File.Exists(variante);
            if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Mundo.unity" },
                locationPathName = dir + "/DarkMutant.exe",
                target = BuildTarget.StandaloneWindows64,
                options = falta ? BuildOptions.Development : BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            var sb = new StringBuilder();
            sb.AppendLine("[Build] " + s.result + " | errores: " + s.totalErrors + " | advertencias: " + s.totalWarnings +
                          " | tamaño: " + (s.totalSize / (1024f * 1024f)).ToString("F0") + " MB | tiempo: " + s.totalTime);
            sb.AppendLine(System.IO.Path.GetFullPath(dir));
            if (falta) sb.AppendLine("AVISO: falta " + variante + " en la instalación de Unity. Se construyó en modo Development. Reinstala Unity 6000.6.4f1 desde Unity Hub para el build final.");
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception) sb.AppendLine("  ERROR: " + m.content);
            if (s.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                // Quitar carpetas que no se publican y comprimir para subir a itch.io
                foreach (string d in System.IO.Directory.GetDirectories(dir, "*DoNotShip*")) System.IO.Directory.Delete(d, true);
                string zip = "Builds/DarkMutant_Windows.zip";
                if (System.IO.File.Exists(zip)) System.IO.File.Delete(zip);
                // Rutas con "/" dentro del ZIP: con "\\" (lo que genera Mono en Windows) itch.io no lo descomprime bien
                string raiz = System.IO.Path.GetFullPath(dir);
                using (var fs = new System.IO.FileStream(zip, System.IO.FileMode.Create))
                using (var za = new System.IO.Compression.ZipArchive(fs, System.IO.Compression.ZipArchiveMode.Create))
                {
                    foreach (string f in System.IO.Directory.GetFiles(raiz, "*", System.IO.SearchOption.AllDirectories))
                    {
                        string entrada = f.Substring(raiz.Length).TrimStart('\\', '/').Replace('\\', '/');
                        var e = za.CreateEntry(entrada, System.IO.Compression.CompressionLevel.Optimal);
                        using (var dst = e.Open())
                        using (var src = System.IO.File.OpenRead(f)) src.CopyTo(dst);
                    }
                }
                sb.AppendLine("ZIP para itch.io: " + System.IO.Path.GetFullPath(zip) + " (" + (new System.IO.FileInfo(zip).Length / (1024f * 1024f)).ToString("F0") + " MB)");
            }
            Debug.Log(sb.ToString());
            try { System.IO.File.WriteAllText("Logs/Build.txt", sb.ToString()); } catch { }
        }

        // ------------------------------------------------------------------ utilidades

        private static ConversationInteractable SetupConversation(GameObject go, string nombre, string id, string flag, Nodo[] nodos)
        {
            ConversationInteractable conv = go.GetComponent<ConversationInteractable>();
            if (conv == null) conv = Undo.AddComponent<ConversationInteractable>(go);
            SerializedObject so = new SerializedObject(conv);
            so.FindProperty("objectName").stringValue = nombre;
            so.FindProperty("prompt").stringValue = "Hablar";
            so.FindProperty("conversationId").stringValue = id;
            so.FindProperty("onlyOnce").boolValue = true;
            // requiredFlag lo controla "Ajustes finales" (la fogata pide la llave de la cabaña 3)
            so.FindProperty("flagOnFinish").stringValue = flag;
            SerializedProperty arr = so.FindProperty("nodes");
            arr.arraySize = nodos.Length;
            for (int i = 0; i < nodos.Length; i++)
            {
                SerializedProperty n = arr.GetArrayElementAtIndex(i);
                n.FindPropertyRelative("speaker").stringValue = nodos[i].who;
                n.FindPropertyRelative("text").stringValue = nodos[i].text;
                SerializedProperty ch = n.FindPropertyRelative("choices");
                ch.arraySize = nodos[i].ops.Length;
                for (int k = 0; k < nodos[i].ops.Length; k++)
                {
                    SerializedProperty c = ch.GetArrayElementAtIndex(k);
                    c.FindPropertyRelative("text").stringValue = nodos[i].ops[k].t;
                    c.FindPropertyRelative("nextNode").intValue = nodos[i].ops[k].n;
                    c.FindPropertyRelative("requiredFlag").stringValue = "";
                    c.FindPropertyRelative("hiddenIfFlag").stringValue = "";
                    c.FindPropertyRelative("setFlag").stringValue = "";
                }
            }
            so.ApplyModifiedProperties();
            return conv;
        }

        private static void SetObjects(SerializedProperty p, Object[] items)
        {
            p.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static void SetStrings(SerializedProperty p, string[] items)
        {
            p.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).stringValue = items[i];
        }

        private static GameObject Find(string name)
        {
            foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                Transform t = Deep(root.transform, name);
                if (t != null) return t.gameObject;
            }
            return null;
        }

        private static Transform Deep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { Transform r = Deep(c, name); if (r != null) return r; }
            return null;
        }

        private static void Ok(string s) => log.AppendLine("  OK  " + s);
        private static void Fail(string s) { log.AppendLine("  !!  FALTA: " + s); Debug.LogWarning("[Diálogos] Falta: " + s); }
    }
}
#endif
