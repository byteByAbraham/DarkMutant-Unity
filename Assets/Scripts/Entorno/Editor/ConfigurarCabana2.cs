#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkMutant.EntornoEditor
{
    /// Herramienta de una sola vez (entorno): deja jugable la Cabaña 2 usando los objetos
    /// de gameplay que ya existen en la escena. No modifica scripts del juego.
    /// Menú: Dark Mutant > Entorno > Configurar Cabaña 2. Se puede ejecutar varias veces.
    public static class ConfigurarCabana2
    {
        private const string M = "Assets/Art/Environment/";
        private static StringBuilder log;

        [MenuItem("Dark Mutant/Entorno/Configurar Cabaña 2")]
        public static void Run()
        {
            log = new StringBuilder("[Cabaña 2] Resultado:\n");
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configurar Cabaña 2");

            GameObject cab2 = Find("Cabana_2");
            Transform interior = cab2 != null ? Deep(cab2.transform, "Cabana2_Interior") : null;
            if (cab2 == null || interior == null) { Debug.LogError("[Cabaña 2] No encontré Cabana_2/Cabana2_Interior"); return; }
            float yaw = cab2.transform.eulerAngles.y;
            GameObject porch = Find("Note_World_cabin01");

            FixMaterials();

            // 1. Llave de la cabaña 2 (bosque): se respeta la posición que eligió el usuario
            GameObject key2 = Find("Key_World_cabin02");
            if (key2 != null)
            {
                SetupPickup(key2, M + "Models/Interactivos/Prop_Llave_Cabana_2.fbx", "Prop_Llave_Cabana_2", new Vector3(0.06f, 0.05f, 0.06f));
                SnapToTerrain(key2);
                Lift(key2, key2.transform.position.y);
                SetStr(key2, "KeyPickup", "keyTitle", "Llave de la segunda cabaña");
                SetStr(key2, "KeyPickup", "keyDescription", "Estaba tirada al pie de un árbol, junto a una nota clavada en el tronco.");
                Ok("Llave C2 en el bosque " + key2.transform.position.ToString("F2"));
            }
            else Fail("Key_World_cabin02");

            // 2. Nota del bosque clavada en el árbol más cercano a la llave
            GameObject forestNote = Find("Note_World_forest_key");
            if (forestNote == null && porch != null) forestNote = Clone(porch, "Note_World_forest_key");
            if (forestNote != null && key2 != null)
            {
                SetupDoc(forestNote, M + "Models/Notas/nota9.fbx", null, M + "Textures/Notas/nota9.png",
                    "note.world.forest_key", "Nota en el árbol", "Hay algo extraño en este bosque. Siempre lo hubo.", "Leer");
                PinOnTree(forestNote, key2.transform.position);
            }
            else Fail("Note_World_forest_key");

            // 3. Puerta, 4. escondite
            SetupDoor(cab2);
            SetupHiding(interior);

            Vector3 p;
            // 5. Pila sobre la silla de la familia (planta baja)
            GameObject bat = Find("Battery_World_forest01");
            if (bat != null && SurfaceLocal(interior, "C2_Altillo_Comoda", 0.2f, 0.45f, out p))
            {
                Undo.RegisterFullObjectHierarchyUndo(bat, "bat");
                foreach (Renderer r in bat.GetComponentsInChildren<Renderer>(true)) if (!r.transform.name.StartsWith("Bateria_Prop") && !IsUnder(r.transform, "Bateria_Prop")) r.enabled = false;
                foreach (Collider c in bat.GetComponentsInChildren<Collider>(true)) if (c.gameObject != bat) c.enabled = false;
                bat.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw + 25f, 0));
                SetupPickup(bat, M + "Models/Interactivos/Bateria_Prop.fbx", "Bateria_Prop", new Vector3(0.05f, 0.05f, 0.05f));
                Lift(bat, p.y);
                Ok("Pila sobre la cómoda del altillo " + bat.transform.position.ToString("F2"));
            }
            else Fail("Battery_World_forest01 / C2_Altillo_Comoda");

            // 6. Fusible sobre la estufa (planta baja)
            GameObject fuse = Find("Fuse_World");
            if (fuse != null && SurfaceLocal(interior, "C2_Mesa_Familia", 0.045f, 0.5f, out p))
            {
                Undo.RegisterFullObjectHierarchyUndo(fuse, "fuse");
                fuse.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw + 10f, 0));
                SetupPickup(fuse, M + "Models/Interactivos/Prop_Fusible.fbx", "Prop_Fusible", new Vector3(0.06f, 0.04f, 0.06f));
                Lift(fuse, p.y);
                SetStr(fuse, "FusePickup", "fuseTitle", "Fusible de cerámica");
                SetStr(fuse, "FusePickup", "fuseDescription", "Un fusible viejo que todavía sirve. Debe ser para algún generador.");
                SetStr(fuse, "FusePickup", "objectiveAfterPickup", "");
                Ok("Fusible en la orilla de la mesa de la familia " + fuse.transform.position.ToString("F2"));
            }
            else Fail("Fuse_World / C2_Mesa_Familia");

            // 7. Llave de la cabaña 3 sobre la cama de los padres (altillo)
            GameObject key3 = Find("Key_World_cabin03");
            if (key3 == null && key2 != null) key3 = Clone(key2, "Key_World_cabin03");
            if (key3 != null && FloorBeside(cab2, interior, "C2_Altillo_Cama_Familia", new Vector3(0f, 0f, 1.25f), out p))
            {
                Transform old = Deep(key3.transform, "Prop_Llave_Cabana_2");
                if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
                key3.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw + 40f, 0));
                SetupPickup(key3, M + "Models/Interactivos/Prop_Llave_Cabana_3.fbx", "Prop_Llave_Cabana_3", new Vector3(0.06f, 0.05f, 0.06f));
                Lift(key3, p.y);
                SetStr(key3, "KeyPickup", "keyId", "key.world.cabin03");
                SetStr(key3, "KeyPickup", "keyTitle", "Llave de la tercera cabaña");
                SetStr(key3, "KeyPickup", "keyDescription", "Estaba tirada en el piso, a los pies de la cama de los padres.");
                SetStr(key3, "KeyPickup", "objectiveAfterPickup", "");
                Ok("Llave C3 en el piso, a los pies de la cama " + key3.transform.position.ToString("F2"));
            }
            else Fail("Key_World_cabin03 / C2_Altillo_Cama_Familia");

            // 8. Nota interior (nota2) dentro de la cuna
            GameObject n2 = Find("Note_World_cabin02");
            if (n2 == null && porch != null) n2 = Clone(porch, "Note_World_cabin02");
            if (n2 != null && FloorBeside(cab2, interior, "C2_Altillo_Cuna", new Vector3(0.6f, 0f, 0f), out p))
            {
                SetupDoc(n2, M + "Models/Notas/nota2.fbx", null, M + "Textures/Notas/nota2 (2).png",
                    "note.world.cabin02", "Nota junto a la cuna",
                    "¿Cuánto tiempo ha pasado desde la última vez que viste a tu hijo?\n\n¿Estás seguro de que todavía puedes reconocerlo?", "Leer");
                LayFlat(n2, p, yaw + 180f);
                Ok("Nota 2 en el piso junto a la cuna " + n2.transform.position.ToString("F2"));
            }
            else Fail("Note_World_cabin02 / C2_Altillo_Cuna");

            // 9. Expediente (expediente4) sobre la cómoda del altillo
            GameObject ex = Find("File_World_cabin02");
            if (ex == null && porch != null) ex = Clone(porch, "File_World_cabin02");
            if (ex != null && SurfaceLocal(interior, "C2_Altillo_Comoda", 0.68f, 0.45f, out p))
            {
                ModelImporter mi = AssetImporter.GetAtPath(M + "Models/Expendientes/expediente4.fbx") as ModelImporter;
                if (mi != null && !mi.bakeAxisConversion) { mi.bakeAxisConversion = true; mi.SaveAndReimport(); }
                Material exMat = MakeMaterial(M + "Materials/Expedientes/Expediente4.mat", M + "Textures/Expendientes/expediente4.png");
                SetupDoc(ex, M + "Models/Expendientes/expediente4.fbx", exMat, M + "Textures/Expendientes/expediente4.png",
                    "file.world.cabin02_emil", "Expediente de Emil Dumitrescu",
                    "Instituto Cooper. Unidad de Observación Clínica, 1981.\nReporte de conducta del paciente: Emil Dumitrescu. Fecha: 27/10/1981.\n\n" +
                    "Conducta habitual: permanece sentado frente a una esquina vacía. No solicita agua ni alimento. Cambia de postura únicamente cuando el personal deja de observarlo.\n\n" +
                    "Registros: 00:40 sonríe al escuchar pasos en el corredor. 01:15 golpea la pared con intervalos regulares. 01:15 mueve sus labios sin emitir sonido.\n\n" +
                    "Cambios tras la dosis: ausencia de sueño, rigidez prolongada, aumento de agresividad durante la revisión de las manos.\n\n" +
                    "Medidas de contención: vigilancia por parejas. No ingresar durante los episodios de inmovilidad. Suspender las entrevistas individuales.\n\n" +
                    "Evaluación: deterioro conductual progresivo.", "Revisar");
                LayFlat(ex, p, yaw + 15f);
                Ok("Expediente sobre la cómoda " + ex.transform.position.ToString("F2"));
            }
            else Fail("File_World_cabin02 / C2_Altillo_Comoda");

            // 10. Objetivos
            SetupObjectives();

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString());
        }

        [MenuItem("Dark Mutant/Entorno/Voltear nota del bosque")]
        public static void FlipForestNote()
        {
            GameObject n = Find("Note_World_forest_key");
            if (n == null) return;
            Undo.RecordObject(n.transform, "Voltear nota");
            n.transform.Rotate(0f, 180f, 0f, Space.World);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        // ------------------------------------------------------------------ partes

        private static void SetupDoor(GameObject cab2)
        {
            GameObject door = Find("Door_World_cabin02");
            Transform puerta = Deep(cab2.transform, "Puerta_Frontal");
            if (door == null || puerta == null) { Fail("Door_World_cabin02 / Puerta_Frontal de Cabana_2"); return; }
            Transform hinge = Deep(door.transform, "Hinge");
            Transform leaf = Deep(door.transform, "DoorLeaf_Collider");
            if (hinge == null || leaf == null) { Fail("Hinge / DoorLeaf_Collider en Door_World_cabin02"); return; }
            Undo.RegisterFullObjectHierarchyUndo(door, "door");
            Undo.RecordObject(puerta.gameObject, "puerta");

            door.transform.SetParent(null, true);
            door.transform.SetPositionAndRotation(puerta.position, puerta.rotation);
            door.transform.localScale = Vector3.one;
            hinge.localPosition = Vector3.zero; hinge.localRotation = Quaternion.identity; hinge.localScale = Vector3.one;

            Transform visual = Deep(hinge, "Puerta_Visual");
            if (visual == null)
            {
                GameObject v = new GameObject("Puerta_Visual");
                Undo.RegisterCreatedObjectUndo(v, "visual");
                v.transform.SetParent(hinge, false);
                visual = v.transform;
            }
            visual.localPosition = Vector3.zero; visual.localRotation = Quaternion.identity; visual.localScale = Vector3.one;
            MeshFilter mf = visual.GetComponent<MeshFilter>(); if (mf == null) mf = visual.gameObject.AddComponent<MeshFilter>();
            MeshRenderer mr = visual.GetComponent<MeshRenderer>(); if (mr == null) mr = visual.gameObject.AddComponent<MeshRenderer>();
            mf.sharedMesh = puerta.GetComponent<MeshFilter>().sharedMesh;
            mr.sharedMaterials = puerta.GetComponent<MeshRenderer>().sharedMaterials;
            GameObjectUtility.SetStaticEditorFlags(visual.gameObject, 0);

            BoxCollider src = puerta.GetComponent<BoxCollider>();
            MeshFilter leafMf = leaf.GetComponent<MeshFilter>(); if (leafMf != null) leafMf.sharedMesh = null;
            leaf.localRotation = Quaternion.identity;
            leaf.localPosition = src != null ? src.center : new Vector3(0.53f, 1.19f, 0f);
            leaf.localScale = src != null ? src.size : new Vector3(1.06f, 2.34f, 0.18f);
            BoxCollider lb = leaf.GetComponent<BoxCollider>(); if (lb != null) { lb.center = Vector3.zero; lb.size = Vector3.one; }

            Component di = door.GetComponent("DoorInteractable");
            if (di != null)
            {
                SerializedObject so = new SerializedObject(di);
                so.FindProperty("hinge").objectReferenceValue = hinge;
                so.FindProperty("lockedMessage").stringValue = "Está cerrada con llave.";
                so.FindProperty("unlockedMessage").stringValue = "La cerradura cede. La puerta se abre con un crujido.";
                so.FindProperty("objectiveAfterFirstOpen").stringValue = "";
                so.ApplyModifiedProperties();
            }
            puerta.gameObject.SetActive(false);
            Ok("Puerta C2 en la bisagra real " + door.transform.position.ToString("F2") + " (Puerta_Frontal de C2 desactivada)");
        }

        private static void SetupHiding(Transform interior)
        {
            GameObject hs = Find("HidingSpot_World_forest01");
            Transform punto = Deep(interior, "Escondite_C2_Punto");
            Transform salida = Deep(interior, "Escondite_C2_Salida");
            if (hs == null || punto == null || salida == null) { Fail("HidingSpot_World_forest01 / Escondite_C2_Punto / Escondite_C2_Salida"); return; }
            Undo.RegisterFullObjectHierarchyUndo(hs, "hide");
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

            // Panel invisible en la cara frontal del refrigerador para el rayo de [E]
            BoxCollider bc = hs.GetComponent<BoxCollider>(); if (bc == null) bc = hs.AddComponent<BoxCollider>();
            bc.enabled = true; bc.isTrigger = false;
            bc.center = new Vector3(0f, 0.89f, 0.65f);
            bc.size = new Vector3(0.8f, 1.96f, 0.05f);
            Renderer own = hs.GetComponent<Renderer>(); if (own != null) own.enabled = false;
            Component spot = hs.GetComponent("HidingSpot");
            if (spot != null && hide != null && exit != null)
            {
                SerializedObject so = new SerializedObject(spot);
                so.FindProperty("hidePoint").objectReferenceValue = hide;
                so.FindProperty("exitPoint").objectReferenceValue = exit;
                so.ApplyModifiedProperties();
            }
            Ok("Escondite en el refrigerador " + hs.transform.position.ToString("F2"));
        }

        private static void SetupObjectives()
        {
            GameObject go = Find("ProgressionDirector_World");
            Component pd = go != null ? go.GetComponent("ProgressionDirector") : null;
            if (pd == null) { Fail("ProgressionDirector_World"); return; }
            SerializedObject so = new SerializedObject(pd);
            SerializedProperty steps = so.FindProperty("steps");
            int at = Index(steps, "open_second_door");
            if (at < 0) { Fail("paso open_second_door"); return; }
            // Limpia pasos de una versión anterior de esta herramienta
            foreach (string oldId in new[] { "find_fuse_1", "find_third_key" })
            {
                int i = Index(steps, oldId);
                if (i >= 0) steps.DeleteArrayElementAtIndex(i);
            }
            at = Index(steps, "open_second_door");
            at = AddStep(steps, at, "search_second_cabin", "Registra la segunda cabana: busca un fusible y la llave de la tercera cabana.",
                new[] { (0, "fuse.world.lab01"), (0, "key.world.cabin03") });
            AddStep(steps, at, "open_third_door", "Abre la puerta de la tercera cabana.", new[] { (4, "door.world.cabin03") });
            so.ApplyModifiedProperties();
            Ok("Objetivos de C2 agregados después de open_second_door");
        }

        private static int Index(SerializedProperty steps, string id)
        {
            for (int i = 0; i < steps.arraySize; i++)
                if (steps.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id) return i;
            return -1;
        }

        private static int AddStep(SerializedProperty steps, int after, string id, string objective, (int kind, string id)[] reqs)
        {
            int existing = Index(steps, id);
            if (existing >= 0) return existing;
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

        // ------------------------------------------------------------------ utilidades

        private static void FixMaterials()
        {
            MakeMaterial(M + "Materials/Notas/nota2.mat", M + "Textures/Notas/nota2 (2).png");
            MakeMaterial(M + "Materials/Notas/nota9_Sangre_FBX.mat", M + "Textures/Notas/nota9.png");
        }

        private static Material MakeMaterial(string matPath, string texPath)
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

        private static void SetupPickup(GameObject root, string modelPath, string childName, Vector3 pad)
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

        private static void SetupDoc(GameObject root, string modelPath, Material mat, string spritePath,
            string id, string title, string text, string prompt)
        {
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
            child.localScale = Vector3.one * 30f;
            foreach (Transform t in child.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            if (mat != null) foreach (Renderer r in child.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
            Renderer own = root.GetComponent<Renderer>(); if (own != null) own.enabled = false;
            FitCollider(root, new Vector3(0.02f, 0.02f, 0.04f), new Vector3(0.1f, 0.1f, 0.05f));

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

        private static Sprite LoadSprite(string path)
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

        /// Clava la nota en el tronco del árbol del terreno más cercano a 'near', del lado del sendero C1→C2.
        private static void PinOnTree(GameObject note, Vector3 near)
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) { Fail("Terrain"); return; }
            TerrainData td = terrain.terrainData;
            int best = -1; float bestD = float.MaxValue; Vector3 tree = Vector3.zero;
            for (int i = 0; i < td.treeInstanceCount; i++)
            {
                Vector3 w = terrain.transform.position + Vector3.Scale(td.GetTreeInstance(i).position, td.size);
                float d = new Vector2(w.x - near.x, w.z - near.z).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; tree = w; }
            }
            if (best < 0) { Fail("árboles del terreno"); return; }

            GameObject c1 = Find("Cabana_1"), c2 = Find("Cabana_2");
            Vector3 a = c1 != null ? c1.transform.position : near, b = c2 != null ? c2.transform.position : near;
            Vector3 ab = b - a; ab.y = 0;
            float t = Mathf.Clamp01(Vector3.Dot(tree - a, ab) / Mathf.Max(0.01f, ab.sqrMagnitude));
            Vector3 dir = a + ab * t - tree; dir.y = 0;
            if (dir.sqrMagnitude < 0.01f) { dir = near - tree; dir.y = 0; }
            dir.Normalize();

            // Árbol temporal con colisiones de malla para encontrar la corteza
            TreeInstance ti = td.GetTreeInstance(best);
            GameObject proto = td.treePrototypes[ti.prototypeIndex].prefab;
            GameObject temp = (GameObject)Object.Instantiate(proto);
            temp.hideFlags = HideFlags.HideAndDontSave;
            temp.transform.SetPositionAndRotation(tree, Quaternion.Euler(0f, ti.rotation * Mathf.Rad2Deg, 0f));
            temp.transform.localScale = new Vector3(ti.widthScale, ti.heightScale, ti.widthScale);
            foreach (MeshFilter f in temp.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh != null) f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            Physics.SyncTransforms();

            float ground = terrain.SampleHeight(tree + dir * 0.5f) + terrain.transform.position.y;
            Vector3 origin = new Vector3(tree.x, ground + 1.6f, tree.z) + dir * 4f;
            bool ok = false; RaycastHit hit = default;
            foreach (MeshCollider col in temp.GetComponentsInChildren<MeshCollider>(true))
                if (col.Raycast(new Ray(origin, -dir), out RaycastHit h, 4f) && (!ok || h.distance < hit.distance)) { hit = h; ok = true; }
            Object.DestroyImmediate(temp);

            Vector3 pos = ok ? hit.point + dir * 0.03f : new Vector3(tree.x, ground + 1.6f, tree.z) + dir * 0.35f;
            Undo.RecordObject(note.transform, "pin");
            note.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-dir, Vector3.up));
            Ok("Nota del bosque en el árbol #" + best + " " + pos.ToString("F2") + (ok ? "" : " (radio estimado)"));
        }

        private static void LayFlat(GameObject root, Vector3 surface, float yaw)
        {
            root.transform.SetPositionAndRotation(surface, Quaternion.Euler(90f, yaw, 0f));
            Lift(root, surface.y);
        }

        private static bool Surface(Transform interior, string objName, out Vector3 point)
        {
            point = Vector3.zero;
            Transform t = Deep(interior, objName);
            MeshFilter mf = t != null ? t.GetComponent<MeshFilter>() : null;
            Renderer r = t != null ? t.GetComponent<Renderer>() : null;
            if (mf == null || mf.sharedMesh == null || r == null) { Fail("superficie " + objName); return false; }
            MeshCollider mc = t.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            Physics.SyncTransforms();
            Bounds b = r.bounds;
            bool ok = mc.Raycast(new Ray(new Vector3(b.center.x, b.max.y + 1f, b.center.z), Vector3.down), out RaycastHit hit, 5f);
            Object.DestroyImmediate(mc);
            point = ok ? hit.point : new Vector3(b.center.x, b.max.y, b.center.z);
            return true;
        }

        /// Punto sobre la cara superior de una pieza, en una fracción de su caja local (rayo contra su propia malla).
        private static bool SurfaceLocal(Transform interior, string objName, float fx, float fz, out Vector3 point)
        {
            point = Vector3.zero;
            Transform t = Deep(interior, objName);
            MeshFilter mf = t != null ? t.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null) { Fail("superficie " + objName); return false; }
            Bounds b = mf.sharedMesh.bounds;
            Vector3 local = new Vector3(Mathf.Lerp(b.min.x, b.max.x, fx), b.max.y + 0.3f, Mathf.Lerp(b.min.z, b.max.z, fz));
            MeshCollider mc = t.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            Physics.SyncTransforms();
            bool ok = mc.Raycast(new Ray(t.TransformPoint(local), Vector3.down), out RaycastHit hit, b.size.y + 1f);
            Object.DestroyImmediate(mc);
            point = ok ? hit.point : t.TransformPoint(new Vector3(local.x, b.max.y, local.z));
            if (!ok) Fail("el rayo no tocó " + objName);
            return true;
        }

        /// Punto en el piso junto a una pieza: prueba +offset y -offset (local) y usa el lado más cercano al centro de la cabaña.
        private static bool FloorBeside(GameObject cab, Transform interior, string objName, Vector3 localOffset, out Vector3 point)
        {
            point = Vector3.zero;
            Transform t = Deep(interior, objName);
            Transform pisos = Deep(cab.transform, "COL_Pisos");
            MeshCollider floor = pisos != null ? pisos.GetComponent<MeshCollider>() : null;
            MeshFilter mf = t != null ? t.GetComponent<MeshFilter>() : null;
            if (mf == null || floor == null) { Fail("piso junto a " + objName); return false; }
            Vector3 c = mf.sharedMesh.bounds.center;
            Vector3 a = t.TransformPoint(c + localOffset), b2 = t.TransformPoint(c - localOffset);
            Vector3 center = cab.transform.position;
            Vector3 pick = (new Vector2(a.x - center.x, a.z - center.z).sqrMagnitude < new Vector2(b2.x - center.x, b2.z - center.z).sqrMagnitude) ? a : b2;
            Physics.SyncTransforms();
            bool ok = floor.Raycast(new Ray(new Vector3(pick.x, t.position.y + 1.5f, pick.z), Vector3.down), out RaycastHit hit, 3f);
            point = ok ? hit.point : new Vector3(pick.x, t.position.y, pick.z);
            if (!ok) Fail("el rayo no tocó el piso junto a " + objName);
            return true;
        }

        private static void SnapToTerrain(GameObject go)
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) return;
            Vector3 p = go.transform.position;
            p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
            go.transform.position = p;
        }

        private static void Lift(GameObject root, float surfaceY)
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

        private static void FitCollider(GameObject root, Vector3 pad, Vector3 min)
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

        private static GameObject Clone(GameObject src, string name)
        {
            GameObject c = Object.Instantiate(src, src.transform.parent);
            c.name = name;
            Undo.RegisterCreatedObjectUndo(c, "clone");
            return c;
        }

        private static void SetStr(GameObject go, string comp, string prop, string value)
        {
            Component c = go.GetComponent(comp);
            if (c == null) { Fail(comp + " en " + go.name); return; }
            SerializedObject so = new SerializedObject(c);
            SerializedProperty p = so.FindProperty(prop);
            if (p == null) { Fail(comp + "." + prop); return; }
            p.stringValue = value;
            so.ApplyModifiedProperties();
        }

        private static bool IsUnder(Transform t, string ancestorName)
        {
            for (Transform p = t; p != null; p = p.parent) if (p.name.StartsWith(ancestorName)) return true;
            return false;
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
            if (t == null) return null;
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                Transform r = Deep(c, name);
                if (r != null) return r;
            }
            return null;
        }

        private static void Ok(string s) => log.AppendLine("  OK  " + s);
        private static void Fail(string s) { log.AppendLine("  !!  FALTA: " + s); Debug.LogWarning("[Cabaña 2] Falta: " + s); }
    }
}
#endif
