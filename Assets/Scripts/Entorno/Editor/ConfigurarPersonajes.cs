#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace DarkMutant.EntornoEditor
{
    /// Herramienta de entorno: importa y coloca a los personajes (criatura, Dr. Cooper y el niño).
    /// Menú: Dark Mutant > Entorno > Configurar Personajes. Se puede ejecutar varias veces.
    /// No modifica scripts del juego; la animación de la criatura la maneja AnimadorCriatura.
    public static class ConfigurarPersonajes
    {
        private const string C = "Assets/Art/Characters/";
        private static StringBuilder log;

        [MenuItem("Dark Mutant/Entorno/Configurar Personajes")]
        public static void Run()
        {
            log = new StringBuilder("[Personajes] Resultado:\n");
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (string n in new[] { "Criatura", "Cooper", "Nino" })
                {
                    ConfigureModel(C + n + "/" + n + ".fbx");
                    ConfigureTexture(C + n + "/" + n + "_Color.png", false);
                    ConfigureTexture(C + n + "/" + n + "_Normal.png", true);
                }
                foreach (string a in AssetDatabase.FindAssets("t:Model", new[] { C.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath))
                    if (a.Contains("/Animaciones/")) ConfigureAnimation(a);
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();

            Material mCri = MakeMaterial("Criatura"), mCoo = MakeMaterial("Cooper"), mNin = MakeMaterial("Nino");
            AnimatorController acCri = CriaturaController();
            AnimatorController acCoo = SimpleController("Cooper", ("Herido", "Doctor_Injured"), ("Morir", "Doctor_Death"));
            AnimatorController acNin = SimpleController("Nino", ("Idle", "Nino_Idle"));

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configurar Personajes");
            Criatura(mCri, acCri);
            Cooper(mCoo, acCoo);
            Nino(mNin, acNin);
            Undo.CollapseUndoOperations(group);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString());
            try { System.IO.Directory.CreateDirectory("Logs"); System.IO.File.WriteAllText("Logs/ConfigurarPersonajes.txt", log.ToString()); } catch { }
        }


        [MenuItem("Dark Mutant/Entorno/Revisar Personajes (capturas)")]
        public static void Capturas()
        {
            System.IO.Directory.CreateDirectory("Logs/Capturas");
            Shot("Jereth_World", 3.2f, 1.2f);
            Shot("Cooper_Lab", 2.2f, 0.9f);
            Shot("Nino_Fogata", 2.2f, 0.6f);
            Debug.Log("[Personajes] capturas en Logs/Capturas");
        }

        private static void Shot(string name, float dist, float up)
        {
            GameObject t = Find(name);
            if (t == null) return;
            Bounds b = new Bounds(t.transform.position, Vector3.zero); bool any = false;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) { if (!r.enabled) continue; if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            Vector3 f = t.transform.forward; f.y = 0; f.Normalize();
            GameObject go = new GameObject("CapturaTemp") { hideFlags = HideFlags.HideAndDontSave };
            Camera cam = go.AddComponent<Camera>(); cam.fieldOfView = 55f; cam.nearClipPlane = 0.05f;
            go.transform.position = b.center + f * dist + Vector3.up * up * 0.3f;
            go.transform.LookAt(b.center);
            Light l = go.AddComponent<Light>(); l.type = LightType.Point; l.range = 10f; l.intensity = 4f;
            RenderTexture rt = new RenderTexture(700, 700, 24); cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt; Texture2D tex = new Texture2D(700, 700, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 700, 700), 0, 0); tex.Apply();
            System.IO.File.WriteAllBytes("Logs/Capturas/P_" + name + ".png", tex.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------------ importación

        private static void ConfigureModel(string path)
        {
            ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null) { Fail(path); return; }
            bool dirty = false;
            if (mi.animationType != ModelImporterAnimationType.Human) { mi.animationType = ModelImporterAnimationType.Human; dirty = true; }
            if (mi.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; dirty = true; }
            if (mi.importAnimation) { mi.importAnimation = false; dirty = true; }
            if (dirty) mi.SaveAndReimport();
            Ok("Modelo humanoide " + path);
        }

        private static void ConfigureAnimation(string path)
        {
            ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null) return;
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = true;
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            bool loop = !(name.Contains("Attack") || name.Contains("Jumpscare") || name.Contains("Death"));
            ModelImporterClipAnimation[] clips = mi.defaultClipAnimations;
            if (clips == null || clips.Length == 0) { Fail("sin animación en " + path); return; }
            ModelImporterClipAnimation clip = clips[0];
            clip.name = name;
            clip.loopTime = loop;
            clip.loopPose = loop;
            clip.lockRootRotation = true;      // Bake Into Pose: rotación
            clip.lockRootHeightY = true;       // Bake Into Pose: altura
            clip.lockRootPositionXZ = true;    // Bake Into Pose: XZ (no se desplaza)
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
            // Poses en el suelo (Cooper sentado/muriendo): la altura se toma de los pies para que no flote
            clip.heightFromFeet = name.StartsWith("Doctor_");
            mi.clipAnimations = new[] { clip };
            mi.SaveAndReimport();
            Ok("Animación " + name + (loop ? " (bucle)" : ""));
        }

        private static void ConfigureTexture(string path, bool normal)
        {
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Fail(path); return; }
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.maxTextureSize = 2048;
            ti.SaveAndReimport();
        }

        private static Material MakeMaterial(string n)
        {
            string path = C + n + "/" + n + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            Texture2D col = AssetDatabase.LoadAssetAtPath<Texture2D>(C + n + "/" + n + "_Color.png");
            Texture2D nor = AssetDatabase.LoadAssetAtPath<Texture2D>(C + n + "/" + n + "_Normal.png");
            if (col != null) { m.SetTexture("_BaseMap", col); m.SetTexture("_MainTex", col); } else Fail("textura de color de " + n);
            m.SetColor("_BaseColor", Color.white);
            if (nor != null) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static AnimationClip Clip(string folder, string file)
        {
            string path = C + folder + "/Animaciones/" + file + ".fbx";
            AnimationClip c = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview__"));
            if (c == null) Fail("clip " + path);
            return c;
        }

        private static AnimatorController CriaturaController()
        {
            string path = C + "Criatura/Criatura.controller";
            AssetDatabase.DeleteAsset(path);
            AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Velocidad", AnimatorControllerParameterType.Float);
            ac.AddParameter("Buscando", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Atrapado", AnimatorControllerParameterType.Bool);
            AnimatorStateMachine sm = ac.layers[0].stateMachine;

            AnimatorState loco = ac.CreateBlendTreeInController("Locomocion", out BlendTree tree, 0);
            tree.blendParameter = "Velocidad";
            tree.useAutomaticThresholds = false;
            tree.AddChild(Clip("Criatura", "Jereth_Idle"), 0f);
            tree.AddChild(Clip("Criatura", "Jereth_Walk"), 1.8f);
            tree.AddChild(Clip("Criatura", "Jereth_Run"), 4.2f);
            sm.defaultState = loco;

            AnimatorState buscar = sm.AddState("Buscar");
            buscar.motion = Clip("Criatura", "Jereth_Search");
            AnimatorState atacar = sm.AddState("Atacar");
            atacar.motion = Clip("Criatura", "Jereth_Attack");

            AnimatorStateTransition t = loco.AddTransition(buscar); t.hasExitTime = false; t.duration = 0.25f; t.AddCondition(AnimatorConditionMode.If, 0, "Buscando");
            t = buscar.AddTransition(loco); t.hasExitTime = false; t.duration = 0.25f; t.AddCondition(AnimatorConditionMode.IfNot, 0, "Buscando");
            t = sm.AddAnyStateTransition(atacar); t.hasExitTime = false; t.duration = 0.1f; t.canTransitionToSelf = false; t.AddCondition(AnimatorConditionMode.If, 0, "Atrapado");
            t = atacar.AddTransition(loco); t.hasExitTime = false; t.duration = 0.25f; t.AddCondition(AnimatorConditionMode.IfNot, 0, "Atrapado");
            Ok("Animator de la criatura (quieto/caminar/correr, buscar, atacar)");
            return ac;
        }

        private static AnimatorController SimpleController(string n, params (string state, string clip)[] states)
        {
            string path = C + n + "/" + n + ".controller";
            AssetDatabase.DeleteAsset(path);
            AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine sm = ac.layers[0].stateMachine;
            AnimatorState first = null;
            foreach (var s in states)
            {
                AnimatorState st = sm.AddState(s.state);
                st.motion = Clip(n, s.clip);
                if (first == null) { first = st; sm.defaultState = st; }
                else
                {
                    ac.AddParameter(s.state, AnimatorControllerParameterType.Trigger);
                    AnimatorStateTransition t = sm.AddAnyStateTransition(st);
                    t.hasExitTime = false; t.duration = 0.2f; t.canTransitionToSelf = false;
                    t.AddCondition(AnimatorConditionMode.If, 0, s.state);
                }
            }
            Ok("Animator de " + n);
            return ac;
        }

        // ------------------------------------------------------------------ escena

        private static void Criatura(Material mat, AnimatorController ac)
        {
            GameObject root = Find("Jereth_World");
            if (root == null) { Fail("Jereth_World"); return; }
            Undo.RegisterFullObjectHierarchyUndo(root, "criatura");
            Renderer placeholder = root.GetComponent<Renderer>();
            if (placeholder != null) placeholder.enabled = false;

            NavMeshAgent agent = root.GetComponent<NavMeshAgent>();
            float baseOffset = agent != null ? agent.baseOffset : 1f;
            GameObject model = PlaceModel(root.transform, "Criatura_Modelo", C + "Criatura/Criatura.fbx", mat, ac, 2.5f, new Vector3(0f, -baseOffset, 0f));

            AnimadorCriatura anim = root.GetComponent<AnimadorCriatura>();
            if (anim == null) anim = Undo.AddComponent<AnimadorCriatura>(root);
            SerializedObject so = new SerializedObject(anim);
            so.FindProperty("animator").objectReferenceValue = model != null ? model.GetComponent<Animator>() : null;
            so.ApplyModifiedProperties();

            // Apagar ayudas de depuración (letrero "Patrol", líneas de visión)
            Component ai = root.GetComponent("CreatureAI");
            if (ai != null)
            {
                SerializedObject sa = new SerializedObject(ai);
                foreach (string p in new[] { "showVisionDebug", "showDestinationDebug", "showStateDebug", "showNoiseDebug" })
                {
                    SerializedProperty sp = sa.FindProperty(p);
                    if (sp != null) sp.boolValue = false;
                }
                sa.ApplyModifiedProperties();
                Ok("Depuración de la criatura apagada (sin letrero Patrol)");
                Patrulla(sa, root);
            }
            else Fail("CreatureAI en Jereth_World");
            Ok("Criatura con modelo animado " + root.transform.position.ToString("F1"));
        }

        /// Recorrido de patrulla por los senderos del bosque, lejos del laboratorio y de la cabaña inicial.
        private static void Patrulla(SerializedObject sa, GameObject creature)
        {
            GameObject parent = Find("Jereth_World_PatrolPoints");
            if (parent == null) { Fail("Jereth_World_PatrolPoints"); return; }
            Undo.RegisterFullObjectHierarchyUndo(parent, "patrulla");
            Vector2[] ruta =
            {
                new Vector2(212f, 176f), // al norte de la fogata
                new Vector2(220f, 200f), // camino a la cabaña 3
                new Vector2(193f, 206f), // bosque entre C3 y la fogata
                new Vector2(158f, 172f), // camino de la cabaña 1 a la fogata
                new Vector2(172f, 128f), // camino a la cabaña 2
                new Vector2(200f, 140f), // al sur de la fogata
            };
            Terrain terrain = Terrain.activeTerrain;
            var points = new List<Transform>();
            for (int i = 0; i < ruta.Length; i++)
            {
                string n = "PatrolPoint" + (i + 1).ToString("00");
                Transform t = parent.transform.Find(n);
                if (t == null)
                {
                    GameObject g = new GameObject(n);
                    Undo.RegisterCreatedObjectUndo(g, "pp");
                    g.transform.SetParent(parent.transform, false);
                    t = g.transform;
                }
                float y = terrain != null ? terrain.SampleHeight(new Vector3(ruta[i].x, 0, ruta[i].y)) + terrain.transform.position.y : creature.transform.position.y;
                Vector3 p = new Vector3(ruta[i].x, y, ruta[i].y);
                if (NavMesh.SamplePosition(p, out NavMeshHit hit, 6f, NavMesh.AllAreas)) p = hit.position;
                else Fail("punto de patrulla fuera del NavMesh " + p.ToString("F0"));
                t.position = p;
                points.Add(t);
            }
            // Puntos sobrantes de una versión anterior
            foreach (Transform c in parent.transform.Cast<Transform>().ToArray())
                if (!points.Contains(c)) Undo.DestroyObjectImmediate(c.gameObject);
            SerializedProperty arr = sa.FindProperty("patrolPoints");
            arr.arraySize = points.Count;
            for (int i = 0; i < points.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            sa.ApplyModifiedProperties();
            Ok("Patrulla de " + points.Count + " puntos por los senderos");
        }

        private static void Cooper(Material mat, AnimatorController ac)
        {
            GameObject lab = Find("Laboratorio_1");
            Transform punto = lab != null ? Deep(lab.transform, "Punto_Cooper_Herido") : null;
            Transform puerta = lab != null ? Deep(lab.transform, "Puerta_Entrada") : null;
            if (punto == null) { Fail("Punto_Cooper_Herido"); return; }
            GameObject root = Find("Cooper_Lab");
            if (root == null) { root = new GameObject("Cooper_Lab"); Undo.RegisterCreatedObjectUndo(root, "cooper"); }
            Undo.RecordObject(root.transform, "cooper");
            Vector3 dir = puerta != null ? puerta.position - punto.position : -punto.forward;
            dir.y = 0f; if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            root.transform.SetPositionAndRotation(punto.position, Quaternion.LookRotation(dir.normalized, Vector3.up));
            GameObject model = PlaceModel(root.transform, "Cooper_Modelo", C + "Cooper/Cooper.fbx", mat, ac, 1.8f, Vector3.zero);
            if (model != null && model.GetComponent<AjustarPoseAlSuelo>() == null) model.AddComponent<AjustarPoseAlSuelo>();
            CapsuleCollider cc = root.GetComponent<CapsuleCollider>(); if (cc == null) cc = Undo.AddComponent<CapsuleCollider>(root);
            cc.center = new Vector3(0f, 0.6f, 0f); cc.height = 1.2f; cc.radius = 0.4f;
            Ok("Dr. Cooper herido en el salón del laboratorio " + root.transform.position.ToString("F1"));
        }

        private static void Nino(Material mat, AnimatorController ac)
        {
            GameObject fogata = Find("Fogata");
            if (fogata == null) { Fail("Fogata"); return; }
            GameObject root = Find("Nino_Fogata");
            if (root == null) { root = new GameObject("Nino_Fogata"); Undo.RegisterCreatedObjectUndo(root, "nino"); }
            Undo.RecordObject(root.transform, "nino");
            Vector3 fire = fogata.transform.position;
            Vector3 p = fire + new Vector3(-1.9f, 0f, 1.1f);
            Physics.SyncTransforms();
            if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.transform.root != fogata.transform)
                p.y = hit.point.y;
            else if (Terrain.activeTerrain != null)
                p.y = Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y;
            Vector3 look = fire - p; look.y = 0f;
            root.transform.SetPositionAndRotation(p, Quaternion.LookRotation(look.normalized, Vector3.up));
            PlaceModel(root.transform, "Nino_Modelo", C + "Nino/Nino.fbx", mat, ac, 1.3f, Vector3.zero);
            CapsuleCollider cc = root.GetComponent<CapsuleCollider>(); if (cc == null) cc = Undo.AddComponent<CapsuleCollider>(root);
            cc.center = new Vector3(0f, 0.65f, 0f); cc.height = 1.3f; cc.radius = 0.3f;
            Ok("Niño junto a la fogata mirando el fuego " + root.transform.position.ToString("F1"));
        }

        /// Instancia el modelo como hijo, con su material y Animator, escalado a la altura indicada (m) y con los pies en 'local'.
        private static GameObject PlaceModel(Transform parent, string childName, string fbx, Material mat, AnimatorController ac, float height, Vector3 local)
        {
            Transform old = parent.Find(childName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (asset == null) { Fail(fbx); return null; }
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            Undo.RegisterCreatedObjectUndo(inst, "model");
            inst.name = childName;
            inst.transform.localPosition = local;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                Material[] ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) ms[i] = mat;
                r.sharedMaterials = ms;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
            }
            // Escala: altura real del modelo en la escena -> altura deseada en metros
            Bounds b = new Bounds(); bool any = false;
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (any && b.size.y > 0.01f)
            {
                float k = height / b.size.y;
                inst.transform.localScale = Vector3.one * k;
                // Pies al nivel indicado
                Physics.SyncTransforms();
                Bounds b2 = new Bounds(); bool any2 = false;
                foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true)) { if (!any2) { b2 = r.bounds; any2 = true; } else b2.Encapsulate(r.bounds); }
                float targetY = parent.TransformPoint(local).y;
                inst.transform.position += Vector3.up * (targetY - b2.min.y);
            }
            Animator an = inst.GetComponent<Animator>(); if (an == null) an = inst.AddComponent<Animator>();
            an.runtimeAnimatorController = ac;
            an.applyRootMotion = false;
            an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            foreach (Collider c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            GameObjectUtility.SetStaticEditorFlags(inst, 0);
            return inst;
        }

        /// Muestrea la animación y baja el modelo hasta que su punto más bajo en esa pose toque el piso.
        private static void SnapPoseToFloor(GameObject model, AnimationClip clip, float floorY)
        {
            if (model == null || clip == null) return;
            clip.SampleAnimation(model, clip.length * 0.5f);
            float minY = float.MaxValue;
            Mesh baked = new Mesh();
            foreach (SkinnedMeshRenderer smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.BakeMesh(baked, true);
                foreach (Vector3 v in baked.vertices) minY = Mathf.Min(minY, smr.transform.TransformPoint(v).y);
            }
            Object.DestroyImmediate(baked);
            if (minY < float.MaxValue)
            {
                model.transform.position += Vector3.up * (floorY - minY + 0.01f);
                Ok("Pose sentada de " + model.name + " ajustada al piso (" + (floorY - minY).ToString("F2") + " m)");
            }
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
            if (t == null) return null;
            if (t.name == name) return t;
            foreach (Transform c in t) { Transform r = Deep(c, name); if (r != null) return r; }
            return null;
        }

        private static void Ok(string s) => log.AppendLine("  OK  " + s);
        private static void Fail(string s) { log.AppendLine("  !!  FALTA: " + s); Debug.LogWarning("[Personajes] Falta: " + s); }
    }
}
#endif
