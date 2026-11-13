#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DarkMutant.EntornoEditor
{
    /// Herramienta de entorno: ajustes finales de jugabilidad y ambiente.
    /// 1) Brillo en objetos interactuables  2) Fogata obligatoria  3) Criatura más rápida y grande
    /// 4) Noche más oscura  5) Más vegetación  6) Filtro de sangre en el jumpscare.
    /// Menú: Dark Mutant > Entorno > Ajustes finales. Se puede ejecutar varias veces (la vegetación solo se agrega una vez).
    /// Ejecutar DESPUÉS de "Configurar Diálogos" (ese menú borra la bandera requerida de la fogata).
    public static class AjustesFinales
    {
        private const string BanderaC3 = "pickup:key.world.cabin03"; // el niño aparece al recoger la llave de la cabaña 3 (en la cabaña 2)
        private const string BanderaFogata = "event.fogata.finished";
        private const string Sangre = "Assets/Art/UI/Jumpscare/Sangre_Jumpscare.png";
        private const string Vineta = "Assets/Art/UI/Jumpscare/Vineta_Sangre.png";

        // Velocidades: el jugador camina a 2.5 y corre a 4.5 m/s
        private const float VelPatrulla = 3.0f, VelPersecucion = 4.3f, EsperaPatrulla = 0.8f, AlturaCriatura = 3.0f;

        private static StringBuilder log;

        [MenuItem("Dark Mutant/Entorno/Ajustes finales")]
        public static void Run()
        {
            log = new StringBuilder("[Ajustes finales] Resultado:\n");
            Undo.IncrementCurrentGroup();
            int g = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Ajustes finales");
            Seguro("Documentos", Documentos);
            bool escondites = false;
            Seguro("Escondites", () => escondites = Escondites());
            Seguro("Brillo", Brillo);
            Seguro("Fogata", FogataObligatoria);
            Seguro("Criatura", Criatura);
            Seguro("Detección", Deteccion);
            Seguro("Oscuridad", Oscuridad);
            Seguro("Sangre", FiltroSangre);
            Seguro("Subtítulos", Subtitulos);
            Seguro("Vegetación", Vegetacion);
            if (escondites) HornearNavMesh();
            Undo.CollapseUndoOperations(g);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Escribir();
        }

        [MenuItem("Dark Mutant/Entorno/Hornear NavMesh")]
        public static void Hornear()
        {
            log = new StringBuilder("[Ajustes finales] NavMesh:\n");
            HornearNavMesh();
            Escribir();
        }

        private static void Seguro(string nombre, Action a)
        {
            try { a(); }
            catch (Exception e) { log.AppendLine("  !!  ERROR en " + nombre + ": " + e.Message); Debug.LogException(e); }
        }

        // ------------------------------------------------------------------ 1. brillo

        private static void Brillo()
        {
            var objetivos = new List<Component>();
            void Agregar<T>() where T : Component
            {
                foreach (T c in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (c.gameObject.scene.IsValid()) objetivos.Add(c);
            }
            Agregar<KeyPickup>(); Agregar<NotePickup>(); Agregar<FusePickup>(); Agregar<BatteryPickup>();
            Agregar<ImageInspectInteractable>(); Agregar<DocumentoInspeccionable>(); Agregar<FlashlightPickup>();

            int n = 0;
            var vistos = new HashSet<Transform>();
            foreach (Component c in objetivos)
            {
                Transform t = c.transform;
                if (!vistos.Add(t)) continue;
                bool llave = c is KeyPickup || c is FusePickup;
                Transform b = t.Find("Brillo");
                GameObject go;
                if (b == null)
                {
                    go = new GameObject("Brillo");
                    Undo.RegisterCreatedObjectUndo(go, "brillo");
                    go.transform.SetParent(t, false);
                }
                else go = b.gameObject;

                // Encima del centro visual del objeto
                Bounds bb = new Bounds(t.position, Vector3.zero); bool hay = false;
                foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer) continue;
                    if (!hay) { bb = r.bounds; hay = true; } else bb.Encapsulate(r.bounds);
                }
                go.transform.position = bb.center + Vector3.up * (bb.extents.y + 0.25f);
                go.transform.rotation = Quaternion.identity;
                SetScale(go.transform, t);

                Light l = go.GetComponent<Light>();
                if (l == null) l = Undo.AddComponent<Light>(go);
                l.type = LightType.Point;
                l.color = llave ? new Color(1f, 0.78f, 0.45f) : new Color(1f, 0.9f, 0.72f);
                l.range = llave ? 2.0f : 1.6f;
                l.intensity = llave ? 2.4f : 1.8f;
                l.shadows = LightShadows.None;
                l.renderMode = LightRenderMode.ForcePixel;
                l.lightmapBakeType = LightmapBakeType.Realtime;

                BrilloInteractuable bi = go.GetComponent<BrilloInteractuable>();
                if (bi == null) bi = Undo.AddComponent<BrilloInteractuable>(go);
                SerializedObject so = new SerializedObject(bi);
                so.FindProperty("objetivo").objectReferenceValue = t;
                so.FindProperty("intensidad").floatValue = l.intensity;
                so.ApplyModifiedProperties();
                n++;
            }
            Ok("Brillo agregado a " + n + " objetos (llaves, fusibles, notas, expedientes, baterías, linterna)");
        }

        // Mantiene la luz a escala 1 aunque el objeto esté escalado
        private static void SetScale(Transform hijo, Transform padre)
        {
            Vector3 s = padre.lossyScale;
            hijo.localScale = new Vector3(s.x != 0 ? 1f / s.x : 1f, s.y != 0 ? 1f / s.y : 1f, s.z != 0 ? 1f / s.z : 1f);
        }

        // ------------------------------------------------------------------ 2. fogata

        private static void FogataObligatoria()
        {
            GameObject nino = Find("Nino_Fogata");
            if (nino == null) { Fail("Nino_Fogata"); return; }
            ConversationInteractable conv = nino.GetComponent<ConversationInteractable>();
            if (conv == null) { Fail("ConversationInteractable en Nino_Fogata (ejecuta Configurar Diálogos)"); return; }

            SerializedObject sc = new SerializedObject(conv);
            sc.FindProperty("requiredFlag").stringValue = BanderaC3;
            sc.ApplyModifiedProperties();

            DialogoAutomatico da = nino.GetComponent<DialogoAutomatico>();
            if (da == null) da = Undo.AddComponent<DialogoAutomatico>(nino);
            SerializedObject sd = new SerializedObject(da);
            sd.FindProperty("conversacion").objectReferenceValue = conv;
            sd.FindProperty("banderaRequerida").stringValue = BanderaC3;
            sd.FindProperty("radio").floatValue = 5f;
            // Lo mismo que EventoTrasDialogo oculta al terminar
            EventoTrasDialogo ev = nino.GetComponent<EventoTrasDialogo>();
            if (ev != null)
            {
                SerializedObject se = new SerializedObject(ev);
                Copiar(se.FindProperty("ocultar"), sd.FindProperty("ocultarHastaDisponible"));
                Copiar(se.FindProperty("collidersAQuitar"), sd.FindProperty("collidersHastaDisponible"));
            }
            sd.ApplyModifiedProperties();
            Ok("Fogata: el niño aparece al recoger la llave de la cabaña 3 y el diálogo se abre solo al acercarse (5 m)");

            // Objetivo "Dirígete a la fogata" después de la cabaña 3
            GameObject pdGo = Find("ProgressionDirector_World");
            ProgressionDirector pd = pdGo != null ? pdGo.GetComponent<ProgressionDirector>() : Object.FindAnyObjectByType<ProgressionDirector>();
            if (pd == null) { Fail("ProgressionDirector"); return; }
            SerializedObject so = new SerializedObject(pd);
            SerializedProperty steps = so.FindProperty("steps");
            int old = Index(steps, "go_campfire");
            if (old >= 0) steps.DeleteArrayElementAtIndex(old);
            int at = Index(steps, "search_second_cabin");
            if (at < 0) { Fail("paso search_second_cabin"); return; }
            steps.InsertArrayElementAtIndex(at);
            SerializedProperty e = steps.GetArrayElementAtIndex(at + 1);
            e.FindPropertyRelative("id").stringValue = "go_campfire";
            e.FindPropertyRelative("objective").stringValue = "Dirígete a la fogata.";
            SerializedProperty rq = e.FindPropertyRelative("requirements");
            rq.arraySize = 1;
            rq.GetArrayElementAtIndex(0).FindPropertyRelative("kind").enumValueIndex = 2; // Flag
            rq.GetArrayElementAtIndex(0).FindPropertyRelative("id").stringValue = BanderaFogata;
            so.ApplyModifiedProperties();
            Ok("Objetivo 'Dirígete a la fogata.' después de registrar la cabaña 2 (al tener la llave de la cabaña 3)");

            // Los generadores del laboratorio no arrancan sin haber pasado por la fogata
            int gens = 0;
            foreach (GeneratorInteractable gen in Object.FindObjectsByType<GeneratorInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                SerializedObject sg = new SerializedObject(gen);
                string id = sg.FindProperty("generatorId").stringValue;
                if (!id.Contains("lab")) continue;
                sg.FindProperty("requiredProgressFlag").stringValue = BanderaFogata;
                sg.ApplyModifiedProperties();
                gens++;
            }
            Ok("Generadores del laboratorio requieren la fogata: " + gens);
        }

        private static void Copiar(SerializedProperty de, SerializedProperty a)
        {
            if (de == null || a == null) return;
            a.arraySize = de.arraySize;
            for (int i = 0; i < de.arraySize; i++)
                a.GetArrayElementAtIndex(i).objectReferenceValue = de.GetArrayElementAtIndex(i).objectReferenceValue;
        }

        private static int Index(SerializedProperty steps, string id)
        {
            for (int i = 0; i < steps.arraySize; i++)
                if (steps.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id) return i;
            return -1;
        }

        // ------------------------------------------------------------------ 3. criatura

        private static void Criatura()
        {
            GameObject root = Find("Jereth_World");
            if (root == null) { Fail("Jereth_World"); return; }
            Undo.RegisterFullObjectHierarchyUndo(root, "criatura");

            AnimadorCriatura anim = root.GetComponent<AnimadorCriatura>();
            if (anim != null)
            {
                SerializedObject sa = new SerializedObject(anim);
                sa.FindProperty("velocidadPatrulla").floatValue = VelPatrulla;
                sa.FindProperty("velocidadPersecucion").floatValue = VelPersecucion;
                sa.ApplyModifiedProperties();
            }
            CreatureAI ai = root.GetComponent<CreatureAI>();
            if (ai != null)
            {
                SerializedObject si = new SerializedObject(ai);
                si.FindProperty("patrolWait").floatValue = EsperaPatrulla;
                si.ApplyModifiedProperties();
            }
            NavMeshAgent ag = root.GetComponent<NavMeshAgent>();
            if (ag != null)
            {
                Undo.RecordObject(ag, "agente");
                ag.speed = VelPatrulla;
                ag.acceleration = Mathf.Max(ag.acceleration, 12f);
                ag.angularSpeed = Mathf.Max(ag.angularSpeed, 300f);
            }
            Ok("Criatura: patrulla " + VelPatrulla + " m/s (antes 1.8), persecución " + VelPersecucion + " m/s, espera en puntos " + EsperaPatrulla + " s");

            // Tamaño: altura del modelo a 3 m conservando los pies en su sitio
            Transform modelo = root.transform.Find("Criatura_Modelo");
            if (modelo == null) { Fail("Criatura_Modelo"); return; }
            Bounds b = Limites(modelo);
            if (b.size.y > 0.01f)
            {
                float pies = b.min.y;
                modelo.localScale *= AlturaCriatura / b.size.y;
                Bounds b2 = Limites(modelo);
                modelo.position += Vector3.up * (pies - b2.min.y);
                Ok("Criatura: altura " + b.size.y.ToString("0.00") + " m -> " + AlturaCriatura + " m");
            }

            CreatureCaptureJumpscare js = root.GetComponent<CreatureCaptureJumpscare>();
            if (js != null)
            {
                SerializedObject sj = new SerializedObject(js);
                sj.FindProperty("cameraDistance").floatValue = 0.8f;
                sj.ApplyModifiedProperties();
            }

            // Animaciones: caminar y correr coinciden con las nuevas velocidades (sin patinar)
            Animator an = modelo.GetComponent<Animator>();
            AnimatorController ac = an != null ? an.runtimeAnimatorController as AnimatorController : null;
            if (ac == null) { Fail("AnimatorController de la criatura"); return; }
            foreach (ChildAnimatorState st in ac.layers[0].stateMachine.states)
            {
                if (!(st.state.motion is BlendTree tree)) continue;
                ChildMotion[] ch = tree.children;
                for (int i = 0; i < ch.Length; i++)
                {
                    string nombre = ch[i].motion != null ? ch[i].motion.name : "";
                    if (nombre.Contains("Walk")) ch[i].threshold = VelPatrulla;
                    else if (nombre.Contains("Run")) ch[i].threshold = VelPersecucion;
                }
                tree.children = ch;
                EditorUtility.SetDirty(tree);
            }
            EditorUtility.SetDirty(ac);
            AssetDatabase.SaveAssets();
            Ok("Animator de la criatura: Walk a " + VelPatrulla + " y Run a " + VelPersecucion);
        }

        private static Bounds Limites(Transform t)
        {
            Bounds b = new Bounds(t.position, Vector3.zero); bool hay = false;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SkinnedMeshRenderer smr) { smr.updateWhenOffscreen = false; }
                if (!hay) { b = r.bounds; hay = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        // ------------------------------------------------------------------ 4. oscuridad

        private static void Oscuridad()
        {
            NightSkyController ns = Object.FindAnyObjectByType<NightSkyController>();
            if (ns == null) { Fail("NightSkyController"); return; }
            Undo.RecordObject(ns, "noche");
            float a0 = ns.ambientIntensity, m0 = ns.moonLightIntensity, f0 = ns.fogDensity;
            ns.ambientIntensity = 0.42f;
            ns.moonLightIntensity = 0.05f;
            ns.fogDensity = 0.04f;
            EditorUtility.SetDirty(ns);
            Terrain ter = Terrain.activeTerrain;
            if (ter != null)
            {
                Undo.RecordObject(ter, "distancia árboles");
                // Con niebla 0.04 casi nada se ve más allá de ~60 m: no dibujar árboles más lejos (rendimiento)
                ter.treeDistance = 100f;
                EditorUtility.SetDirty(ter);
                Ok("Terreno: árboles se dibujan hasta 100 m (la niebla oculta lo demás)");
            }
            Ok($"Noche más oscura: luz ambiente {a0} -> {ns.ambientIntensity}, luna {m0} -> {ns.moonLightIntensity}, niebla {f0} -> {ns.fogDensity}");
        }

        // ------------------------------------------------------------------ 5. sangre

        private static void FiltroSangre()
        {
            Texture2D sangre = Importar(Sangre);
            Texture2D vineta = Importar(Vineta);
            if (sangre == null || vineta == null) { Fail(Sangre + " / " + Vineta); return; }

            GameObject go = Find("FiltroSangre_Canvas");
            if (go == null)
            {
                go = new GameObject("FiltroSangre_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
                Undo.RegisterCreatedObjectUndo(go, "sangre");
            }
            Canvas cv = go.GetComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder = 900;
            CanvasScaler cs = go.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;
            CanvasGroup grp = go.GetComponent<CanvasGroup>();
            grp.alpha = 0f; grp.interactable = false; grp.blocksRaycasts = false;

            RawImage Capa(string nombre, Texture2D tex, Color color)
            {
                Transform t = go.transform.Find(nombre);
                GameObject c = t != null ? t.gameObject : new GameObject(nombre, typeof(RectTransform), typeof(RawImage));
                if (t == null) { Undo.RegisterCreatedObjectUndo(c, "capa"); c.transform.SetParent(go.transform, false); }
                RectTransform rt = c.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(-40, -40); rt.offsetMax = new Vector2(40, 40);
                RawImage ri = c.GetComponent<RawImage>();
                ri.texture = tex; ri.color = color; ri.raycastTarget = false;
                return ri;
            }
            Capa("Vineta", vineta, Color.white);
            RawImage salp = Capa("Salpicadura", sangre, new Color(1f, 1f, 1f, 0.95f));

            FiltroSangre fs = go.GetComponent<FiltroSangre>();
            if (fs == null) fs = Undo.AddComponent<FiltroSangre>(go);
            SerializedObject so = new SerializedObject(fs);
            GameObject j = Find("Jereth_World");
            so.FindProperty("criatura").objectReferenceValue = j != null ? j.GetComponent<CreatureAI>() : null;
            so.FindProperty("salpicadura").objectReferenceValue = salp.rectTransform;
            so.ApplyModifiedProperties();
            Ok("Filtro de sangre (salpicadura + viñeta roja) durante el jumpscare de captura");
        }

        private static Texture2D Importar(string ruta)
        {
            TextureImporter ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (ti == null) return null;
            bool cambio = ti.textureType != TextureImporterType.Default || ti.mipmapEnabled || ti.wrapMode != TextureWrapMode.Clamp || !ti.alphaIsTransparency;
            if (cambio)
            {
                ti.textureType = TextureImporterType.Default;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.alphaIsTransparency = true;
                ti.maxTextureSize = 2048;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }

        // ------------------------------------------------------------------ 6. vegetación

        private static void Vegetacion()
        {
            if (Find("Marcador_VegetacionExtra2") != null) { Ok("Vegetación extra ya estaba agregada (no se duplica)"); return; }
            bool segunda = Find("Marcador_VegetacionExtra") != null;
            Terrain t = null;
            GameObject tg = Find("TD_Mundo");
            if (tg != null) t = tg.GetComponent<Terrain>();
            if (t == null) t = Terrain.activeTerrain;
            if (t == null) { Fail("Terreno"); return; }
            TerrainData td = t.terrainData;
            Vector3 tp = t.transform.position, sz = td.size;
            TreeInstance[] arboles = td.treeInstances;
            if (arboles.Length == 0 || td.treePrototypes.Length == 0) { Fail("árboles pintados en el terreno"); return; }

            // Capas del suelo donde ya hay bosque (así se evitan caminos y claros)
            float[,,] alpha = td.GetAlphamaps(0, 0, td.alphamapWidth, td.alphamapHeight);
            int capas = alpha.GetLength(2);
            int Dominante(float nx, float nz)
            {
                int ax = Mathf.Clamp((int)(nx * (td.alphamapWidth - 1)), 0, td.alphamapWidth - 1);
                int az = Mathf.Clamp((int)(nz * (td.alphamapHeight - 1)), 0, td.alphamapHeight - 1);
                int best = 0; float bv = -1;
                for (int k = 0; k < capas; k++) if (alpha[az, ax, k] > bv) { bv = alpha[az, ax, k]; best = k; }
                return best;
            }
            int[] porCapa = new int[capas];
            int[] porProto = new int[td.treePrototypes.Length];
            var celdas = new Dictionary<Vector2Int, List<Vector2>>();
            const float celda = 6f;
            void Registrar(Vector2 p)
            {
                var k = new Vector2Int(Mathf.FloorToInt(p.x / celda), Mathf.FloorToInt(p.y / celda));
                if (!celdas.TryGetValue(k, out var l)) celdas[k] = l = new List<Vector2>();
                l.Add(p);
            }
            float Cercano(Vector2 p)
            {
                float best = float.MaxValue;
                int cx = Mathf.FloorToInt(p.x / celda), cz = Mathf.FloorToInt(p.y / celda);
                for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
                    if (celdas.TryGetValue(new Vector2Int(cx + dx, cz + dz), out var l))
                        foreach (Vector2 q in l) best = Mathf.Min(best, (q - p).sqrMagnitude);
                return Mathf.Sqrt(best);
            }
            foreach (TreeInstance a in arboles)
            {
                porCapa[Dominante(a.position.x, a.position.z)]++;
                if (a.prototypeIndex < porProto.Length) porProto[a.prototypeIndex]++;
                Registrar(new Vector2(a.position.x * sz.x, a.position.z * sz.z));
            }
            var permitidas = new HashSet<int>();
            for (int k = 0; k < capas; k++) if (porCapa[k] >= arboles.Length * 0.08f) permitidas.Add(k);

            // Zonas que deben quedar libres: cabañas, fogata, laboratorio, checkpoints y puntos de patrulla
            var libres = new List<(Vector3 p, float r)>
            {
                (new Vector3(85, 10, 160), 16f), (new Vector3(185, 10, 95), 16f), (new Vector3(225, 10, 225), 16f),
                (new Vector3(205, 10, 160), 14f), (new Vector3(340, 10, 165), 32f)
            };
            foreach (CheckpointTrigger ct in Object.FindObjectsByType<CheckpointTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                libres.Add((ct.transform.position, 6f));
                if (ct.CreaturePatrolPoints != null) foreach (Transform pt in ct.CreaturePatrolPoints) if (pt != null) libres.Add((pt.position, 4f));
            }
            GameObject jer = Find("Jereth_World");
            if (jer != null)
            {
                libres.Add((jer.transform.position, 4f));
                SerializedProperty pts = new SerializedObject(jer.GetComponent<CreatureAI>()).FindProperty("patrolPoints");
                for (int i = 0; pts != null && i < pts.arraySize; i++)
                    if (pts.GetArrayElementAtIndex(i).objectReferenceValue is Transform pt) libres.Add((pt.position, 4f));
            }
            if (PlayerRig.Instance != null) libres.Add((PlayerRig.Instance.transform.position, 8f));
            GameObject jugador = Find("Player");
            if (jugador != null) libres.Add((jugador.transform.position, 8f));

            Physics.SyncTransforms();
            // Candidatos en rejilla con variación aleatoria
            var rnd = new System.Random(1311);
            var nuevos = new List<TreeInstance>();
            int objetivo = Mathf.Min(900, Mathf.RoundToInt(arboles.Length * (segunda ? 0.6f : 1.0f)));
            int totalProto = 0; foreach (int c in porProto) totalProto += c;
            var candidatos = new List<Vector2>();
            for (float x = 3; x < sz.x - 3; x += 3.6f)
                for (float z = 3; z < sz.z - 3; z += 3.6f)
                    candidatos.Add(new Vector2(x + (float)(rnd.NextDouble() - 0.5) * 3.5f, z + (float)(rnd.NextDouble() - 0.5) * 3.5f));
            // Barajar
            for (int i = candidatos.Count - 1; i > 0; i--) { int k = rnd.Next(i + 1); (candidatos[i], candidatos[k]) = (candidatos[k], candidatos[i]); }

            int descartadosFisica = 0;
            foreach (Vector2 c in candidatos)
            {
                if (nuevos.Count >= objetivo) break;
                float nx = c.x / sz.x, nz = c.y / sz.z;
                if (!permitidas.Contains(Dominante(nx, nz))) continue;
                if (td.GetSteepness(nx, nz) > 28f) continue;
                if (Cercano(c) < 3.6f) continue;
                Vector3 w = new Vector3(tp.x + c.x, tp.y + td.GetInterpolatedHeight(nx, nz), tp.z + c.y);
                bool libre = true;
                foreach (var (p, r) in libres)
                    if (new Vector2(w.x - p.x, w.z - p.z).sqrMagnitude < r * r) { libre = false; break; }
                if (!libre) continue;
                // Nada construido cerca (cabañas, rocas, límites, escondites, props)
                bool choca = false;
                foreach (Collider col in Physics.OverlapSphere(w + Vector3.up * 1.5f, 3f, ~0, QueryTriggerInteraction.Ignore))
                    if (!(col is TerrainCollider)) { choca = true; break; }
                if (choca) { descartadosFisica++; continue; }

                // Prototipo con la misma proporción que el bosque actual
                int proto = 0, tiro = rnd.Next(Mathf.Max(1, totalProto));
                for (int k = 0; k < porProto.Length; k++) { tiro -= porProto[k]; if (tiro < 0) { proto = k; break; } }
                float esc = 0.85f + (float)rnd.NextDouble() * 0.4f;
                nuevos.Add(new TreeInstance
                {
                    prototypeIndex = proto,
                    position = new Vector3(nx, 0f, nz),
                    widthScale = esc * (0.9f + (float)rnd.NextDouble() * 0.2f),
                    heightScale = esc,
                    rotation = (float)(rnd.NextDouble() * Math.PI * 2),
                    color = Color.white,
                    lightmapColor = Color.white
                });
                Registrar(c);
            }

            Undo.RegisterCompleteObjectUndo(td, "vegetación");
            var todos = new List<TreeInstance>(arboles); todos.AddRange(nuevos);
            td.SetTreeInstances(todos.ToArray(), true);
            t.Flush();
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();

            GameObject marca = new GameObject("Marcador_VegetacionExtra2");
            marca.SetActive(false);
            Undo.RegisterCreatedObjectUndo(marca, "marca");
            var capasTxt = new StringBuilder();
            foreach (int k in permitidas) capasTxt.Append(td.terrainLayers.Length > k && td.terrainLayers[k] != null ? td.terrainLayers[k].name + " " : k + " ");
            var protos = new StringBuilder(); for (int k = 0; k < porProto.Length; k++) protos.Append((td.treePrototypes[k].prefab != null ? td.treePrototypes[k].prefab.name : "?") + "=" + porProto[k] + " ");
            Ok($"Prototipos: {protos}");
            Ok($"Vegetación: {arboles.Length} árboles -> {todos.Count} (+{nuevos.Count}); capas de bosque: {capasTxt}; descartados por objetos cercanos: {descartadosFisica}");

            HornearNavMesh();
        }

        private static void HornearNavMesh()
        {
            Type tipo = Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");
            if (tipo == null) { Fail("paquete AI Navigation"); return; }
            Object[] superficies = Object.FindObjectsByType(tipo, FindObjectsSortMode.None);
            if (superficies.Length == 0) { Fail("NavMeshSurface"); return; }
            Type mgr = Type.GetType("Unity.AI.Navigation.Editor.NavMeshAssetManager, Unity.AI.Navigation.Editor");
            object inst = mgr?.GetProperty("instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            MethodInfo bake = mgr?.GetMethod("StartBakingSurfaces", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (inst == null || bake == null)
            {
                Fail("No se pudo hornear el NavMesh automáticamente: selecciona el NavMesh Surface y pulsa Bake");
                return;
            }
            bake.Invoke(inst, new object[] { superficies });
            Ok("NavMesh: horneado iniciado en " + superficies.Length + " superficie(s); espera a que termine y guarda la escena (Ctrl+S)");
        }

        // ------------------------------------------------------------------ 7. detección y avisos

        private static void Deteccion()
        {
            GameObject root = Find("Jereth_World");
            CreatureAI ai = root != null ? root.GetComponent<CreatureAI>() : null;
            if (ai == null) { Fail("CreatureAI en Jereth_World"); return; }
            SerializedObject so = new SerializedObject(ai);
            float d0 = so.FindProperty("dryVisionRange").floatValue, r0 = so.FindProperty("rainVisionRange").floatValue;
            so.FindProperty("dryVisionRange").floatValue = 18f;
            so.FindProperty("rainVisionRange").floatValue = 14f;
            so.FindProperty("closeDetectionDistance").floatValue = 4f;
            so.FindProperty("visionAngle").floatValue = 80f;
            so.ApplyModifiedProperties();
            Ok($"Criatura detecta más lejos: visión {d0} -> 18 m (con lluvia {r0} -> 14 m), cercanía 4 m, ángulo 80°");

            AvisosCriatura av = root.GetComponent<AvisosCriatura>();
            if (av == null) av = Undo.AddComponent<AvisosCriatura>(root);
            SerializedObject sa = new SerializedObject(av);
            sa.FindProperty("criatura").objectReferenceValue = ai;
            sa.ApplyModifiedProperties();
            Ok("Avisos de persecución: '¡Jereth te vio! ¡Escóndete para que no te atrape!' y otros");

            LatenciaCriatura lat = root.GetComponent<LatenciaCriatura>();
            if (lat == null) lat = Undo.AddComponent<LatenciaCriatura>(root);
            Ok("Patrulla desde la cabaña 2: la criatura duerme hasta abrir la puerta de la cabaña 2 y aparece en la zona cabin02");
        }

        // ------------------------------------------------------------------ 8. escondites exteriores

        private const string RutaEscondites = "Assets/Art/Environment/Models/Escondites/";

        private static bool Escondites()
        {
            GameObject grupo = Find("Escondites_Exteriores");
            if (grupo == null) { grupo = new GameObject("Escondites_Exteriores"); Undo.RegisterCreatedObjectUndo(grupo, "escondites"); }
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/HidingSpot.prefab");
            if (prefab == null) { Fail("Assets/Prefabs/Gameplay/HidingSpot.prefab"); return false; }

            // Junto a los senderos de patrulla y cerca de las cabañas (la criatura no entra a C1)
            var lista = new (string nombre, string modelo, Vector3 deseado)[]
            {
                ("Escondite_Lenera_C1", "Escondite_Lenera", new Vector3(97, 10, 150)),
                ("Escondite_Contenedor_Sendero1", "Escondite_Contenedor", new Vector3(132, 10, 132)),
                ("Escondite_Lenera_C2", "Escondite_Lenera", new Vector3(172, 10, 108)),
                ("Escondite_Contenedor_Fogata", "Escondite_Contenedor", new Vector3(212, 10, 190)),
                ("Escondite_Lenera_C3", "Escondite_Lenera", new Vector3(240, 10, 212)),
                ("Escondite_Contenedor_Lab", "Escondite_Contenedor", new Vector3(292, 10, 172)),
            };
            int hechos = 0;
            Terrain ter = Terrain.activeTerrain;
            foreach (var (nombre, modelo, deseado) in lista)
            {
                GameObject asset = Modelo(RutaEscondites + modelo + ".fbx");
                if (asset == null) { Fail(RutaEscondites + modelo + ".fbx"); continue; }
                GameObject root = Find(nombre);
                if (root != null) { Undo.DestroyObjectImmediate(root); Physics.SyncTransforms(); }
                root = new GameObject(nombre);
                Undo.RegisterCreatedObjectUndo(root, "escondite");
                root.transform.SetParent(grupo.transform, false);
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                inst.name = modelo + "_Modelo";
                inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = Vector3.one;

                Transform punto = DeepContiene(inst.transform, "_Punto");
                Transform salida = DeepContiene(inst.transform, "_Salida");
                Transform col = DeepContiene(inst.transform, "COL_");
                Transform vis = null;
                foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
                    if (t != col && t.GetComponent<MeshFilter>() != null && !t.name.StartsWith("COL_")) { vis = t; break; }
                if (punto == null || salida == null || col == null || vis == null) { Fail(nombre + ": faltan Punto/Salida/COL en el FBX"); continue; }
                Renderer cr = col.GetComponent<Renderer>(); if (cr != null) cr.enabled = false;

                // Escala real (unos 2.3 m de alto) por si el FBX viene en otra unidad
                Bounds vb = vis.GetComponent<Renderer>().bounds;
                if (vb.size.y < 1.2f || vb.size.y > 4f) inst.transform.localScale = Vector3.one * (2.3f / Mathf.Max(0.001f, vb.size.y));

                // Centrar el modelo en el escondite (la leñera viene desplazada en el FBX)
                Vector3 centroLocal = root.transform.InverseTransformPoint(col.GetComponent<Renderer>().bounds.center);
                inst.transform.localPosition -= new Vector3(centroLocal.x, 0f, centroLocal.z);

                // Lugar libre cerca del punto deseado, sobre el NavMesh
                Vector3 lugar = BuscarLugar(deseado, 1.6f);
                Vector3 salidaDir = salida.position - punto.position; salidaDir.y = 0f;
                float yawModelo = Quaternion.LookRotation(salidaDir.normalized, Vector3.up).eulerAngles.y;
                float yawDeseado = DireccionAbierta(lugar);
                root.transform.SetPositionAndRotation(lugar, Quaternion.Euler(0f, yawDeseado - yawModelo, 0f));
                float suelo = ter != null ? ter.SampleHeight(lugar) + ter.transform.position.y : lugar.y;
                Physics.SyncTransforms();
                float baseY = vis.GetComponent<Renderer>().bounds.min.y;
                root.transform.position += Vector3.up * (suelo - baseY - 0.03f);
                Physics.SyncTransforms();
                QuitarArboles(ter, root.transform.position, 3.5f);

                // Escondite jugable (prefab del compañero)
                GameObject hs = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                Undo.RegisterCreatedObjectUndo(hs, "hs");
                hs.name = "HidingSpot_" + nombre;
                Vector3 dir = salida.position - punto.position; dir.y = 0f; dir.Normalize();
                Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
                hs.transform.localScale = Vector3.one;
                hs.transform.SetPositionAndRotation(punto.position, look);
                Transform hide = Deep(hs.transform, "HidePoint");
                Transform exit = Deep(hs.transform, "ExitPoint");
                Transform sample = Deep(hs.transform, "HidingSpotSample");
                if (hide != null) hide.SetPositionAndRotation(punto.position, look);
                if (exit != null) exit.SetPositionAndRotation(new Vector3(salida.position.x, suelo + 0.05f, salida.position.z), look);
                if (sample != null) sample.gameObject.SetActive(false);
                Renderer own = hs.GetComponent<Renderer>(); if (own != null) own.enabled = false;
                // Una caja con la forma del escondite: bloquea el paso y recibe el rayo de [E] "Esconderse"
                BoxCollider bc = hs.GetComponent<BoxCollider>(); if (bc == null) bc = Undo.AddComponent<BoxCollider>(hs);
                Bounds cb = col.GetComponent<Renderer>().bounds;
                bc.enabled = true; bc.isTrigger = false;
                bc.center = hs.transform.InverseTransformPoint(cb.center);
                Vector3 sz = hs.transform.InverseTransformVector(cb.size);
                bc.size = new Vector3(Mathf.Abs(sz.x), Mathf.Abs(sz.y), Mathf.Abs(sz.z));
                // La caja del eje rotado puede quedar girada: usar el tamaño del mesh de colisión en su espacio
                MeshFilter cmf = col.GetComponent<MeshFilter>();
                if (cmf != null && cmf.sharedMesh != null)
                {
                    Bounds mb = cmf.sharedMesh.bounds;
                    Vector3 a = hs.transform.InverseTransformVector(col.TransformVector(new Vector3(mb.size.x, 0, 0)));
                    Vector3 b = hs.transform.InverseTransformVector(col.TransformVector(new Vector3(0, mb.size.y, 0)));
                    Vector3 c = hs.transform.InverseTransformVector(col.TransformVector(new Vector3(0, 0, mb.size.z)));
                    bc.size = new Vector3(Mathf.Abs(a.x) + Mathf.Abs(b.x) + Mathf.Abs(c.x), Mathf.Abs(a.y) + Mathf.Abs(b.y) + Mathf.Abs(c.y), Mathf.Abs(a.z) + Mathf.Abs(b.z) + Mathf.Abs(c.z));
                    bc.center = hs.transform.InverseTransformPoint(col.TransformPoint(mb.center));
                }
                Component spot = hs.GetComponent("HidingSpot");
                if (spot != null && hide != null && exit != null)
                {
                    SerializedObject so = new SerializedObject(spot);
                    so.FindProperty("hidePoint").objectReferenceValue = hide;
                    so.FindProperty("exitPoint").objectReferenceValue = exit;
                    so.ApplyModifiedProperties();
                }
                hechos++;
                Ok(nombre + " en " + root.transform.position.ToString("F1"));
            }
            Ok("Escondites exteriores: " + hechos);
            return hechos > 0;
        }

        private static GameObject Modelo(string ruta)
        {
            ModelImporter mi = AssetImporter.GetAtPath(ruta) as ModelImporter;
            if (mi == null) return null;
            bool cambio = false;
            if (!mi.bakeAxisConversion) { mi.bakeAxisConversion = true; cambio = true; }
            if (mi.importCameras || mi.importLights) { mi.importCameras = false; mi.importLights = false; cambio = true; }
            if (cambio) mi.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        }

        private static Vector3 BuscarLugar(Vector3 deseado, float radio)
        {
            for (float r = 0f; r <= 14f; r += 2f)
                for (int a = 0; a < (r == 0 ? 1 : 10); a++)
                {
                    Vector3 p = deseado + Quaternion.Euler(0, a * 36f, 0) * Vector3.forward * r;
                    if (!NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas)) continue;
                    bool libre = true;
                    foreach (Collider c in Physics.OverlapBox(h.position + Vector3.up * 1.2f, new Vector3(radio, 1.0f, radio), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                        if (!(c is TerrainCollider)) { libre = false; break; }
                    if (libre) return h.position;
                }
            log.AppendLine("  ..  sin lugar libre cerca de " + deseado + ", se usa el punto pedido");
            return deseado;
        }

        // Dirección con más espacio libre (hacia ahí mira la salida del escondite)
        private static float DireccionAbierta(Vector3 p)
        {
            float mejor = 0f, yaw = 0f;
            for (int a = 0; a < 12; a++)
            {
                Vector3 d = Quaternion.Euler(0, a * 30f, 0) * Vector3.forward;
                float dist = Physics.Raycast(p + Vector3.up * 1f, d, out RaycastHit h, 8f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 8f;
                if (NavMesh.SamplePosition(p + d * 2f, out NavMeshHit nh, 0.6f, NavMesh.AllAreas)) dist += 1f;
                if (dist > mejor + 0.01f) { mejor = dist; yaw = a * 30f; }
            }
            return yaw;
        }

        private static void QuitarArboles(Terrain t, Vector3 p, float radio)
        {
            if (t == null) return;
            TerrainData td = t.terrainData;
            Vector3 sz = td.size, tp = t.transform.position;
            var lista = td.treeInstances.ToList();
            int antes = lista.Count;
            lista.RemoveAll(a => new Vector2(tp.x + a.position.x * sz.x - p.x, tp.z + a.position.z * sz.z - p.z).sqrMagnitude < radio * radio);
            if (lista.Count == antes) return;
            Undo.RegisterCompleteObjectUndo(td, "árboles");
            td.SetTreeInstances(lista.ToArray(), true);
            EditorUtility.SetDirty(td);
        }

        private static Transform DeepContiene(Transform t, string parte)
        {
            if (t.name.Contains(parte)) return t;
            foreach (Transform c in t) { Transform r = DeepContiene(c, parte); if (r != null) return r; }
            return null;
        }

        // ------------------------------------------------------------------ 9. notas y expedientes nuevos

        private const string M = "Assets/Art/Environment/";

        private static void Documentos()
        {
            ConfigurarCabana3YLab.log = new StringBuilder();
            GameObject plantilla = Find("Note_World_cabin01");
            if (plantilla == null) plantilla = Find("Note_World_cabin03");
            if (plantilla == null) { Fail("plantilla de documento (Note_World_cabin01)"); return; }

            // Nota 4: junto a la llave de la cabaña 3 (en la cabaña 2)
            GameObject llave = Find("Key_World_cabin03");
            Doc("Note_World_cabin02_b", plantilla, "Notas/nota4.fbx", "Notas/nota4.mat", "Notas/nota4.png",
                "note.world.cabin02_conocido", "Nota arrugada",
                "Si alguna vez encuentras a alguien conocido en medio de estos árboles,\nasegúrate de que realmente sea esa persona.", "Leer",
                go => JuntoA(go, llave, 0.32f));

            // Nota 7: en el suelo junto al panel del código, a la entrada del laboratorio
            GameObject panel = Find("CodeKey");
            Doc("Note_World_lab_energia", plantilla, "Notas/nota7.fbx", "Notas/nota7.mat", "Notas/nota7.png",
                "note.world.lab_energia", "Nota junto a la entrada",
                "La energía fue interrumpida por seguridad.\nNecesitarás activar ambos generadores.\nAunque no estoy seguro de querer ver qué ocurrirá cuando vuelva la luz.", "Leer",
                go => EnElSuelo(go, panel, 0.9f));

            Transform lab = Find("Laboratorio_1") != null ? Find("Laboratorio_1").transform : null;
            // Nota 6: en el salón, sobre la mesa de laboratorio
            Doc("Note_World_lab_salon", plantilla, "Notas/nota6.1.fbx", "Notas/nota6.mat", "Notas/nota6.png",
                "note.world.lab_salon", "Nota en la mesa del laboratorio",
                "Finalmente llegaste.\nSupongo que ahora quieres respuestas.\nTen cuidado con lo que estás a punto de descubrir.", "Leer",
                go => SobreMueble(go, lab, new[] { "Mesa_Laboratorio", "Banco_Laboratorio", "Consola" }));
            // Nota 8: en la celda de Jereth, sobre la cama
            Doc("Note_World_lab_celda", plantilla, "Notas/nota8.fbx", "Notas/nota8.mat", "Notas/nota8.png",
                "note.world.lab_celda", "Nota en la celda",
                "No te preocupes por haber llegado tarde.\nEl procedimiento empezó antes de que salieras a buscarlo.", "Leer",
                go => SobreMueble(go, lab, new[] { "Cama_Celda", "Juguete_Celda" }));
            // Expediente 3: Emilio R., en el quirófano
            Doc("File_World_lab_emilio", plantilla, "Expedientes/expediente3.1.fbx", "Expedientes/Expediente3.mat", "Expendientes/expediente3.png",
                "file.world.lab_emilio", "Informe de contención 026: Emilio R.",
                "Instituto Cooper. Archivo de incidentes.\nINFORME DE CONTENCIÓN 026\nSujeto: Emilio R. · Estado: ejecutado · Edad: 26 años\nRegistro fotográfico · 19/10/1981\n\n" +
                "Incidente registrado: durante el cambio de turno, el sujeto permaneció inmóvil frente a la puerta. No respondió a instrucciones. A las 02:17, el personal detectó movimiento dentro de una sala que figuraba vacía.\n\n" +
                "Evaluación del director: alteración física irreversible. Suspender todo contacto directo.\n\n" +
                "Orden de contención: mantener la puerta sellada. No ingresar sin autorización del Dr. Cooper.\n\n" +
                "\"Entré solo a la habitación. Al revisar la grabación, aparecíamos dos.\"", "Revisar",
                go => SobreMueble(go, lab, new[] { "Mesa_Quirurgica", "Bandejas_Rinon", "Carrito_Instrumental", "Mesa_Expediente", "Lavabo" }));
            // Expediente 5: Andrei Stoica, en la consola del salón
            Doc("File_World_lab_andrei", plantilla, "Expedientes/expediente5.fbx", "Expedientes/Expediente5.mat", "Expendientes/expediente5.png",
                "file.world.lab_andrei", "Registro 037: Andrei Stoica",
                "Instituto Cooper. Unidad de Observación Clínica · 1981.\nINFORME DE ALTERACIÓN CONDUCTUAL — REGISTRO 037: ANDREI STOICA\nSujeto: masculino · Responsable: Dr. Cooper · Ingreso: ██/1981 · CLASIFICADO\n\n" +
                "01. Motivo del reporte: el paciente dejó de dormir tras la tercera dosis. Permanece de pie frente a la puerta durante toda la noche.\n" +
                "02. Respuesta a estímulos: luz, sin reacción. Voz humana, movimientos bruscos. Nombre propio, respuesta ausente.\n" +
                "03. Anomalías observadas: la mandíbula presenta desplazamiento progresivo. Se registran golpes desde la habitación incluso cuando el sujeto permanece inmóvil.\n" +
                "04. Orden del director: suspender las visitas. Mantener la observación desde el exterior. No interrumpir el tratamiento.\n\n" +
                "\"La fotografía fue tomada seis horas antes. Ya no se parece.\"\n\"Dice que está solo. En la grabación se oyen dos respiraciones.\"", "Revisar",
                go => SobreMueble(go, lab, new[] { "Mesa_Diseccion", "Consola", "Banco_Laboratorio", "Mesa_Laboratorio" }));

            string sub = ConfigurarCabana3YLab.log.ToString();
            foreach (string l in sub.Split('\n')) if (l.Contains("!!")) log.AppendLine(l);
        }

        private static void Doc(string nombre, GameObject plantilla, string modelo, string mat, string tex, string id, string titulo, string texto, string prompt, Action<GameObject> colocar)
        {
            GameObject go = Find(nombre);
            if (go == null)
            {
                go = Object.Instantiate(plantilla);
                go.name = nombre;
                Undo.RegisterCreatedObjectUndo(go, "doc");
            }
            Material m = ConfigurarCabana3YLab.MakeMaterial(M + "Materials/" + mat, M + "Textures/" + tex);
            ConfigurarCabana3YLab.SetupDoc(go, M + "Models/" + modelo, m, M + "Textures/" + tex, 30f, id, titulo, texto, prompt);
            colocar(go);
        }

        // Acostado sobre la misma superficie que otro objeto, a un lado
        private static void JuntoA(GameObject doc, GameObject otro, float separacion)
        {
            if (otro == null) { Fail("objeto de referencia para " + doc.name); return; }
            Bounds b = Limites(otro.transform);
            float sup = b.min.y;
            foreach (Vector3 d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                Vector3 p = b.center + d * separacion;
                if (Superficie(p + Vector3.up * 0.4f, doc, out RaycastHit h) && Mathf.Abs(h.point.y - sup) < 0.1f)
                { Acostar(doc, h.point, otro.transform.eulerAngles.y + 12f); return; }
            }
            if (Superficie(b.center + Vector3.up * 0.4f, doc, out RaycastHit h2)) Acostar(doc, h2.point + Vector3.right * 0.05f, 15f);
            else Fail("superficie junto a " + otro.name);
        }

        private static void EnElSuelo(GameObject doc, GameObject cerca, float lado)
        {
            if (cerca == null) { Fail("objeto de referencia para " + doc.name); return; }
            foreach (float f in new[] { 0.7f, -0.7f })
                foreach (float s in new[] { 1f, -1f })
                {
                    Vector3 p = cerca.transform.position + cerca.transform.right * lado * s + cerca.transform.forward * f;
                    p.y = cerca.transform.position.y + 0.3f;
                    if (Physics.Linecast(cerca.transform.position + cerca.transform.forward * f * 0.2f, p, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Superficie(p, doc, out RaycastHit h, 4f) && h.normal.y > 0.8f) { Acostar(doc, h.point, cerca.transform.eulerAngles.y + 25f); return; }
                }
            Fail("suelo junto a " + cerca.name);
        }

        private static void SobreMueble(GameObject doc, Transform raiz, string[] claves, int saltar = 0)
        {
            if (raiz == null) { Fail("Laboratorio_1"); return; }
            foreach (string clave in claves)
            {
                var piezas = raiz.GetComponentsInChildren<Renderer>(true).Where(r => r.name.Contains(clave)).ToList();
                foreach (Renderer pieza in piezas.Skip(Mathf.Min(saltar, Mathf.Max(0, piezas.Count - 1))))
                {
                    Bounds b = pieza.bounds;
                    Vector3 mejor = Vector3.zero; float mejorD = float.MaxValue; bool hay = false;
                    for (float fx = 0.2f; fx <= 0.81f; fx += 0.1f)
                        for (float fz = 0.2f; fz <= 0.81f; fz += 0.1f)
                        {
                            Vector3 p = new Vector3(Mathf.Lerp(b.min.x, b.max.x, fx), b.max.y + 0.3f, Mathf.Lerp(b.min.z, b.max.z, fz));
                            if (!Superficie(p, doc, out RaycastHit h, b.size.y + 0.5f)) continue;
                            if (h.normal.y < 0.9f || h.point.y < b.min.y + 0.25f || h.point.y > b.min.y + 1.7f) continue; // a la altura de una mesa, visible
                            // Debe caber el papel: superficie plana alrededor
                            bool plano = true;
                            foreach (Vector3 o in new[] { new Vector3(0.12f, 0, 0), new Vector3(-0.12f, 0, 0), new Vector3(0, 0, 0.12f), new Vector3(0, 0, -0.12f) })
                                if (!Superficie(h.point + o + Vector3.up * 0.2f, doc, out RaycastHit h2, 0.4f) || Mathf.Abs(h2.point.y - h.point.y) > 0.02f) { plano = false; break; }
                            if (!plano) continue;
                            // No encimar otro documento u objeto interactuable
                            bool ocupado = false;
                            foreach (Collider oc in Physics.OverlapSphere(h.point, 0.3f, ~0, QueryTriggerInteraction.Collide))
                            {
                                Interactable it = oc.GetComponentInParent<Interactable>();
                                if (it != null && !oc.transform.IsChildOf(doc.transform)) { ocupado = true; break; }
                            }
                            if (ocupado) continue;
                            float d = new Vector2(p.x - b.center.x, p.z - b.center.z).sqrMagnitude;
                            if (d < mejorD) { mejorD = d; mejor = h.point; hay = true; }
                        }
                    if (hay) { Acostar(doc, mejor, pieza.transform.eulerAngles.y + 8f); log.AppendLine("  ..  " + doc.name + " sobre " + pieza.name); return; }
                }
            }
            Fail("mueble para " + doc.name + " (" + string.Join(", ", claves) + ")");
        }

        private static bool Superficie(Vector3 desde, GameObject ignorar, out RaycastHit golpe, float largo = 1.2f)
        {
            Physics.SyncTransforms();
            golpe = default;
            var hits = Physics.RaycastAll(desde, Vector3.down, largo, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
            foreach (RaycastHit h in hits)
            {
                if (h.collider.transform.IsChildOf(ignorar.transform)) continue;
                if (h.collider.GetComponentInParent<Interactable>() != null) continue;
                golpe = h; return true;
            }
            return false;
        }

        private static void Acostar(GameObject doc, Vector3 punto, float yaw)
        {
            Undo.RecordObject(doc.transform, "acostar");
            doc.transform.SetParent(null, true);
            doc.transform.SetPositionAndRotation(punto, Quaternion.Euler(90f, yaw, 0f));
            Physics.SyncTransforms();
            float minY = float.MaxValue;
            foreach (Renderer r in doc.GetComponentsInChildren<Renderer>(false))
                if (r.enabled && r.gameObject != doc) minY = Mathf.Min(minY, r.bounds.min.y);
            if (minY < float.MaxValue) doc.transform.position += Vector3.up * (punto.y - minY + 0.004f);
            Ok(doc.name + " en " + doc.transform.position.ToString("F2"));
        }

        // ------------------------------------------------------------------ 10. diálogos estilo subtítulos

        private const string Degradado = "Assets/Art/UI/Dialogo/Degradado_Subtitulos.png";
        private const string SonidoLetra = "Assets/Audio/SFX/UI/Dialogo_Letra.wav";

        private static void Subtitulos()
        {
            DialogueCanvas dc = Object.FindAnyObjectByType<DialogueCanvas>(FindObjectsInactive.Include);
            if (dc == null) { Fail("DialogueCanvas"); return; }
            SerializedObject so = new SerializedObject(dc);
            GameObject viejo = so.FindProperty("panel").objectReferenceValue as GameObject;
            TMP_Text viejoNombre = so.FindProperty("speakerLabel").objectReferenceValue as TMP_Text;
            // La misma tipografía de la interfaz del juego (LiberationSans)
            TMP_FontAsset fuenteTexto = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (fuenteTexto == null && viejoNombre != null) fuenteTexto = viejoNombre.font;
            TMP_FontAsset fuenteNombre = fuenteTexto;

            Transform padre = dc.transform;
            Transform ya = padre.Find("DialogoSubtitulos");
            if (ya != null) Undo.DestroyObjectImmediate(ya.gameObject);
            if (viejo != null && viejo.name == "DialogoSubtitulos") viejo = null;

            GameObject raiz = Nuevo("DialogoSubtitulos", padre);
            Estirar(raiz.GetComponent<RectTransform>());

            // Degradado oscuro en la parte de abajo para que se lean bien
            TextureImporter ti = AssetImporter.GetAtPath(Degradado) as TextureImporter;
            if (ti != null && ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite; ti.mipmapEnabled = false; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
            }
            GameObject fondo = Nuevo("Degradado", raiz.transform);
            RectTransform rf = fondo.GetComponent<RectTransform>();
            rf.anchorMin = new Vector2(0, 0); rf.anchorMax = new Vector2(1, 0); rf.pivot = new Vector2(0.5f, 0);
            rf.anchoredPosition = Vector2.zero; rf.sizeDelta = new Vector2(0, 520);
            Image img = fondo.AddComponent<Image>();
            img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Degradado);
            img.color = img.sprite != null ? new Color(0.015f, 0.045f, 0.065f, 1f) : new Color(0.015f, 0.045f, 0.065f, 0.75f);
            img.raycastTarget = false;

            // Bloque apilado: nombre, texto, respuestas e indicación
            GameObject bloque = Nuevo("Bloque", raiz.transform);
            RectTransform rb = bloque.GetComponent<RectTransform>();
            rb.anchorMin = rb.anchorMax = new Vector2(0.5f, 0); rb.pivot = new Vector2(0.5f, 0);
            rb.anchoredPosition = new Vector2(0, 40); rb.sizeDelta = new Vector2(1300, 260);
            var vl = bloque.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment = TextAnchor.LowerCenter; vl.spacing = 8;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            var csf = bloque.AddComponent<ContentSizeFitter>(); csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_Text nombre = Texto("Hablante", bloque.transform, fuenteNombre, 22, new Color(0.149f, 0.588f, 1f), TextAlignmentOptions.Center);
            nombre.characterSpacing = 4; nombre.fontStyle = FontStyles.Bold;
            nombre.text = "VADRIK";
            TMP_Text cuerpo = Texto("Texto", bloque.transform, fuenteTexto, 27, new Color(0.86f, 0.9f, 0.93f), TextAlignmentOptions.Center);
            cuerpo.text = "…";
            cuerpo.lineSpacing = 4;

            GameObject resp = Nuevo("Respuestas", bloque.transform);
            var vr = resp.AddComponent<VerticalLayoutGroup>();
            vr.childAlignment = TextAnchor.UpperCenter; vr.spacing = 5; vr.padding = new RectOffset(240, 240, 4, 0);
            vr.childControlWidth = true; vr.childControlHeight = true; vr.childForceExpandWidth = true; vr.childForceExpandHeight = false;

            // Plantilla de respuesta
            GameObject op = Nuevo("Opcion", resp.transform);
            Image oi = op.AddComponent<Image>(); oi.color = Color.white;
            Button bt = op.AddComponent<Button>();
            ColorBlock cb = bt.colors;
            cb.normalColor = new Color(0.015f, 0.045f, 0.065f, 0.85f);
            cb.highlightedColor = new Color(0.149f, 0.588f, 1f, 0.45f);
            cb.selectedColor = new Color(0.149f, 0.588f, 1f, 0.32f);
            cb.pressedColor = new Color(0.149f, 0.588f, 1f, 0.7f);
            cb.disabledColor = new Color(0.015f, 0.045f, 0.065f, 0.4f);
            cb.colorMultiplier = 1f; cb.fadeDuration = 0.08f;
            bt.colors = cb; bt.targetGraphic = oi;
            var le = op.AddComponent<LayoutElement>(); le.minHeight = 38;
            var hl = op.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(20, 20, 6, 6); hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true;
            TMP_Text ot = Texto("Texto", op.transform, fuenteTexto, 21, new Color(0.78f, 0.84f, 0.87f), TextAlignmentOptions.Center);
            ot.text = "Continuar";

            TMP_Text ind = Texto("Indicacion", bloque.transform, fuenteTexto, 15, new Color(0.72f, 0.78f, 0.82f, 0.85f), TextAlignmentOptions.Center);
            ind.text = "[Espacio / E] continuar     [1-9] elegir respuesta     [Esc] salir";

            // Sonido de letras
            AudioSource src = raiz.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0f; src.ignoreListenerPause = true;
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(SonidoLetra);
            if (clip == null) Fail(SonidoLetra);

            SubtitulosDialogo sub = raiz.AddComponent<SubtitulosDialogo>();
            SerializedObject ss = new SerializedObject(sub);
            ss.FindProperty("cuerpo").objectReferenceValue = cuerpo;
            ss.FindProperty("respuestas").objectReferenceValue = resp.transform;
            ss.FindProperty("indicacion").objectReferenceValue = ind;
            ss.FindProperty("fuenteAudio").objectReferenceValue = src;
            ss.FindProperty("sonidoLetra").objectReferenceValue = clip;
            ss.ApplyModifiedProperties();

            // Conectar el DialogueCanvas del compañero al panel nuevo
            Undo.RecordObject(dc, "dialogo");
            so.FindProperty("panel").objectReferenceValue = raiz;
            so.FindProperty("speakerLabel").objectReferenceValue = nombre;
            so.FindProperty("dialogueBody").objectReferenceValue = cuerpo;
            so.FindProperty("choicesContainer").objectReferenceValue = resp.transform;
            so.FindProperty("choiceTemplate").objectReferenceValue = bt;
            so.FindProperty("closeButton").objectReferenceValue = null;
            so.FindProperty("hintLabel").objectReferenceValue = null;
            so.FindProperty("dialogueScroll").objectReferenceValue = null;
            so.FindProperty("choicesScroll").objectReferenceValue = null;
            so.ApplyModifiedProperties();

            op.SetActive(false);
            raiz.SetActive(false);
            if (viejo != null) { Undo.RecordObject(viejo, "viejo"); viejo.SetActive(false); }
            Ok("Diálogos estilo subtítulos (LiberationSans y colores de la interfaz, letras con sonido, respuestas numeradas 1-9)");
        }

        private static GameObject Nuevo(string nombre, Transform padre)
        {
            GameObject g = new GameObject(nombre, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(g, nombre);
            g.transform.SetParent(padre, false);
            g.layer = padre.gameObject.layer;
            return g;
        }

        private static void Estirar(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private static TMP_Text Texto(string nombre, Transform padre, TMP_FontAsset fuente, float tam, Color color, TextAlignmentOptions al)
        {
            GameObject g = Nuevo(nombre, padre);
            TextMeshProUGUI t = g.AddComponent<TextMeshProUGUI>();
            if (fuente != null) t.font = fuente;
            t.fontSize = tam; t.color = color; t.alignment = al;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            t.richText = true;
            return t;
        }

        // ------------------------------------------------------------------ capturas de revisión

        [MenuItem("Dark Mutant/Entorno/Capturas de ajustes")]
        public static void Capturas()
        {
            System.IO.Directory.CreateDirectory("Logs/Capturas");
            Light beam = null;
            Flashlight fl = Object.FindAnyObjectByType<Flashlight>(FindObjectsInactive.Include);
            if (fl != null) beam = new SerializedObject(fl).FindProperty("beam").objectReferenceValue as Light;

            int i = 0;
            foreach (KeyPickup k in Object.FindObjectsByType<KeyPickup>(FindObjectsSortMode.None)) { if (i++ >= 2) break; Objeto(k.transform, "AF_llave" + i, beam); }
            i = 0;
            foreach (NotePickup k in Object.FindObjectsByType<NotePickup>(FindObjectsSortMode.None)) { if (i++ >= 2) break; Objeto(k.transform, "AF_nota" + i, beam); }
            i = 0;
            foreach (FusePickup k in Object.FindObjectsByType<FusePickup>(FindObjectsSortMode.None)) { if (i++ >= 1) break; Objeto(k.transform, "AF_fusible" + i, beam); }
            Foto("AF_bosque1_linterna", new Vector3(150, 11.7f, 165), new Vector3(205, 11.5f, 160), beam, 60f);
            Foto("AF_bosque1_sin_luz", new Vector3(150, 11.7f, 165), new Vector3(205, 11.5f, 160), null, 60f);
            Foto("AF_bosque2_linterna", new Vector3(200, 11.7f, 125), new Vector3(225, 11.5f, 200), beam, 60f);
            Foto("AF_bosque_arriba", new Vector3(150, 90f, 60f), new Vector3(220, 10f, 170), null, 60f, true);
            GameObject j = Find("Jereth_World");
            if (j != null)
            {
                Bounds b = Limites(j.transform);
                Vector3 f = j.transform.forward; f.y = 0; f.Normalize();
                Foto("AF_criatura", b.center + f * 4.5f + Vector3.up * 0.2f, b.center, beam, 55f);
            }
            foreach (string e in new[] { "Escondite_Lenera_C1", "Escondite_Contenedor_Sendero1", "Escondite_Contenedor_Lab" })
            {
                GameObject eg = Find(e);
                Transform hs = eg != null ? DeepContiene(eg.transform, "HidingSpot_") : null;
                if (hs == null) continue;
                Vector3 f2 = hs.forward; f2.y = 0; f2.Normalize();
                Foto("AF_" + e, hs.position + f2 * 5f + Vector3.up * 1.6f, hs.position + Vector3.up * 0.9f, beam, 60f);
            }
            foreach (string d in new[] { "Note_World_cabin02_b", "Note_World_lab_energia", "Note_World_lab_salon", "Note_World_lab_celda", "File_World_lab_emilio", "File_World_lab_andrei" })
            {
                GameObject dg = Find(d);
                if (dg != null) Objeto(dg.transform, "AF_" + d, beam);
            }
            GameObject n = Find("Nino_Fogata");
            if (n != null) Foto("AF_fogata", n.transform.position + new Vector3(-5f, 1.7f, -3f), n.transform.position + Vector3.up * 0.8f, null, 60f);
            Debug.Log("[Ajustes finales] capturas en Logs/Capturas (AF_*)");
        }

        private static void Objeto(Transform t, string nombre, Light beam)
        {
            Bounds b = Limites(t);
            Vector3 c = b.center;
            Vector3 mejor = c + new Vector3(-1.2f, 1.0f, -1.2f);
            for (int a = 0; a < 8; a++)
            {
                Vector3 d = Quaternion.Euler(0, a * 45f, 0) * Vector3.forward;
                Vector3 p = c + d * 1.4f + Vector3.up * 0.9f;
                if (!Physics.Linecast(p, c + Vector3.up * 0.05f, ~0, QueryTriggerInteraction.Ignore)) { mejor = p; break; }
            }
            Foto(nombre, mejor, c, beam, 55f);
            Foto(nombre + "_sin_luz", mejor, c, null, 55f);
        }

        private static void Foto(string nombre, Vector3 pos, Vector3 mirar, Light beam, float fov, bool luzAmbiente = false)
        {
            GameObject go = new GameObject("CapturaTemp") { hideFlags = HideFlags.HideAndDontSave };
            Camera cam = go.AddComponent<Camera>(); cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 600f;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            go.transform.position = pos;
            go.transform.LookAt(mirar);
            if (beam != null)
            {
                Light l = go.AddComponent<Light>();
                l.type = LightType.Spot; l.color = beam.color; l.intensity = beam.intensity; l.range = beam.range;
                l.spotAngle = beam.spotAngle; l.innerSpotAngle = beam.innerSpotAngle; l.shadows = LightShadows.Soft;
            }
            Light sol = null;
            if (luzAmbiente) { sol = go.AddComponent<Light>(); sol.type = LightType.Directional; sol.intensity = 1.2f; }
            RenderTexture rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt; Texture2D tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
            System.IO.File.WriteAllBytes("Logs/Capturas/" + nombre + ".png", tex.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------------ utilidades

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

        private static void Escribir()
        {
            Debug.Log(log.ToString());
            try { System.IO.Directory.CreateDirectory("Logs"); System.IO.File.WriteAllText("Logs/AjustesFinales.txt", log.ToString()); } catch { }
        }

        private static void Ok(string s) => log.AppendLine("  OK  " + s);
        private static void Fail(string s) { log.AppendLine("  !!  FALTA: " + s); Debug.LogWarning("[Ajustes finales] " + s); }
    }
}
#endif
