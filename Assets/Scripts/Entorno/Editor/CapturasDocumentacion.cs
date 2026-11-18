#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DarkMutant.EntornoEditor
{
    /// Recorrido automático en Play que toma capturas reales de la vista del jugador (con HUD, linterna,
    /// diálogos y documentos) para la documentación. Guarda las imágenes en Logs/Documentacion.
    public static class CapturasDocumentacion
    {
        private const string Carpeta = "Logs/Documentacion";
        private const int Escala = 2; // la vista Game maximizada se guarda al doble de resolución

        private struct Paso
        {
            public string nombre;      // archivo (vacío = solo acción)
            public Action accion;      // se ejecuta al empezar el paso
            public float espera;       // segundos reales antes de la captura
            public Action despues;     // se ejecuta después de la captura
        }

        private static readonly List<Paso> pasos = new List<Paso>();
        private static int indice;
        private static double siguiente;
        private static bool capturado;
        private static EditorWindow gameView;
        private static readonly List<string> hechos = new List<string>();

        [MenuItem("Dark Mutant/Documentación/Tomar capturas del juego (en Play, escena Mundo)")]
        public static void Iniciar()
        {
            if (!Application.isPlaying || EditorSceneManager.GetActiveScene().name != "Mundo")
            {
                EditorUtility.DisplayDialog("Capturas", "Abre la escena Mundo y entra a Play primero.", "OK");
                return;
            }
            Directory.CreateDirectory(Carpeta);
            hechos.Clear();
            Preparar();
            MaximizarGame(true);
            SinPausa();
            indice = -1;
            Avanzar();
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        [MenuItem("Dark Mutant/Documentación/Captura de la vista Game (en Play)")]
        public static void CapturaSuelta()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Entra a Play primero."); return; }
            Directory.CreateDirectory(Carpeta);
            string n = EditorSceneManager.GetActiveScene().name + "_" + DateTime.Now.ToString("HHmmss");
            ScreenCapture.CaptureScreenshot(Path.Combine(Carpeta, n + ".png"), Escala);
            Debug.Log("[Documentación] captura " + n);
        }

        // ------------------------------------------------------------------ recorrido

        private static void Preparar()
        {
            pasos.Clear();
            // Escenarios con la linterna encendida, tal como los ve el jugador
            Vista("01_inicio_cabana1", new Vector3(84f, 10.2f, 159f), new Vector3(87.1f, 10.8f, 162.1f), 1.5f, () =>
            {
                FlashlightPickup fp = Object.FindAnyObjectByType<FlashlightPickup>(FindObjectsInactive.Include);
                if (fp != null && PlayerRig.Instance != null) fp.Interact(PlayerRig.Instance);
            });
            Vista("02_cabana1_exterior", new Vector3(101f, 10.2f, 149f), new Vector3(85f, 11.6f, 160f), 1.2f);
            Vista("03_bosque_sendero", new Vector3(120f, 10.2f, 130f), new Vector3(140f, 11.5f, 112f), 1.2f);
            Vista("04_llave_bosque", new Vector3(127.5f, 10.2f, 119.5f), new Vector3(131.1f, 10.2f, 116.9f), 1.2f);
            Vista("05_cabana2_exterior", new Vector3(171f, 10.2f, 112f), new Vector3(185f, 11.6f, 95f), 1.2f);
            Vista("06_cabana2_interior", new Vector3(186.5f, 10.2f, 94f), new Vector3(182.5f, 10.8f, 97.1f), 1.2f);
            // El niño aparece al tener la llave de la cabaña 3
            Vista("07_fogata", new Vector3(199f, 10.2f, 156.3f), new Vector3(203.1f, 10.9f, 161.1f), 1.5f,
                  () => GameProgress.SetFlag(GameProgress.PickupFlag("key.world.cabin03")));
            Vista("08_cabana3_exterior", new Vector3(211f, 10.2f, 211f), new Vector3(225f, 11.6f, 225f), 1.2f);
            Vista("09_cabana3_interior", new Vector3(224.1f, 10.2f, 222.7f), new Vector3(227.9f, 11f, 223.6f), 1.2f);
            Vista("10_escondite_lenera", new Vector3(100.5f, 10.2f, 146.5f), new Vector3(97f, 10.9f, 150f), 1.2f);
            Vista("11_escondite_contenedor", new Vector3(135.5f, 10.2f, 128.5f), new Vector3(132f, 10.9f, 132f), 1.2f);
            Vista("12_laboratorio_exterior", new Vector3(320f, 10.2f, 169f), new Vector3(331f, 12f, 165f), 1.2f);
            Vista("13_laboratorio_interior", new Vector3(331.5f, 10.4f, 165.5f), new Vector3(340f, 11.2f, 164f), 1.5f);
            Vista("14_laboratorio_capsula", new Vector3(336f, 10.4f, 165.5f), new Vector3(338.2f, 11.2f, 169.3f), 1.2f);
            Vista("15_laboratorio_quirofano", new Vector3(338.5f, 10.4f, 157.5f), new Vector3(336.3f, 10.9f, 154.8f), 1.2f);

            // Interfaz: diálogo, documentos, panel de código e inventario
            Ui("16_dialogo_fogata", 4f, () =>
            {
                Teleport(new Vector3(196f, 10.2f, 152f), new Vector3(203.1f, 10.9f, 161.1f));
                GameObject n = Buscar("Nino_Fogata");
                ConversationInteractable c = n != null ? n.GetComponentInChildren<ConversationInteractable>(true) : null;
                if (c != null && DialogueCanvas.Instance != null) DialogueCanvas.Instance.Open(c);
            });
            Ui("17_expediente", 1.2f, () => Interactuar("File_World_lab_emilio"));
            Ui("18_nota", 1.2f, () => Interactuar("Note_World_cabin02_b"));
            Ui("19_panel_codigo", 1.2f, () => Interactuar("CodeKey"));
            Ui("20_inventario", 1.2f, () => { NotesUI ui = Object.FindAnyObjectByType<NotesUI>(FindObjectsInactive.Include); if (ui != null) ui.OpenArchive(); });

            pasos.Add(new Paso { nombre = "21_escondido", espera = 1.8f, accion = () =>
            {
                GameObject e = Buscar("HidingSpot_Escondite_Lenera_C1");
                HidingSpot hs = e != null ? e.GetComponent<HidingSpot>() : null;
                if (hs != null && PlayerRig.Instance != null) PlayerRig.Instance.Hiding.TryEnter(hs);
            }, despues = () => { if (PlayerRig.Instance != null && PlayerRig.Instance.Hiding.IsHidden) PlayerRig.Instance.Hiding.Exit(); } });
            // La criatura: se despierta y persigue (aparece el aviso de esconderse)
            pasos.Add(new Paso { nombre = "22_criatura_persecucion", espera = 0.7f, accion = () =>
            {
                GameProgress.SetFlag(GameProgress.DoorOpenFlag("door.world.cabin02"));
                GameObject j = Buscar("Jereth_World");
                if (j == null) return;
                Vector3 f = j.transform.forward; f.y = 0; f.Normalize();
                Vector3 c = j.transform.position;
                Teleport(c + f * 15f + Vector3.up * 0.2f, c + Vector3.up * 1.8f);
            }});
        }

        private static void Vista(string nombre, Vector3 pos, Vector3 mirar, float espera, Action extra = null)
        {
            pasos.Add(new Paso { nombre = nombre, espera = espera, accion = () => { extra?.Invoke(); Teleport(pos, mirar); Linterna(true); } });
        }

        private static void Ui(string nombre, float espera, Action abrir)
        {
            pasos.Add(new Paso { nombre = nombre, espera = espera, accion = abrir, despues = Cerrar });
        }

        private static void Tick()
        {
            if (!Application.isPlaying) { Terminar("se salió de Play"); return; }
            if (EditorApplication.timeSinceStartup < siguiente) return;
            Paso p = pasos[indice];
            SinPausa();
            if (!capturado)
            {
                if (!string.IsNullOrEmpty(p.nombre))
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(Carpeta, p.nombre + ".png"), Escala);
                    hechos.Add(p.nombre);
                }
                capturado = true;
                siguiente = EditorApplication.timeSinceStartup + 0.6; // deja que se escriba el archivo
                return;
            }
            try { p.despues?.Invoke(); } catch (Exception e) { Debug.LogWarning("[Documentación] " + p.nombre + ": " + e.Message); }
            Avanzar();
        }

        private static void Avanzar()
        {
            indice++;
            if (indice >= pasos.Count) { Terminar(null); return; }
            Paso p = pasos[indice];
            capturado = false;
            try { p.accion?.Invoke(); } catch (Exception e) { Debug.LogWarning("[Documentación] " + p.nombre + ": " + e.Message); }
            siguiente = EditorApplication.timeSinceStartup + p.espera;
        }

        private static void Terminar(string motivo)
        {
            EditorApplication.update -= Tick;
            MaximizarGame(false);
            string s = "[Documentación] " + hechos.Count + " capturas en " + Path.GetFullPath(Carpeta) +
                       (motivo != null ? " (detenido: " + motivo + ")" : "") + "\n" + string.Join("\n", hechos);
            Debug.Log(s);
            try { File.WriteAllText(Path.Combine(Carpeta, "lista.txt"), s); } catch { }
        }

        // ------------------------------------------------------------------ utilidades

        // Durante el recorrido el juego no debe pausarse al perder el foco (clics en los menús del editor).
        // Solo cambia valores en Play: no se guarda en la escena.
        private static void SinPausa()
        {
            GameStateManager gm = GameStateManager.Instance;
            if (gm == null) return;
            const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(GameStateManager).GetField("pauseOnFocusLoss", F)?.SetValue(gm, false);
            typeof(GameStateManager).GetField("focusLost", F)?.SetValue(gm, false);
            if (gm.State == GameState.Paused) gm.Resume();
        }

        private static void Teleport(Vector3 pos, Vector3 mirar)
        {
            PlayerRig rig = PlayerRig.Instance;
            if (rig == null) return;
            Vector3 d = mirar - pos;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            rig.Motor.TeleportTo(pos, yaw);
            float horiz = new Vector2(d.x, d.z).magnitude;
            Transform cam = rig.Motor.CameraRoot;
            float ojo = cam != null ? cam.position.y - rig.transform.position.y : 1.6f;
            float pitch = -Mathf.Atan2(mirar.y - (pos.y + ojo), Mathf.Max(0.1f, horiz)) * Mathf.Rad2Deg;
            FieldInfo f = typeof(PlayerMotor).GetField("pitch", BindingFlags.Instance | BindingFlags.NonPublic);
            if (f != null) f.SetValue(rig.Motor, Mathf.Clamp(pitch, -80f, 80f));
            if (cam != null) cam.localRotation = Quaternion.Euler(Mathf.Clamp(pitch, -80f, 80f), 0f, 0f);
        }

        private static void Linterna(bool encender)
        {
            Flashlight fl = PlayerRig.Instance != null ? PlayerRig.Instance.Flashlight : null;
            if (fl == null) return;
            fl.SetCharge(100f);
            if (fl.IsOn != encender) fl.TryToggle();
        }

        private static void Interactuar(string nombre)
        {
            GameObject g = Buscar(nombre);
            Interactable it = g != null ? g.GetComponentInChildren<Interactable>(true) : null;
            if (it != null && PlayerRig.Instance != null) it.Interact(PlayerRig.Instance);
            else Debug.LogWarning("[Documentación] no se pudo abrir " + nombre);
        }

        private static void Cerrar()
        {
            if (DialogueCanvas.Instance != null) DialogueCanvas.Instance.Close();
            ImageInspectionUI img = Object.FindAnyObjectByType<ImageInspectionUI>(FindObjectsInactive.Include);
            if (img != null) img.Close();
            CodeLockCanvas code = Object.FindAnyObjectByType<CodeLockCanvas>(FindObjectsInactive.Include);
            if (code != null) code.Close();
            NotesUI notes = Object.FindAnyObjectByType<NotesUI>(FindObjectsInactive.Include);
            if (notes != null) notes.CloseReading();
            if (GameStateManager.Instance != null && GameStateManager.Instance.State == GameState.Reading)
                GameStateManager.Instance.CloseReading();
        }

        private static void MaximizarGame(bool max)
        {
            Type t = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
            if (t == null) return;
            if (gameView == null) gameView = EditorWindow.GetWindow(t);
            if (gameView != null) { gameView.Focus(); gameView.maximized = max; }
        }

        private static GameObject Buscar(string n)
        {
            foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == n) return t.gameObject;
            return null;
        }
    }
}
#endif
