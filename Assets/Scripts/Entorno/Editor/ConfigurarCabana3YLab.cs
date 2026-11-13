#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkMutant.EntornoEditor
{
    /// Herramienta de una sola vez (entorno): deja jugables la Cabaña 3 y el laboratorio
    /// usando los objetos de gameplay que ya existen en la escena. No modifica scripts del juego.
    /// Menú: Dark Mutant > Entorno > Configurar Cabaña 3 y Laboratorio. Se puede ejecutar varias veces.
    public static class ConfigurarCabana3YLab
    {
        internal const string M = "Assets/Art/Environment/";
        internal static StringBuilder log;

        // Marco de cada FBX: Unity puede invertir ejes al importar. Se detecta con una pieza de referencia.
        internal sealed class Frame
        {
            public Transform root; public float sx = 1f, sz = 1f;
            public Vector3 P(float x, float y, float z) => root.TransformPoint(new Vector3(sx * x, y, sz * z));
            public Vector3 D(float x, float y, float z) => root.TransformDirection(new Vector3(sx * x, y, sz * z)).normalized;
        }

        [MenuItem("Dark Mutant/Entorno/Configurar Cabaña 3 y Laboratorio")]
        public static void Run()
        {
            log = new StringBuilder("[C3 + Lab] Resultado:\n");
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configurar Cabaña 3 y Laboratorio");

            CabanaTres();
            Laboratorio();
            Objetivos();

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString());
        }

        // =================================================================== CABAÑA 3

        internal static void CabanaTres()
        {
            GameObject cab3 = Find("Cabana_3");
            Transform interior = cab3 != null ? Deep(cab3.transform, "Cabana3_Interior") : null;
            if (interior == null) { Fail("Cabana_3/Cabana3_Interior"); return; }
            Frame f = MakeFrame(interior, "C3_Escritorio", new Vector3(2.95f, 0.6f, 0.65f), "C3_Closet_Escondite", new Vector3(1.065f, 0.6f, 3.45f));
            GameObject porch = Find("Note_World_cabin01");
            Vector3 p;

            // 1. Fusible 2 sobre el escritorio (se respeta la posición del usuario si está sobre la madera)
            GameObject fuse = Find("Fuse_World_cabin03");
            if (fuse == null) { GameObject f1 = Find("Fuse_World"); if (f1 != null) fuse = Clone(f1, "Fuse_World_cabin03"); }
            if (fuse != null)
            {
                Undo.RegisterFullObjectHierarchyUndo(fuse, "fuse");
                Undo.SetTransformParent(fuse.transform, null, "fuse root");
                Vector3 at = fuse.transform.position;
                float top = TopAt(at + Vector3.up * 0.4f, 1f, Deep(interior, "C3_Escritorio"), FindT("COL_C3_Escritorio"));
                if (float.IsNaN(top) || Mathf.Abs(top - at.y) > 0.06f)
                {
                    Vector3 q = f.P(2.55f, 1.8f, 0.95f);
                    top = TopAt(q, 1f, Deep(interior, "C3_Escritorio"), FindT("COL_C3_Escritorio"));
                    at = new Vector3(q.x, float.IsNaN(top) ? f.P(0, 1.366f, 0).y : top, q.z);
                    fuse.transform.position = at;
                    log.AppendLine("  ..  fusible reubicado al frente del escritorio");
                }
                SetupPickup(fuse, M + "Models/Interactivos/Prop_Fusible.fbx", "Prop_Fusible", new Vector3(0.06f, 0.04f, 0.06f));
                Lift(fuse, float.IsNaN(top) ? at.y : top);
                SetStr(fuse, "FusePickup", "fuseId", "fuse.world.lab02");
                SetStr(fuse, "FusePickup", "fuseTitle", "Fusible de cerámica");
                SetStr(fuse, "FusePickup", "fuseDescription", "El segundo fusible. Estaba sobre el escritorio de Cooper.");
                SetStr(fuse, "FusePickup", "objectiveAfterPickup", "");
                Ok("Fusible 2 sobre el escritorio " + fuse.transform.position.ToString("F2"));
            }
            else Fail("Fuse_World_cabin03");

            // 2. Escondite en el clóset
            SetupHiding(interior, f);

            // 3. Batería sobre la caja 1 del altillo
            GameObject bat = Find("Battery_World_forest02");
            if (bat != null)
            {
                Undo.RegisterFullObjectHierarchyUndo(bat, "bat");
                Undo.SetTransformParent(bat.transform, null, "bat root");
                Vector3 q = f.P(-2.7f, 4.6f, 0.6f);
                float top = TopAt(q, 1f, Deep(interior, "C3_Altillo_Caja_1"), FindT("COL_C3_Altillo_Caja_1"));
                p = new Vector3(q.x, float.IsNaN(top) ? f.P(0, 4.215f, 0).y : top, q.z);
                foreach (Renderer r in bat.GetComponentsInChildren<Renderer>(true)) if (!IsUnder(r.transform, "Bateria_Prop")) r.enabled = false;
                foreach (Collider c in bat.GetComponentsInChildren<Collider>(true)) if (c.gameObject != bat) c.enabled = false;
                bat.transform.SetPositionAndRotation(p, Quaternion.Euler(0, interior.eulerAngles.y + 30f, 0));
                SetupPickup(bat, M + "Models/Interactivos/Bateria_Prop.fbx", "Bateria_Prop", new Vector3(0.05f, 0.05f, 0.05f));
                Lift(bat, p.y);
                Ok("Batería sobre la caja del altillo " + bat.transform.position.ToString("F2"));
            }
            else Fail("Battery_World_forest02");

            // 4. Nota 3 sobre el archivero, junto al radio
            GameObject n3 = FindOrClone("Note_World_cabin03", porch);
            if (n3 != null)
            {
                Material mat = MakeMaterial(M + "Materials/Notas/nota3.mat", M + "Textures/Notas/nota3.png");
                SetupDoc(n3, M + "Models/Notas/nota3.fbx", mat, M + "Textures/Notas/nota3.png", 30f,
                    "note.world.cabin03", "Nota junto al radio",
                    "No abras si escuchas que alguien te llama.\nNo importa si reconoces su voz.", "Leer");
                PlaceFlat(n3, f, -2.47f, 1.92f, 1.2f, Deep(interior, "C3_Archivero_Metal"), FindT("COL_C3_Archivero_Metal"), f.D(-1, 0, 0.3f));
            }

            // 5. Expediente 1 (Mihai Ruther) sobre las cajas de expedientes
            GameObject exA = FindOrClone("File_World_cabin03_A", porch);
            if (exA != null)
            {
                Material mat = MakeMaterial(M + "Materials/Expedientes/Expediente1.mat", M + "Textures/Expendientes/expediente1.png");
                SetupDoc(exA, M + "Models/Expedientes/expediente1.1.fbx", mat, M + "Textures/Expendientes/expediente1.png", 30f,
                    "file.world.cabin03_mihai", "Expediente 003: Mihai Ruther",
                    "Instituto Cooper de Investigación Biológica. Expediente 003. Estado: muerto.\n\n" +
                    "Nombre: Mihai Ruther. Área: regeneración celular.\n" +
                    "Objetivo: regeneración de tejidos dañados. Resultado: regeneración persistente.\n" +
                    "Conductas: agresiva, reacciona a estímulos desconocidos.\n\n" +
                    "Estado final: procedimiento fallido, sujeto fallecido.\n\n" +
                    "\"El tejido continúa creciendo. Ya no podemos determinar qué parte sigue siendo funcional.\" — Cooper\n\n¿Aún era humano?", "Revisar");
                PlaceOnBest(exA, f, "C3_Cajas_Expedientes", "COL_C3_Cajas_Expedientes", interior, new Vector2(-1.3f, 3.35f), f.D(0, 0, 1));
            }

            // 6. Expediente 2 (Ana Radu) sobre la cómoda del altillo
            GameObject exB = FindOrClone("File_World_cabin03_B", porch);
            if (exB != null)
            {
                Material mat = MakeMaterial(M + "Materials/Expedientes/Expediente2.mat", M + "Textures/Expendientes/expediente2.png");
                SetupDoc(exB, M + "Models/Expedientes/expediente2.fbx", mat, M + "Textures/Expendientes/expediente2.png", 30f,
                    "file.world.cabin03_ana", "Expediente 021: Ana Radu",
                    "Instituto Cooper de Investigación Biológica. Unidad de Patología Experimental. Rumania, 1981.\n\n" +
                    "Expediente 021. Ana Radu. Código: EXP-021-A. Ingreso: 12/09/1981. Responsable: Dr. Cooper.\n" +
                    "Estado: experimento fallido.\n\n" +
                    "Objetivo: resistencia al deterioro celular. Resultado: crecimiento óseo irregular.\n" +
                    "Conducta: agresión ante estímulos sonoros.\n\n" +
                    "\"Ordené sellar la habitación. Los golpes continuaron tres noches más.\"", "Revisar");
                PlaceFlat(exB, f, -1.62f, 4.73f, 3.38f, Deep(interior, "C3_Altillo_Comoda"), FindT("COL_C3_Altillo_Comoda"), f.D(0, 0, 1));
            }

            // 7. Polaroid clavada en el tablero de corcho
            GameObject pol = FindOrClone("Photo_World_cabin03", porch);
            if (pol != null)
            {
                Material mat = MakeMaterial(M + "Materials/Polaroid/Polaroid1.mat", M + "Textures/Polaroid/polaroid1.png");
                SetupDoc(pol, M + "Models/Polaroid/polaroid1.fbx", mat, M + "Textures/Polaroid/polaroid1.png", 14f,
                    "photo.world.cabin03_silla", "Polaroid de la silla",
                    "Una fotografía instantánea: una silla de sujeción con correas en una sala de azulejos, junto a un monitor cardíaco.\nFecha impresa: 14/06/1981 02:17.", "Mirar");
                Vector3 face = f.P(3.3f - 0.036f - 0.012f, 0.6f + 1.58f, 0.35f);
                Vector3 outw = f.D(-1, 0, 0);
                Undo.RecordObject(pol.transform, "pol");
                pol.transform.SetPositionAndRotation(face, Quaternion.LookRotation(-outw, Vector3.up) * Quaternion.Euler(0, 0, 4f));
                Ok("Polaroid en el corcho " + face.ToString("F2"));
            }

            // 8. Pizarrón con el código y mapa del bosque, inspeccionables
            Inspectable("Board_World_cabin03", f.P(3.3f - 0.07f - 0.03f, 0.6f + 1.34f, -0.75f), f.D(-1, 0, 0), new Vector3(0.98f, 0.8f, 0.05f),
                "board.world.cabin03_code", "Pizarrón de Cooper",
                "Renglones de cálculos de dosis, tachados una y otra vez.\n\nEn un recuadro, remarcado con gis varias veces:\n\n1981\n\nDebajo, una flecha: LAB →", "Examinar");
            Inspectable("Map_World_cabin03", f.P(-3.3f + 0.02f + 0.03f, 0.6f + 1.45f, 0.35f), f.D(1, 0, 0), new Vector3(1.0f, 0.7f, 0.05f),
                "map.world.cabin03", "Mapa del bosque",
                "Tres cabañas marcadas con círculos rojos.\n\nUna línea une la tercera cabaña con un recuadro al otro lado del bosque: LAB.\n\nJunto al recuadro hay dos cruces con una nota: \"generadores\".", "Examinar");

            // 9. Punto de control al entrar a la cabaña 3
            GameObject cp = Find("Checkpoint_World_forest01");
            if (cp != null)
            {
                Vector3 c = f.P(-0.1f, 0.6f, 2.5f);
                SetupCheckpoint(cp, FloorAt(c + Vector3.up * 0.8f, c.y), f.D(0, 0, -1), new Vector3(1.4f, 2f, 1.0f));
            }
            else Fail("Checkpoint_World_forest01");
        }

        internal static void SetupHiding(Transform interior, Frame f)
        {
            GameObject hs = Find("HidingSpot_World_cabin03");
            if (hs == null) { GameObject src = Find("HidingSpot_World_forest01"); if (src != null) hs = Clone(src, "HidingSpot_World_cabin03"); }
            Transform punto = Deep(interior, "Escondite_C3_Punto");
            Transform salida = Deep(interior, "Escondite_C3_Salida");
            if (hs == null || punto == null || salida == null) { Fail("HidingSpot / Escondite_C3_Punto / Escondite_C3_Salida"); return; }
            Undo.RegisterFullObjectHierarchyUndo(hs, "hide");
            Undo.SetTransformParent(hs.transform, null, "hide root");
            Vector3 dir = salida.position - punto.position; dir.y = 0f; dir.Normalize();
            Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
            Transform hide = Deep(hs.transform, "HidePoint");
            Transform exit = Deep(hs.transform, "ExitPoint");
            Transform sample = Deep(hs.transform, "HidingSpotSample");
            hs.transform.localScale = Vector3.one;
            hs.transform.SetPositionAndRotation(punto.position, look);
            if (hide != null) hide.SetPositionAndRotation(punto.position, look);
            if (exit != null) exit.SetPositionAndRotation(salida.position, look);
            if (sample != null) sample.gameObject.SetActive(false);
            // Panel invisible en el frente del clóset (z 3.10) para el rayo de [E]
            float front = Vector3.Distance(new Vector3(punto.position.x, 0, punto.position.z), Flat(f.P(1.065f, 0, 3.06f))) ;
            BoxCollider bc = hs.GetComponent<BoxCollider>(); if (bc == null) bc = hs.AddComponent<BoxCollider>();
            bc.enabled = true; bc.isTrigger = false;
            bc.center = new Vector3(0f, (0.6f + 1.05f) - (punto.position.y - interior.position.y), front);
            bc.size = new Vector3(0.86f, 2.0f, 0.04f);
            Renderer own = hs.GetComponent<Renderer>(); if (own != null) own.enabled = false;
            Component spot = hs.GetComponent("HidingSpot");
            if (spot != null && hide != null && exit != null)
            {
                SerializedObject so = new SerializedObject(spot);
                so.FindProperty("hidePoint").objectReferenceValue = hide;
                so.FindProperty("exitPoint").objectReferenceValue = exit;
                so.ApplyModifiedProperties();
            }
            Ok("Escondite en el clóset de C3 " + hs.transform.position.ToString("F2"));
        }

        // =================================================================== LABORATORIO

        internal static void Laboratorio()
        {
            GameObject lab = Find("Laboratorio_1");
            Transform jug = lab != null ? Deep(lab.transform, "Lab_Jugable") : null;
            Transform intr = lab != null ? Deep(lab.transform, "Lab_Interior") : null;
            if (jug == null || intr == null) { Fail("Laboratorio_1 / Lab_Jugable / Lab_Interior"); return; }
            Frame fj = MakeFrame(jug, "Generador_1", new Vector3(-12f, 0.15f, 11f), "Puerta_Archivo", new Vector3(14.51f, 0.32f, 1.275f));
            Frame fi = MakeFrame(intr, "LabMob_Mesa_Quirurgica", new Vector3(10.2f, 0.32f, 3.7f), "LabMob_Consola", new Vector3(-5.55f, 0.9f, 0f));

            // Grupo con las luces y piezas que se encienden con los generadores
            GameObject energia = Find("Laboratorio_Energia");
            if (energia == null) { energia = new GameObject("Laboratorio_Energia"); Undo.RegisterCreatedObjectUndo(energia, "energia"); }
            Transform eg = energia.transform;

            Color calida = new Color(1f, 0.82f, 0.6f), fria = new Color(0.8f, 0.92f, 1f), verde = new Color(0.25f, 1f, 0.35f);
            var g1On = new List<GameObject>
            {
                MakeLight(eg, jug, "Luz_Generador_1", calida, 2.5f, 6f),
                MakeLight(eg, jug, "Luz_Indicador_1", verde, 0.8f, 1.2f),
                MakeLight(eg, jug, "Luz_Entrada", calida, 3f, 8f),
            };
            var g2On = new List<GameObject>
            {
                MakeLight(eg, jug, "Luz_Generador_2", calida, 2.5f, 6f),
                MakeLight(eg, jug, "Luz_Indicador_2", verde, 0.8f, 1.2f),
                MakeLight(eg, jug, "Luz_Salon", fria, 4f, 12f),
                MakeLight(eg, intr, "Luz_Lab_Capsula", new Color(0.4f, 1f, 0.8f), 2f, 5f),
                MakeLight(eg, intr, "Luz_Lab_Consola", new Color(0.5f, 0.9f, 1f), 1.5f, 4f),
                MakeLight(eg, intr, "Luz_Lab_Escritorio", calida, 1.5f, 4f),
                MakeLight(eg, intr, "Luz_Lab_Pasillo", fria, 2.5f, 7f),
                MakeLight(eg, intr, "Luz_Lab_Celda", fria, 1.5f, 5f),
                MakeLight(eg, intr, "Luz_Lab_Quirofano", fria, 3f, 6f),
                MakeLight(eg, intr, "Luz_Lab_Expediente", calida, 1.5f, 3f),
            };

            // Generadores
            GameObject gen1 = Find("Generator_World_forest01");
            GameObject gen2 = Find("Generator_World_forest02");
            if (gen2 == null && gen1 != null) gen2 = Clone(gen1, "Generator_World_forest02");
            SetupGenerator(gen1, jug, eg, 1, "generator.world.lab01", "fuse.world.lab01", g1On);
            SetupGenerator(gen2, jug, eg, 2, "generator.world.lab02", "fuse.world.lab02", g2On);

            // Puerta principal (con energía + código)
            GameObject door = Find("PoweredDoor_World_forest01");
            Transform puerta = Deep(jug, "Puerta_Entrada");
            if (door != null && puerta != null) SetupLabDoor(door, puerta);
            else Fail("PoweredDoor_World_forest01 / Puerta_Entrada");

            // Panel del código, a la izquierda de la puerta (mismo lado que el tablero)
            GameObject panel = Find("CodeKey");
            if (panel != null && door != null) SetupCodePanel(panel, fj, door);
            else Fail("CodeKey");

            // Puertas interiores: las del recorrido quedan abiertas; archivo, oficina y emergencia, cerradas y sólidas
            OpenDoor(jug, "Puerta_Salon_Izq", fj.D(1, 0, 0));
            OpenDoor(jug, "Puerta_Salon_Der", fj.D(1, 0, 0));
            OpenDoor(jug, "Puerta_Quirofano_Izq", fj.D(0, 0, 1));
            OpenDoor(jug, "Puerta_Quirofano_Der", fj.D(0, 0, 1));
            OpenDoor(jug, "Puerta_Celda", fj.D(0, 0, -1));
            foreach (string n in new[] { "Puerta_Archivo", "Puerta_Oficina", "Puerta_Emergencia" }) SolidDoor(jug, n);

            // Expediente de Jereth (2 hojas) en la mesa del quirófano
            GameObject porch = Find("Note_World_cabin01");
            Transform punto = Deep(intr, "Punto_Expediente_Jereth");
            Vector3 topDir = fi.D(0, 0, 1);
            GameObject j1 = FindOrClone("File_World_lab_jereth_1", porch);
            GameObject j2 = FindOrClone("File_World_lab_jereth_2", porch);
            if (j1 != null && j2 != null && punto != null)
            {
                Material m1 = MakeMaterial(M + "Materials/Expedientes/JerethExp1.mat", M + "Textures/Expendientes/expJereth1de2.png");
                Material m2 = MakeMaterial(M + "Materials/Expedientes/JerethExp2.mat", M + "Textures/Expendientes/expejereth2de2.png");
                SetupDoc(j1, M + "Models/Expedientes/JerethExp1_2.fbx", m1, M + "Textures/Expendientes/expJereth1de2.png", 30f,
                    "file.world.lab_jereth_1", "Expediente de Jereth (hoja 1 de 2)",
                    "Instituto Cooper. Archivo clínico del Dr. Cooper. Rumania, 1981.\nEXPEDIENTE RESTRINGIDO — HOJA 1 DE 2\n\n" +
                    "Jereth Dsang. Protocolo: alteración celular experimental. Diagnóstico de ingreso: enfermedad terminal. Responsable: Dr. Cooper.\n\n" +
                    "01. Evaluación inicial: deterioro orgánico avanzado. Debilidad muscular y respuesta motora reducida. Pronóstico desfavorable.\n" +
                    "02. Procedimiento experimental: administración progresiva del compuesto ████. Seguimiento de regeneración tisular y respuesta neurológica.\n" +
                    "03. Respuesta inicial: regeneración acelerada de tejidos. Aparición de crecimiento óseo irregular tras las primeras dosis.\n\n" +
                    "Estado: en observación.\n\n\"Mientras el organismo resista, continuaré.\"", "Revisar");
                SetupDoc(j2, M + "Models/Expedientes/JerethExp2_2.1.fbx", m2, M + "Textures/Expendientes/expejereth2de2.png", 30f,
                    "file.world.lab_jereth_2", "Expediente de Jereth (hoja 2 de 2)",
                    "EXPEDIENTE RESTRINGIDO — HOJA 2 DE 2\n\nJereth Dsang. Sujeto 014. Responsable: Dr. Cooper. Estado: NO CONTENIDO.\n\n" +
                    "04. Evolución morfológica: elongación de extremidades. Crecimiento óseo irregular. Modificación permanente de la estructura facial.\n" +
                    "05. Evaluación neuroconductual: ausencia de lenguaje y reconocimiento. Respuesta nula al nombre registrado. Conducta depredadora ante sonidos y movimiento.\n" +
                    "06. Estado clínico final: actividad biológica persistente. Pérdida de funciones cognitivas previas. Sin respuesta a los procedimientos de reversión.\n\n" +
                    "TRANSFORMACIÓN IRREVERSIBLE.", "Revisar");
                Vector3 c = punto.position;
                Vector3 along = fi.D(1, 0, 0);
                PlaceFlatWorld(j1, c, Deep(intr, "LabMob_Mesa_Expediente"), FindT("COL_LabMob_Mesa_Expediente"), topDir, 8f);
                PlaceFlatWorld(j2, c - along * 0.3f, Deep(intr, "LabMob_Mesa_Expediente"), FindT("COL_LabMob_Mesa_Expediente"), topDir, -6f);
            }
            else Fail("Expediente de Jereth / Punto_Expediente_Jereth");

            // Final: al salir del quirófano después de leer la hoja 2
            GameObject vic = Find("VictoryExit_World");
            Transform js = Deep(intr, "Punto_Jumpscare_Puerta");
            if (vic != null && js != null)
            {
                Undo.RegisterFullObjectHierarchyUndo(vic, "vic");
                Undo.SetTransformParent(vic.transform, null, "vic root");
                vic.transform.SetPositionAndRotation(js.position + Vector3.up * 1.1f, Quaternion.LookRotation(fi.D(0, 0, 1), Vector3.up));
                vic.transform.localScale = Vector3.one;
                BoxCollider bc = vic.GetComponent<BoxCollider>();
                if (bc != null) { bc.isTrigger = true; bc.center = Vector3.zero; bc.size = new Vector3(2.0f, 2.2f, 0.6f); }
                SetStr(vic, "VictoryTrigger", "requiredProgressFlag", "note.read:file.world.lab_jereth_2");
                SetStr(vic, "VictoryTrigger", "requiredKeyId", "");
                Ok("Final en la puerta del quirófano (requiere leer la hoja 2) " + vic.transform.position.ToString("F2"));
            }
            else Fail("VictoryExit_World / Punto_Jumpscare_Puerta");

            // Punto de control frente a la entrada del laboratorio
            GameObject cpLab = Find("Checkpoint_World_lab");
            if (cpLab == null) { GameObject src = Find("Checkpoint_World_forest01"); if (src != null) cpLab = Clone(src, "Checkpoint_World_lab"); }
            if (cpLab != null)
            {
                Vector3 c = fj.P(0f, 0.3f, 8.2f);
                SetupCheckpoint(cpLab, FloorAt(c + Vector3.up * 1.5f, c.y), fj.D(0, 0, -1), new Vector3(3f, 2f, 1.5f));
            }
        }

        internal static GameObject MakeLight(Transform group, Transform searchRoot, string pointName, Color color, float intensity, float range)
        {
            Transform pt = Deep(searchRoot, pointName);
            if (pt == null) { Fail("punto de luz " + pointName); return null; }
            string n = "L_" + pointName;
            Transform t = Deep(group, n);
            if (t == null)
            {
                GameObject go = new GameObject(n);
                Undo.RegisterCreatedObjectUndo(go, "luz");
                go.transform.SetParent(group, false);
                t = go.transform;
            }
            t.position = pt.position;
            Light l = t.GetComponent<Light>(); if (l == null) l = t.gameObject.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            t.gameObject.SetActive(false);
            return t.gameObject;
        }

        internal static void SetupGenerator(GameObject gen, Transform jug, Transform group, int i, string id, string fuseId, List<GameObject> on)
        {
            Transform punto = Deep(jug, "Punto_Fusible_" + i);
            Transform model = Deep(jug, "Generador_" + i);
            Transform palanca = Deep(jug, "Palanca_" + i);
            if (gen == null || punto == null || model == null) { Fail("Generador " + i); return; }
            Undo.RegisterFullObjectHierarchyUndo(gen, "gen");
            Undo.SetTransformParent(gen.transform, null, "gen root");
            Renderer mr = model.GetComponent<Renderer>();
            Vector3 outw = punto.position - (mr != null ? mr.bounds.center : model.position); outw.y = 0f;
            outw = SnapToAxis(outw, jug);
            gen.transform.localScale = Vector3.one;
            gen.transform.SetPositionAndRotation(punto.position, Quaternion.LookRotation(outw, Vector3.up));
            foreach (Renderer r in gen.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            foreach (Collider c in gen.GetComponentsInChildren<Collider>(true)) if (c.gameObject != gen) c.enabled = false;
            BoxCollider bc = gen.GetComponent<BoxCollider>(); if (bc == null) bc = gen.AddComponent<BoxCollider>();
            bc.enabled = true; bc.isTrigger = false; bc.center = new Vector3(0f, -0.1f, 0.18f); bc.size = new Vector3(0.7f, 0.9f, 0.6f);

            // Fusible puesto en la caja (aparece al encender)
            string fn = "Fusible_Colocado_" + i;
            Transform fz = Deep(group, fn);
            if (fz == null)
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(M + "Models/Interactivos/Prop_Fusible.fbx");
                if (asset != null)
                {
                    GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, group);
                    inst.name = fn; Undo.RegisterCreatedObjectUndo(inst, "fz"); fz = inst.transform;
                }
            }
            if (fz != null) { fz.SetPositionAndRotation(punto.position + Vector3.down * 0.06f, Quaternion.LookRotation(outw)); fz.localScale = Vector3.one; fz.gameObject.SetActive(false); on.Add(fz.gameObject); }

            // Palanca abajo (copia girada); la original se oculta al encender
            var off = new List<GameObject>();
            if (palanca != null)
            {
                string pn = "Palanca_Abajo_" + i;
                Transform pd = Deep(group, pn);
                if (pd == null)
                {
                    GameObject copy = new GameObject(pn);
                    Undo.RegisterCreatedObjectUndo(copy, "palanca");
                    copy.transform.SetParent(group, false);
                    copy.AddComponent<MeshFilter>().sharedMesh = palanca.GetComponent<MeshFilter>().sharedMesh;
                    copy.AddComponent<MeshRenderer>().sharedMaterials = palanca.GetComponent<MeshRenderer>().sharedMaterials;
                    pd = copy.transform;
                }
                pd.SetPositionAndRotation(palanca.position, palanca.rotation * Quaternion.Euler(150f, 0f, 0f));
                pd.localScale = palanca.lossyScale;
                pd.gameObject.SetActive(false);
                on.Add(pd.gameObject);
                off.Add(palanca.gameObject);
            }

            Component gi = gen.GetComponent("GeneratorInteractable");
            if (gi == null) { Fail("GeneratorInteractable en " + gen.name); return; }
            SerializedObject so = new SerializedObject(gi);
            so.FindProperty("generatorId").stringValue = id;
            so.FindProperty("generatorName").stringValue = "generador";
            so.FindProperty("requiredFuseId").stringValue = fuseId;
            so.FindProperty("requiredKeyId").stringValue = "";
            so.FindProperty("requiredProgressFlag").stringValue = "";
            so.FindProperty("activatedMessage").stringValue = "Colocas el fusible y bajas la palanca. El generador arranca.";
            so.FindProperty("missingRequirementMessage").stringValue = "La caja de fusibles está vacía. Necesitas un fusible.";
            so.FindProperty("objectiveAfterActivation").stringValue = "";
            so.FindProperty("statusRenderer").objectReferenceValue = null;
            SetArray(so.FindProperty("enabledWhenActive"), on.Where(o => o != null).ToList());
            SetArray(so.FindProperty("disabledWhenActive"), off);
            so.ApplyModifiedProperties();
            Ok("Generador " + i + " (" + id + ", " + fuseId + ") en la caja de fusibles " + gen.transform.position.ToString("F2"));
        }

        internal static void SetupLabDoor(GameObject door, Transform puerta)
        {
            Undo.RegisterFullObjectHierarchyUndo(door, "door");
            Undo.RecordObject(puerta.gameObject, "puerta");
            Undo.SetTransformParent(door.transform, null, "door root");
            MeshFilter pmf = puerta.GetComponent<MeshFilter>();
            Bounds b = pmf.sharedMesh.bounds;
            Vector3 edge = puerta.TransformPoint(new Vector3(b.min.x, b.min.y, b.center.z));
            Transform hinge = Deep(door.transform, "Hinge");
            if (hinge == null) { GameObject h = new GameObject("Hinge"); Undo.RegisterCreatedObjectUndo(h, "h"); hinge = h.transform; hinge.SetParent(door.transform, false); }
            door.transform.localScale = Vector3.one;
            door.transform.SetPositionAndRotation(new Vector3(edge.x, puerta.position.y, edge.z), puerta.rotation);
            hinge.localPosition = Vector3.zero; hinge.localRotation = Quaternion.identity; hinge.localScale = Vector3.one;

            Transform leaf = Deep(door.transform, "DoorLeaf_Collider");
            if (leaf != null) Undo.DestroyObjectImmediate(leaf.gameObject);
            Transform visual = Deep(hinge, "Puerta_Visual");
            if (visual == null)
            {
                GameObject v = new GameObject("Puerta_Visual");
                Undo.RegisterCreatedObjectUndo(v, "visual");
                v.transform.SetParent(hinge, false);
                visual = v.transform;
            }
            visual.SetPositionAndRotation(puerta.position, puerta.rotation);
            visual.localScale = Vector3.one;
            MeshFilter mf = visual.GetComponent<MeshFilter>(); if (mf == null) mf = visual.gameObject.AddComponent<MeshFilter>();
            MeshRenderer mr = visual.GetComponent<MeshRenderer>(); if (mr == null) mr = visual.gameObject.AddComponent<MeshRenderer>();
            mf.sharedMesh = pmf.sharedMesh;
            mr.sharedMaterials = puerta.GetComponent<MeshRenderer>().sharedMaterials;
            BoxCollider bc = visual.GetComponent<BoxCollider>(); if (bc == null) bc = visual.gameObject.AddComponent<BoxCollider>();
            bc.center = b.center; bc.size = b.size + new Vector3(0f, 0f, 0.04f);
            GameObjectUtility.SetStaticEditorFlags(visual.gameObject, 0);

            Component di = door.GetComponent("DoorInteractable");
            if (di != null)
            {
                SerializedObject so = new SerializedObject(di);
                so.FindProperty("doorId").stringValue = "door.world.lab";
                so.FindProperty("hinge").objectReferenceValue = hinge;
                so.FindProperty("openAngle").floatValue = 85f;
                so.FindProperty("requiresKey").boolValue = false;
                so.FindProperty("requiredKeyId").stringValue = "";
                so.FindProperty("requiresCode").boolValue = true;
                so.FindProperty("codeLockedMessage").stringValue = "La puerta tiene un panel con código de 4 dígitos.";
                so.FindProperty("unlockedMessage").stringValue = "El panel se pone en verde. La puerta se desbloquea.";
                so.FindProperty("requiresPower").boolValue = true;
                SerializedProperty ids = so.FindProperty("requiredGeneratorIds");
                ids.arraySize = 2;
                ids.GetArrayElementAtIndex(0).stringValue = "generator.world.lab01";
                ids.GetArrayElementAtIndex(1).stringValue = "generator.world.lab02";
                so.FindProperty("noPowerMessage").stringValue = "Sin energía. Enciende los dos generadores.";
                so.FindProperty("objectiveAfterFirstOpen").stringValue = "";
                so.ApplyModifiedProperties();
            }
            puerta.gameObject.SetActive(false);
            Ok("Puerta del laboratorio con bisagra " + door.transform.position.ToString("F2") + " (Puerta_Entrada original desactivada)");
        }

        internal static void SetupCodePanel(GameObject panel, Frame fj, GameObject door)
        {
            Undo.RegisterFullObjectHierarchyUndo(panel, "panel");
            Undo.SetTransformParent(panel.transform, null, "panel root");
            Vector3 outw = fj.D(0, 0, 1);
            Vector3 pos = fj.P(-2.0f, 0.3f + 1.3f, 6.0f);
            panel.transform.localScale = Vector3.one;
            panel.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(outw, Vector3.up));
            Renderer own = panel.GetComponent<Renderer>(); if (own != null) own.enabled = false;
            MeshFilter ownMf = panel.GetComponent<MeshFilter>(); if (ownMf != null) ownMf.sharedMesh = null;
            Transform child = Deep(panel.transform, "Prop_Panel_Codigo");
            if (child == null)
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(M + "Models/Interactivos/Prop_Panel_Codigo.fbx");
                if (asset != null) { GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, panel.transform); Undo.RegisterCreatedObjectUndo(inst, "pm"); child = inst.transform; }
            }
            if (child != null)
            {
                child.localPosition = Vector3.zero; child.localRotation = Quaternion.identity; child.localScale = Vector3.one;
                Renderer cr = child.GetComponentInChildren<Renderer>();
                if (cr != null)
                {
                    // El frente del teclado debe mirar hacia afuera del muro
                    Vector3 lc = panel.transform.InverseTransformPoint(cr.bounds.center);
                    if (lc.z < 0f) child.localRotation = Quaternion.Euler(0f, 180f, 0f);
                }
            }
            FitCollider(panel, new Vector3(0.03f, 0.03f, 0.05f), new Vector3(0.2f, 0.3f, 0.08f));
            Component cl = panel.GetComponent("CodeLockInteractable");
            Component di = door.GetComponent("DoorInteractable");
            if (cl != null)
            {
                SerializedObject so = new SerializedObject(cl);
                if (di != null) so.FindProperty("targetDoor").objectReferenceValue = di;
                so.FindProperty("correctCode").stringValue = "1981";
                so.FindProperty("objectiveAfterUnlock").stringValue = "";
                so.ApplyModifiedProperties();
                if (so.FindProperty("codeLockCanvas").objectReferenceValue == null) Fail("CodeKey sin codeLockCanvas (asígnalo en el Inspector)");
            }
            Ok("Panel de código 1981 junto a la entrada " + pos.ToString("F2"));
        }

        internal static void OpenDoor(Transform jug, string name, Vector3 towardWorld)
        {
            Transform d = Deep(jug, name);
            MeshFilter mf = d != null ? d.GetComponent<MeshFilter>() : null;
            if (mf == null) { Fail("puerta " + name); return; }
            Undo.RecordObject(d, "open");
            // Orientación cerrada = la del FBX (rotación local cero); así se puede ejecutar varias veces
            Quaternion closed = d.parent != null ? d.parent.rotation : Quaternion.identity;
            Vector3 c = mf.sharedMesh.bounds.center;
            float best = 0f, bestDot = float.MinValue;
            foreach (float a in new[] { 88f, -88f })
            {
                Quaternion q = Quaternion.AngleAxis(a, Vector3.up) * closed;
                Vector3 w = q * c;
                float dot = Vector3.Dot(new Vector3(w.x, 0f, w.z).normalized, towardWorld);
                if (dot > bestDot) { bestDot = dot; best = a; }
            }
            d.rotation = Quaternion.AngleAxis(best, Vector3.up) * closed;
            Ok("Puerta abierta: " + name);
        }

        internal static void SolidDoor(Transform jug, string name)
        {
            Transform d = Deep(jug, name);
            MeshFilter mf = d != null ? d.GetComponent<MeshFilter>() : null;
            if (mf == null) { Fail("puerta " + name); return; }
            BoxCollider bc = d.GetComponent<BoxCollider>();
            if (bc == null) bc = Undo.AddComponent<BoxCollider>(d.gameObject);
            bc.center = mf.sharedMesh.bounds.center; bc.size = mf.sharedMesh.bounds.size;
            Ok("Puerta cerrada y sólida: " + name);
        }

        // =================================================================== OBJETIVOS

        internal static void Objetivos()
        {
            GameObject go = Find("ProgressionDirector_World");
            Component pd = go != null ? go.GetComponent("ProgressionDirector") : null;
            if (pd == null) { Fail("ProgressionDirector_World"); return; }
            SerializedObject so = new SerializedObject(pd);
            SerializedProperty steps = so.FindProperty("steps");
            foreach (string oldId in new[] { "explore_third_cabin_draft", "search_third_cabin", "power_lab", "unlock_lab", "enter_lab", "find_truth", "escape_lab" })
            {
                int i = Index(steps, oldId);
                if (i >= 0) steps.DeleteArrayElementAtIndex(i);
            }
            int at = Index(steps, "open_third_door");
            if (at < 0) { Fail("paso open_third_door"); return; }
            at = AddStep(steps, at, "search_third_cabin", "Registra la tercera cabana: busca el otro fusible y el codigo del laboratorio.", new[] { (0, "fuse.world.lab02") });
            at = AddStep(steps, at, "power_lab", "Ve al laboratorio y enciende los dos generadores.", new[] { (5, "generator.world.lab01"), (5, "generator.world.lab02") });
            at = AddStep(steps, at, "unlock_lab", "Introduce el codigo en el panel junto a la entrada del laboratorio.", new[] { (3, "door.world.lab") });
            at = AddStep(steps, at, "enter_lab", "Entra al laboratorio.", new[] { (4, "door.world.lab") });
            at = AddStep(steps, at, "find_truth", "Busca respuestas en el laboratorio.", new[] { (1, "file.world.lab_jereth_1"), (1, "file.world.lab_jereth_2") });
            AddStep(steps, at, "escape_lab", "Sal del quirofano.", new (int, string)[0]);
            so.ApplyModifiedProperties();
            Ok("Objetivos de C3 y del laboratorio agregados");
        }

        internal static int Index(SerializedProperty steps, string id)
        {
            for (int i = 0; i < steps.arraySize; i++)
                if (steps.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id) return i;
            return -1;
        }

        internal static int AddStep(SerializedProperty steps, int after, string id, string objective, (int kind, string id)[] reqs)
        {
            steps.InsertArrayElementAtIndex(after);
            SerializedProperty e = steps.GetArrayElementAtIndex(after + 1);
            e.FindPropertyRelative("id").stringValue = id;
            e.FindPropertyRelative("objective").stringValue = objective;
            SerializedProperty r = e.FindPropertyRelative("requirements");
            r.arraySize = reqs.Length;
            for (int i = 0; i < reqs.Length; i++)
            {
                SerializedProperty q = r.GetArrayElementAtIndex(i);
                q.FindPropertyRelative("kind").enumValueIndex = reqs[i].kind;
                q.FindPropertyRelative("id").stringValue = reqs[i].id;
            }
            return after + 1;
        }

        // =================================================================== UTILIDADES

        internal static Frame MakeFrame(Transform root, string refA, Vector3 fbxA, string refB, Vector3 fbxB)
        {
            Frame f = new Frame { root = root };
            Transform a = Deep(root, refA);
            if (a != null)
            {
                Vector3 l = root.InverseTransformPoint(a.position);
                if (Mathf.Abs(fbxA.x) > 0.01f) f.sx = Mathf.Sign(l.x * fbxA.x);
                if (Mathf.Abs(fbxA.z) > 0.01f) f.sz = Mathf.Sign(l.z * fbxA.z);
                Transform b = Deep(root, refB);
                float err = Vector3.Distance(l, new Vector3(f.sx * fbxA.x, fbxA.y, f.sz * fbxA.z));
                if (b != null) err = Mathf.Max(err, Vector3.Distance(root.InverseTransformPoint(b.position), new Vector3(f.sx * fbxB.x, fbxB.y, f.sz * fbxB.z)));
                log.AppendLine("  ..  marco " + root.name + ": sx=" + f.sx + " sz=" + f.sz + " error=" + err.ToString("F3") + " m");
                if (err > 0.05f) Fail("el marco de " + root.name + " no coincide (error " + err.ToString("F2") + ")");
            }
            else Fail("pieza de referencia " + refA);
            return f;
        }

        internal static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        internal static Vector3 SnapToAxis(Vector3 v, Transform root)
        {
            Vector3 x = Flat(root.right).normalized, z = Flat(root.forward).normalized;
            float dx = Vector3.Dot(v, x), dz = Vector3.Dot(v, z);
            return Mathf.Abs(dx) > Mathf.Abs(dz) ? x * Mathf.Sign(dx) : z * Mathf.Sign(dz);
        }

        /// Altura más alta (pieza visual o su colisión) bajo 'from' con un rayo hacia abajo.
        internal static float TopAt(Vector3 from, float length, params Transform[] targets)
        {
            float best = float.NaN;
            Physics.SyncTransforms();
            foreach (Transform t in targets)
            {
                if (t == null) continue;
                Collider col = t.GetComponent<Collider>();
                MeshCollider temp = null;
                if (col == null)
                {
                    MeshFilter mf = t.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    temp = t.gameObject.AddComponent<MeshCollider>(); temp.sharedMesh = mf.sharedMesh; col = temp;
                    Physics.SyncTransforms();
                }
                if (col.Raycast(new Ray(from, Vector3.down), out RaycastHit hit, length + 0.5f))
                    if (float.IsNaN(best) || hit.point.y > best) best = hit.point.y;
                if (temp != null) Object.DestroyImmediate(temp);
            }
            return best;
        }

        internal static Vector3 FloorAt(Vector3 from, float fallbackY)
        {
            Physics.SyncTransforms();
            if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point + Vector3.up * 0.05f;
            return new Vector3(from.x, fallbackY + 0.05f, from.z);
        }

        internal static void PlaceFlat(GameObject doc, Frame f, float x, float yTop, float z, Transform vis, Transform col, Vector3 topDir)
        {
            Vector3 q = f.P(x, yTop + 0.4f, z);
            PlaceFlatWorld(doc, q, vis, col, topDir, 0f);
        }

        internal static void PlaceFlatWorld(GameObject doc, Vector3 at, Transform vis, Transform col, Vector3 topDir, float extraYaw)
        {
            float top = TopAt(new Vector3(at.x, at.y + 0.4f, at.z), 1.2f, vis, col);
            Vector3 p = new Vector3(at.x, float.IsNaN(top) ? at.y : top, at.z);
            if (float.IsNaN(top)) Fail("superficie bajo " + doc.name);
            float yaw = Mathf.Atan2(topDir.x, topDir.z) * Mathf.Rad2Deg + extraYaw;
            Undo.RecordObject(doc.transform, "flat");
            doc.transform.SetPositionAndRotation(p, Quaternion.Euler(90f, yaw, 0f));
            Lift(doc, p.y);
            Ok(doc.name + " acostado sobre " + (vis != null ? vis.name : "?") + " " + doc.transform.position.ToString("F2"));
        }

        /// Busca en la cara superior un punto donde la pieza y su colisión estén a la misma altura (para que el rayo de [E] lo alcance).
        internal static void PlaceOnBest(GameObject doc, Frame f, string visName, string colName, Transform interior, Vector2 wantXZ, Vector3 topDir)
        {
            Transform vis = Deep(interior, visName); Transform col = FindT(colName);
            MeshFilter mf = vis != null ? vis.GetComponent<MeshFilter>() : null;
            if (mf == null || col == null) { Fail(visName + " / " + colName); return; }
            Bounds b = mf.sharedMesh.bounds;
            Vector3 want = f.P(wantXZ.x, 0f, wantXZ.y);
            Vector3 best = Vector3.zero; float bestD = float.MaxValue; bool found = false;
            MeshCollider temp = vis.gameObject.AddComponent<MeshCollider>(); temp.sharedMesh = mf.sharedMesh;
            Collider c = col.GetComponent<Collider>();
            Physics.SyncTransforms();
            for (float fx = 0.15f; fx <= 0.851f; fx += 0.07f)
                for (float fz = 0.15f; fz <= 0.851f; fz += 0.07f)
                {
                    Vector3 lp = new Vector3(Mathf.Lerp(b.min.x, b.max.x, fx), b.max.y + 0.3f, Mathf.Lerp(b.min.z, b.max.z, fz));
                    Vector3 w = vis.TransformPoint(lp);
                    Ray r = new Ray(w, Vector3.down);
                    if (!temp.Raycast(r, out RaycastHit hv, 2f)) continue;
                    if (c != null && c.Raycast(r, out RaycastHit hc, 2f) && hc.point.y - hv.point.y > 0.012f) continue;
                    float d = Vector2.Distance(new Vector2(w.x, w.z), new Vector2(want.x, want.z));
                    if (d < bestD) { bestD = d; best = hv.point; found = true; }
                }
            Object.DestroyImmediate(temp);
            if (!found) { Fail("superficie libre en " + visName); return; }
            PlaceFlatWorld(doc, best, vis, col, topDir, 10f);
        }

        internal static void Inspectable(string name, Vector3 face, Vector3 outward, Vector3 size, string id, string title, string text, string prompt)
        {
            GameObject go = Find(name);
            if (go == null) { go = new GameObject(name); Undo.RegisterCreatedObjectUndo(go, "insp"); }
            Undo.RecordObject(go.transform, "insp");
            go.transform.SetPositionAndRotation(face, Quaternion.LookRotation(-outward, Vector3.up));
            BoxCollider bc = go.GetComponent<BoxCollider>(); if (bc == null) bc = Undo.AddComponent<BoxCollider>(go);
            bc.center = Vector3.zero; bc.size = size; bc.isTrigger = false;
            DocumentoInspeccionable doc = go.GetComponent<DocumentoInspeccionable>();
            if (doc == null) doc = Undo.AddComponent<DocumentoInspeccionable>(go);
            SerializedObject so = new SerializedObject(doc);
            so.FindProperty("objectName").stringValue = title;
            so.FindProperty("documentId").stringValue = id;
            so.FindProperty("documentTitle").stringValue = title;
            so.FindProperty("transcription").stringValue = text;
            so.FindProperty("promptText").stringValue = prompt;
            so.FindProperty("saveToInventory").boolValue = true;
            so.FindProperty("objectiveAfterRead").stringValue = "";
            so.FindProperty("documentImage").objectReferenceValue = null;
            so.ApplyModifiedProperties();
            Ok(name + " inspeccionable " + face.ToString("F2"));
        }

        internal static void SetupCheckpoint(GameObject cp, Vector3 floor, Vector3 facing, Vector3 size)
        {
            Undo.RegisterFullObjectHierarchyUndo(cp, "cp");
            Undo.SetTransformParent(cp.transform, null, "cp root");
            cp.transform.localScale = Vector3.one;
            cp.transform.SetPositionAndRotation(floor + Vector3.up * 1.0f, Quaternion.LookRotation(facing, Vector3.up));
            BoxCollider bc = cp.GetComponent<BoxCollider>();
            if (bc != null) { bc.isTrigger = true; bc.center = Vector3.zero; bc.size = size; }
            foreach (Renderer r in cp.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            Component ct = cp.GetComponent("CheckpointTrigger");
            Transform rp = null;
            if (ct != null) rp = new SerializedObject(ct).FindProperty("respawnPoint").objectReferenceValue as Transform;
            if (rp != null) rp.SetPositionAndRotation(floor, Quaternion.LookRotation(facing, Vector3.up));
            Ok("Punto de control " + cp.name + " " + floor.ToString("F2"));
        }

        internal static GameObject FindOrClone(string name, GameObject template)
        {
            GameObject g = Find(name);
            if (g == null && template != null) { g = Clone(template, name); Undo.SetTransformParent(g.transform, null, "root"); }
            if (g == null) Fail(name);
            return g;
        }

        internal static void SetArray(SerializedProperty p, List<GameObject> items)
        {
            if (p == null) return;
            p.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        internal static Material MakeMaterial(string matPath, string texPath)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null)
            {
                string dir = System.IO.Path.GetDirectoryName(matPath).Replace('\\', '/');
                if (!AssetDatabase.IsValidFolder(dir))
                    AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(dir).Replace('\\', '/'), System.IO.Path.GetFileName(dir));
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, matPath);
            }
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTexture("_MainTex", tex);
                m.SetColor("_BaseColor", Color.white);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
                EditorUtility.SetDirty(m);
            }
            else Fail("textura " + texPath);
            return m;
        }

        internal static void SetupPickup(GameObject root, string modelPath, string childName, Vector3 pad)
        {
            Undo.RegisterFullObjectHierarchyUndo(root, "pickup");
            root.transform.localScale = Vector3.one;
            GameObjectUtility.SetStaticEditorFlags(root, 0);
            MeshFilter mf = root.GetComponent<MeshFilter>(); if (mf != null) mf.sharedMesh = null;
            Transform child = Deep(root.transform, childName);
            if (child == null)
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (asset == null) { Fail(modelPath); return; }
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                Undo.RegisterCreatedObjectUndo(inst, "model");
                child = inst.transform;
            }
            child.localPosition = Vector3.zero; child.localRotation = Quaternion.identity; child.localScale = Vector3.one;
            foreach (Transform t in child.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            foreach (Renderer r in child.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            FitCollider(root, pad, new Vector3(0.12f, 0.06f, 0.12f));
        }

        internal static void SetupDoc(GameObject root, string modelPath, Material mat, string spritePath, float scale,
            string id, string title, string text, string prompt)
        {
            ModelImporter mi = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (mi != null && !mi.bakeAxisConversion) { mi.bakeAxisConversion = true; mi.SaveAndReimport(); }
            Undo.RegisterFullObjectHierarchyUndo(root, "doc");
            root.transform.localScale = Vector3.one;
            string wanted = System.IO.Path.GetFileNameWithoutExtension(modelPath);
            foreach (Transform c in root.transform.Cast<Transform>().ToArray())
                if (c.name != wanted) Undo.DestroyObjectImmediate(c.gameObject);
            Transform child = Deep(root.transform, wanted);
            if (child == null)
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (asset == null) { Fail(modelPath); return; }
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                Undo.RegisterCreatedObjectUndo(inst, "doc model");
                child = inst.transform;
            }
            child.localPosition = Vector3.zero;
            child.localRotation = Quaternion.Euler(0f, 180f, 0f);
            child.localScale = Vector3.one * scale;
            foreach (Transform t in child.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            if (mat != null) foreach (Renderer r in child.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
            Renderer own = root.GetComponent<Renderer>(); if (own != null) own.enabled = false;
            FitCollider(root, new Vector3(0.02f, 0.02f, 0.04f), new Vector3(0.08f, 0.08f, 0.05f));

            Component doc = root.GetComponent("DocumentoInspeccionable");
            if (doc == null) { Fail("DocumentoInspeccionable en " + root.name); return; }
            Sprite sp = LoadSprite(spritePath);
            SerializedObject so = new SerializedObject(doc);
            so.FindProperty("documentId").stringValue = id;
            so.FindProperty("documentTitle").stringValue = title;
            so.FindProperty("transcription").stringValue = text;
            so.FindProperty("promptText").stringValue = prompt;
            so.FindProperty("saveToInventory").boolValue = true;
            so.FindProperty("objectiveAfterRead").stringValue = "";
            if (sp != null) so.FindProperty("documentImage").objectReferenceValue = sp; else Fail("sprite " + spritePath);
            so.ApplyModifiedProperties();
        }

        internal static Sprite LoadSprite(string path)
        {
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return null;
            if (imp.textureType != TextureImporterType.Sprite || imp.maxTextureSize < 2048)
            {
                imp.textureType = TextureImporterType.Sprite;
                if (imp.spriteImportMode == SpriteImportMode.None) imp.spriteImportMode = SpriteImportMode.Single;
                imp.maxTextureSize = 2048;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        }

        internal static void Lift(GameObject root, float surfaceY)
        {
            bool any = false; float minY = 0f;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled || r.gameObject == root) continue;
                if (!any || r.bounds.min.y < minY) minY = r.bounds.min.y;
                any = true;
            }
            if (any) root.transform.position += Vector3.up * (surfaceY - minY + 0.003f);
        }

        internal static void FitCollider(GameObject root, Vector3 pad, Vector3 min)
        {
            BoxCollider bc = root.GetComponent<BoxCollider>(); if (bc == null) bc = root.AddComponent<BoxCollider>();
            bool any = false; Bounds lb = new Bounds();
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.gameObject == root || mf.sharedMesh == null) continue;
                Renderer r = mf.GetComponent<Renderer>();
                if (r != null && !r.enabled) continue;
                Bounds b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 l = root.transform.InverseTransformPoint(mf.transform.TransformPoint(c));
                    if (!any) { lb = new Bounds(l, Vector3.zero); any = true; } else lb.Encapsulate(l);
                }
            }
            if (!any) return;
            bc.enabled = true; bc.isTrigger = false;
            bc.center = lb.center;
            bc.size = Vector3.Max(lb.size + pad, min);
        }

        internal static GameObject Clone(GameObject src, string name)
        {
            GameObject c = Object.Instantiate(src, src.transform.parent);
            c.name = name;
            Undo.RegisterCreatedObjectUndo(c, "clone");
            return c;
        }

        internal static void SetStr(GameObject go, string comp, string prop, string value)
        {
            Component c = go.GetComponent(comp);
            if (c == null) { Fail(comp + " en " + go.name); return; }
            SerializedObject so = new SerializedObject(c);
            SerializedProperty p = so.FindProperty(prop);
            if (p == null) { Fail(comp + "." + prop); return; }
            p.stringValue = value;
            so.ApplyModifiedProperties();
        }

        internal static bool IsUnder(Transform t, string ancestorName)
        {
            for (Transform p = t; p != null; p = p.parent) if (p.name.StartsWith(ancestorName)) return true;
            return false;
        }

        internal static Transform FindT(string name) { GameObject g = Find(name); return g != null ? g.transform : null; }

        internal static GameObject Find(string name)
        {
            foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                Transform t = Deep(root.transform, name);
                if (t != null) return t.gameObject;
            }
            return null;
        }

        internal static Transform Deep(Transform t, string name)
        {
            if (t == null) return null;
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                Transform r = Deep(c, name);
                if (r != null) return r;
            }
            return null;
        }

        internal static void Ok(string s) => log.AppendLine("  OK  " + s);
        internal static void Fail(string s) { log.AppendLine("  !!  FALTA: " + s); Debug.LogWarning("[C3 + Lab] Falta: " + s); }
    }
}
#endif
