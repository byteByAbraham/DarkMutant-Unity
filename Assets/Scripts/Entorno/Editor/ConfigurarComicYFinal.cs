#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using UnityEngine.Video;

namespace DarkMutant.EntornoEditor
{
    /// Configura: intro tipo cómic (MainMenu), susto de la fogata, final del laboratorio,
    /// texto de ayuda de los diálogos y césped del terreno (Mundo). Se puede volver a ejecutar.
    public static class ConfigurarComicYFinal
    {
        private const string Paginas = "Assets/Art/UI/IntroComic/";
        private const string SonidoPagina = "Assets/Audio/SFX/UI/Pagina_Comic.wav";
        private const string TexturaCesped = "Assets/Art/Environment/Textures/Vegetacion/Cesped_Detalle.png";
        private const string FuenteUI = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string FuenteTitulo = "Assets/TextMesh Pro/Fonts/Amarante-Regular SDF.asset";
        private static StringBuilder log;

        // ------------------------------------------------------------------ intro tipo cómic

        [MenuItem("Dark Mutant/Entorno/Configurar intro tipo cómic (escena MainMenu)")]
        public static void ConfigurarIntro()
        {
            log = new StringBuilder("[Intro cómic]\n");
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.name != "MainMenu") { EditorUtility.DisplayDialog("Intro cómic", "Abre la escena MainMenu primero.", "OK"); return; }

            List<Sprite> sprites = new List<Sprite>();
            foreach (string ruta in Directory.GetFiles(Paginas, "Pagina_*.png").OrderBy(f => f))
            {
                string r = ruta.Replace('\\', '/');
                TextureImporter ti = AssetImporter.GetAtPath(r) as TextureImporter;
                if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.maxTextureSize != 2048 || ti.mipmapEnabled))
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.mipmapEnabled = false;
                    ti.maxTextureSize = 2048;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    ti.SaveAndReimport();
                }
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(r);
                if (sp != null) sprites.Add(sp);
            }
            if (sprites.Count == 0) { Fail("no hay páginas en " + Paginas); Escribir("ConfigurarIntroComic"); return; }
            Ok(sprites.Count + " páginas");

            int g = Undo.GetCurrentGroup();
            GameObject viejo = Buscar("IntroComicOverlay");
            if (viejo != null) Undo.DestroyObjectImmediate(viejo);

            TMP_FontAsset fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FuenteUI);
            GameObject raiz = new GameObject("IntroComicOverlay", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(raiz, "intro");
            raiz.layer = LayerMask.NameToLayer("UI");
            Canvas canvas = raiz.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1500;
            CanvasScaler sc = raiz.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // la página siempre cabe completa
            raiz.AddComponent<GraphicRaycaster>();
            CanvasGroup grupo = raiz.AddComponent<CanvasGroup>();

            Image fondo = Img("Fondo", raiz.transform, new Color(0.02f, 0.02f, 0.025f, 1f), true);
            Estirar(fondo.rectTransform);

            // Página (16:9 como el storyboard) con el lomo a la izquierda
            Vector2 tam = new Vector2(1640, 923);
            Image pFondo = Img("Pagina_Siguiente", raiz.transform, Color.white, false);
            Centrar(pFondo.rectTransform, tam, new Vector2(0.5f, 0.5f), Vector2.zero);
            pFondo.preserveAspect = true;
            Image sombra = Img("Sombra_Giro", raiz.transform, new Color(0, 0, 0, 0), false);
            Centrar(sombra.rectTransform, tam, new Vector2(0.5f, 0.5f), Vector2.zero);
            Image pFrente = Img("Pagina_Actual", raiz.transform, Color.white, false);
            Centrar(pFrente.rectTransform, tam, new Vector2(0f, 0.5f), new Vector2(-tam.x / 2f, 0f));
            pFrente.preserveAspect = true;
            pFrente.sprite = sprites[0];
            Image lomo = Img("Lomo", raiz.transform, new Color(0, 0, 0, 0.55f), false);
            Centrar(lomo.rectTransform, new Vector2(10, tam.y), new Vector2(0.5f, 0.5f), new Vector2(-tam.x / 2f, 0f));

            // Clic en cualquier parte = siguiente página
            Image zona = Img("Zona_Clic", raiz.transform, new Color(0, 0, 0, 0), true);
            Estirar(zona.rectTransform);
            Button siguiente = zona.gameObject.AddComponent<Button>();
            siguiente.transition = Selectable.Transition.None;
            Navigation nav = siguiente.navigation; nav.mode = Navigation.Mode.None; siguiente.navigation = nav;

            TMP_Text contador = Texto("Contador", raiz.transform, fuente, 22, new Color(0.78f, 0.84f, 0.87f), TextAlignmentOptions.Center);
            Anclar(contador.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(300, 34));
            contador.text = "1 / " + sprites.Count;
            TMP_Text indic = Texto("Indicacion", raiz.transform, fuente, 18, new Color(0.72f, 0.78f, 0.82f, 0.85f), TextAlignmentOptions.Center);
            Anclar(indic.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 4), new Vector2(900, 28));
            indic.text = "Clic para pasar la página";

            // Botón Omitir (arriba a la derecha)
            Image ob = Img("Boton_Omitir", raiz.transform, new Color(0.015f, 0.045f, 0.065f, 0.85f), true);
            Anclar(ob.rectTransform, new Vector2(1f, 1f), new Vector2(-40, -34), new Vector2(190, 50));
            ob.rectTransform.pivot = new Vector2(1f, 1f);
            Outline borde = ob.gameObject.AddComponent<Outline>();
            borde.effectColor = new Color(0.149f, 0.588f, 1f, 0.8f); borde.effectDistance = new Vector2(1, -1);
            Button omitir = ob.gameObject.AddComponent<Button>();
            ColorBlock cb = omitir.colors;
            cb.normalColor = Color.white; cb.highlightedColor = new Color(0.55f, 0.8f, 1f); cb.pressedColor = new Color(0.4f, 0.7f, 1f); cb.selectedColor = Color.white;
            omitir.colors = cb;
            TMP_Text ot = Texto("Texto", ob.transform, fuente, 22, new Color(0.9f, 0.93f, 0.95f), TextAlignmentOptions.Center);
            Estirar(ot.rectTransform);
            ot.text = "OMITIR  ›";
            TMP_Text ayudaEsc = Texto("Ayuda_Esc", raiz.transform, fuente, 14, new Color(0.72f, 0.78f, 0.82f, 0.7f), TextAlignmentOptions.Right);
            Anclar(ayudaEsc.rectTransform, new Vector2(1f, 1f), new Vector2(-40, -90), new Vector2(300, 22));
            ayudaEsc.rectTransform.pivot = new Vector2(1f, 1f);
            ayudaEsc.text = "o pulsa Esc";

            AudioSource src = raiz.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0f;
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(SonidoPagina);
            if (clip == null) Fail(SonidoPagina);

            IntroComic comic = raiz.AddComponent<IntroComic>();
            SerializedObject so = new SerializedObject(comic);
            SerializedProperty arr = so.FindProperty("paginas");
            arr.arraySize = sprites.Count;
            for (int i = 0; i < sprites.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            so.FindProperty("grupo").objectReferenceValue = grupo;
            so.FindProperty("paginaFrente").objectReferenceValue = pFrente;
            so.FindProperty("paginaFondo").objectReferenceValue = pFondo;
            so.FindProperty("sombraGiro").objectReferenceValue = sombra;
            so.FindProperty("contador").objectReferenceValue = contador;
            so.FindProperty("indicacion").objectReferenceValue = indic;
            so.FindProperty("botonOmitir").objectReferenceValue = omitir;
            so.FindProperty("botonSiguiente").objectReferenceValue = siguiente;
            so.FindProperty("fuente").objectReferenceValue = src;
            so.FindProperty("sonidoPagina").objectReferenceValue = clip;
            so.ApplyModifiedProperties();
            raiz.SetActive(false);

            // El menú usa el cómic; el video queda desconectado (ya no entra en el juego final)
            MainMenuController menu = Object.FindAnyObjectByType<MainMenuController>(FindObjectsInactive.Include);
            if (menu != null)
            {
                SerializedObject sm = new SerializedObject(menu);
                sm.FindProperty("introComic").objectReferenceValue = comic;
                sm.ApplyModifiedProperties();
                Ok("MainMenuController usa el cómic");
            }
            else Fail("MainMenuController");
            IntroVideoPlayer video = Object.FindAnyObjectByType<IntroVideoPlayer>(FindObjectsInactive.Include);
            if (video != null)
            {
                SerializedObject sv = new SerializedObject(video);
                VideoPlayer vp = sv.FindProperty("player").objectReferenceValue as VideoPlayer;
                if (vp != null && vp.clip != null) { Undo.RecordObject(vp, "video"); vp.clip = null; Ok("video de intro desconectado"); }
            }

            Undo.CollapseUndoOperations(g);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Ok("escena MainMenu guardada");
            Escribir("ConfigurarIntroComic");
        }

        // ------------------------------------------------------------------ Mundo: sustos, final, diálogos

        [MenuItem("Dark Mutant/Entorno/Configurar susto de fogata, final y diálogos (escena Mundo)")]
        public static void ConfigurarMundo()
        {
            log = new StringBuilder("[Sustos y final]\n");
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.name != "Mundo") { EditorUtility.DisplayDialog("Mundo", "Abre la escena Mundo primero.", "OK"); return; }
            int g = Undo.GetCurrentGroup();

            GameObject jereth = Buscar("Jereth_World");
            CreatureAI ia = jereth != null ? jereth.GetComponent<CreatureAI>() : null;
            CreatureCaptureJumpscare captura = jereth != null ? jereth.GetComponent<CreatureCaptureJumpscare>() : null;
            if (ia == null || captura == null) { Fail("Jereth_World con CreatureAI y CreatureCaptureJumpscare"); Escribir("ConfigurarSustosFinal"); return; }

            // Susto reutilizable con la misma animación y sonido del jumpscare de captura
            JumpscareNoLetal susto = Asegurar<JumpscareNoLetal>(jereth);
            SerializedObject sc = new SerializedObject(captura);
            AnimationClip clip = sc.FindProperty("jumpscareClip").objectReferenceValue as AnimationClip;
            AudioClip grito = sc.FindProperty("jumpscareSound").objectReferenceValue as AudioClip;
            SerializedObject ss = new SerializedObject(susto);
            ss.FindProperty("animator").objectReferenceValue = jereth.GetComponentInChildren<Animator>(true);
            ss.FindProperty("clip").objectReferenceValue = clip;
            ss.FindProperty("sonido").objectReferenceValue = grito;
            ss.ApplyModifiedProperties();
            Ok("JumpscareNoLetal (clip " + (clip != null ? clip.name : "—") + ", sonido " + (grito != null ? grito.name : "—") + ")");

            // Fogata
            GameObject nino = Buscar("Nino_Fogata");
            if (nino != null)
            {
                GameObject s = Buscar("Susto_Fogata");
                if (s == null) { s = new GameObject("Susto_Fogata"); Undo.RegisterCreatedObjectUndo(s, "susto"); }
                s.transform.position = nino.transform.position;
                SustoFogata sf = Asegurar<SustoFogata>(s);
                SerializedObject so = new SerializedObject(sf);
                so.FindProperty("criatura").objectReferenceValue = ia;
                so.FindProperty("susto").objectReferenceValue = susto;
                so.FindProperty("puntoAparicion").objectReferenceValue = s.transform;
                so.FindProperty("ventaja").floatValue = 6f;
                so.FindProperty("graciaAntesDePerseguir").floatValue = 1.2f;
                // Ocultar lo mismo que oculta el evento del diálogo (el modelo del niño)
                EventoTrasDialogo ev = nino.GetComponentInChildren<EventoTrasDialogo>(true);
                SerializedProperty dst = so.FindProperty("ocultar");
                if (ev != null)
                {
                    SerializedProperty src = new SerializedObject(ev).FindProperty("ocultar");
                    dst.arraySize = src.arraySize;
                    for (int i = 0; i < src.arraySize; i++) dst.GetArrayElementAtIndex(i).objectReferenceValue = src.GetArrayElementAtIndex(i).objectReferenceValue;
                }
                so.ApplyModifiedProperties();
                Ok("Susto de la fogata: Jereth aparece al terminar el diálogo y persigue al jugador");
            }
            else Fail("Nino_Fogata");

            // Final: el VictoryTrigger original del compañero vuelve a mandar; al ganar se muestra "Continuará..."
            GameObject salida = Buscar("VictoryExit_World");
            if (salida != null)
            {
                VictoryTrigger vt = salida.GetComponent<VictoryTrigger>();
                if (vt != null && !vt.enabled) { Undo.RecordObject(vt, "vt"); vt.enabled = true; }
                // Quitar el final anterior (script ya borrado o todavía presente)
                foreach (MonoBehaviour mb in salida.GetComponents<MonoBehaviour>())
                    if (mb != null && mb.GetType().Name == "FinalLaboratorio") Undo.DestroyObjectImmediate(mb);
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(salida);
                Ok("Salida del laboratorio: VictoryTrigger original activo");
            }
            else Fail("VictoryExit_World");
            foreach (string n in new[] { "Final_Aparicion", "Final_EntradaCriatura" })
            {
                GameObject viejo2 = Buscar(n);
                if (viejo2 != null) { Undo.DestroyObjectImmediate(viejo2); Ok("borrado " + n); }
            }

            {
                GameObject viejo = Buscar("Final_Continuara");
                if (viejo != null) Undo.DestroyObjectImmediate(viejo);
                GameObject c = new GameObject("Final_Continuara", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(c, "continuara");
                c.layer = LayerMask.NameToLayer("UI");
                Canvas cv = c.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 5000;
                CanvasScaler cs = c.AddComponent<CanvasScaler>();
                cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                c.AddComponent<GraphicRaycaster>();
                CanvasGroup grp = c.AddComponent<CanvasGroup>(); grp.alpha = 0f; grp.blocksRaycasts = false; grp.interactable = false;
                Image negro = Img("Negro", c.transform, Color.black, true); Estirar(negro.rectTransform);
                TMP_FontAsset titulo = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FuenteTitulo);
                if (titulo == null) titulo = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FuenteUI);
                TMP_Text tx = Texto("Texto", c.transform, titulo, 110, new Color(0.91f, 0.88f, 0.8f), TextAlignmentOptions.Center);
                Estirar(tx.rectTransform);
                tx.text = "Continuará...";
                tx.characterSpacing = 6;
                PantallaContinuara pc = c.AddComponent<PantallaContinuara>();
                SerializedObject sp = new SerializedObject(pc);
                sp.FindProperty("pantalla").objectReferenceValue = grp;
                sp.FindProperty("texto").objectReferenceValue = tx;
                sp.ApplyModifiedProperties();
                Ok("Pantalla 'Continuará...' antes de la pantalla final (créditos / menú)");
            }

            // Diálogos: sin "[1-9] elegir respuesta" y con el nombre para la respuesta elegida
            SubtitulosDialogo sub = Object.FindAnyObjectByType<SubtitulosDialogo>(FindObjectsInactive.Include);
            if (sub != null)
            {
                Transform ind = Profundo(sub.transform, "Indicacion");
                TMP_Text ti = ind != null ? ind.GetComponent<TMP_Text>() : null;
                if (ti != null) { Undo.RecordObject(ti, "ind"); ti.text = "Clic o [E] para continuar     [Esc] salir"; }
                Transform hab = Profundo(sub.transform, "Hablante");
                SerializedObject sd = new SerializedObject(sub);
                sd.FindProperty("hablante").objectReferenceValue = hab != null ? hab.GetComponent<TMP_Text>() : null;
                sd.ApplyModifiedProperties();
                Ok("Diálogos: ayuda sin [1-9] y la respuesta elegida se muestra como subtítulo de Vadrik");
            }
            else Fail("SubtitulosDialogo");

            Undo.CollapseUndoOperations(g);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Ok("escena Mundo guardada");
            Escribir("ConfigurarSustosFinal");
        }


        // ------------------------------------------------------------------ césped

        [MenuItem("Dark Mutant/Entorno/Agregar césped al terreno (escena Mundo)")]
        public static void AgregarCesped()
        {
            log = new StringBuilder("[Césped]\n");
            Terrain t = Terrain.activeTerrain;
            if (t == null) { Fail("terreno"); Escribir("Cesped"); return; }
            TerrainData td = t.terrainData;
            TextureImporter ti = AssetImporter.GetAtPath(TexturaCesped) as TextureImporter;
            if (ti != null && (!ti.alphaIsTransparency || ti.wrapMode != TextureWrapMode.Clamp))
            {
                ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.SaveAndReimport();
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturaCesped);
            if (tex == null) { Fail(TexturaCesped); Escribir("Cesped"); return; }

            Undo.RegisterCompleteObjectUndo(td, "césped");
            if (td.detailResolution < 256) td.SetDetailResolution(512, 16);
            List<DetailPrototype> protos = td.detailPrototypes.ToList();
            int idx = protos.FindIndex(p => p.prototypeTexture == tex);
            if (idx < 0)
            {
                protos.Add(new DetailPrototype());
                idx = protos.Count - 1;
            }
            DetailPrototype dp = protos[idx];
            dp.usePrototypeMesh = false;
            dp.prototypeTexture = tex;
            dp.renderMode = DetailRenderMode.Grass;
            dp.healthyColor = new Color(0.38f, 0.48f, 0.3f);
            dp.dryColor = new Color(0.36f, 0.33f, 0.22f);
            dp.minWidth = 0.6f; dp.maxWidth = 1.1f;
            dp.minHeight = 0.35f; dp.maxHeight = 0.75f;
            dp.noiseSpread = 0.35f;
            dp.useDensityScaling = true;
            protos[idx] = dp;
            td.detailPrototypes = protos.ToArray();
            td.RefreshPrototypes();

            // Densidad: más en el bosque y los claros, nada en barro/roca, cabañas, fogata ni laboratorio
            int res = td.detailResolution;
            int[,] capa = new int[res, res];
            float[,,] alfa = td.GetAlphamaps(0, 0, td.alphamapWidth, td.alphamapHeight);
            int capas = td.alphamapLayers;
            int bosque = -1, claro = -1;
            for (int i = 0; i < td.terrainLayers.Length; i++)
            {
                if (td.terrainLayers[i] == null) continue;
                if (td.terrainLayers[i].name.Contains("Bosque")) bosque = i;
                if (td.terrainLayers[i].name.Contains("Claro")) claro = i;
            }
            Vector3 tp = t.transform.position, sz = td.size;
            var evitar = new List<(Vector2 c, float r)>
            {
                (new Vector2(85,160), 9f), (new Vector2(185,95), 9f), (new Vector2(225,225), 9f),
                (new Vector2(205,160), 5f), (new Vector2(340,165), 18f),
            };
            foreach (Transform tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
                if (tr.name.StartsWith("Escondite_") && tr.parent != null && tr.parent.name == "Escondites_Exteriores")
                    evitar.Add((new Vector2(tr.position.x, tr.position.z), 2.5f));
            int celdas = 0;
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                {
                    float wx = tp.x + (x + 0.5f) / res * sz.x, wz = tp.z + (y + 0.5f) / res * sz.z;
                    bool fuera = false;
                    foreach (var e in evitar) if ((new Vector2(wx, wz) - e.c).sqrMagnitude < e.r * e.r) { fuera = true; break; }
                    if (fuera) continue;
                    int ax = Mathf.Clamp(Mathf.FloorToInt((float)x / res * td.alphamapWidth), 0, td.alphamapWidth - 1);
                    int ay = Mathf.Clamp(Mathf.FloorToInt((float)y / res * td.alphamapHeight), 0, td.alphamapHeight - 1);
                    float peso = (bosque >= 0 && bosque < capas ? alfa[ay, ax, bosque] : 0.5f) + (claro >= 0 && claro < capas ? alfa[ay, ax, claro] * 0.8f : 0f);
                    if (peso < 0.35f) continue;
                    if (td.GetSteepness((x + 0.5f) / res, (y + 0.5f) / res) > 30f) continue;
                    float ruido = Mathf.PerlinNoise(wx * 0.06f, wz * 0.06f);
                    int d = Mathf.RoundToInt(Mathf.Lerp(0f, 4f, Mathf.Clamp01((ruido - 0.25f) / 0.6f)) * Mathf.Clamp01(peso));
                    if (d <= 0) continue;
                    capa[y, x] = d;
                    celdas++;
                }
            td.SetDetailLayer(0, 0, idx, capa);
            Undo.RecordObject(t, "terreno");
            t.detailObjectDistance = Mathf.Max(t.detailObjectDistance, 60f);
            t.detailObjectDensity = Mathf.Clamp(t.detailObjectDensity <= 0f ? 0.8f : t.detailObjectDensity, 0.6f, 1f);
            t.drawTreesAndFoliage = true;
            EditorUtility.SetDirty(td);
            EditorUtility.SetDirty(t);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(t.gameObject.scene);
            EditorSceneManager.SaveScene(t.gameObject.scene);
            Ok("césped en " + celdas + " celdas de " + (res * res) + " (prototipo " + idx + ", distancia " + t.detailObjectDistance + " m)");
            Escribir("Cesped");
        }

        // ------------------------------------------------------------------ pruebas en Play

        [MenuItem("Dark Mutant/Entorno/Probar: susto de la fogata (en Play)")]
        public static void ProbarFogata()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Entra a Play primero."); return; }
            SustoFogata s = Object.FindAnyObjectByType<SustoFogata>();
            PlayerRig rig = PlayerRig.Instance;
            if (s == null || rig == null) return;
            // En el juego la criatura ya despertó al tomar la llave de la cabaña 3
            GameProgress.SetFlag(GameProgress.PickupFlag("key.world.cabin03"));
            Vector3 p = s.transform.position + new Vector3(-4f, 0.3f, -4f);
            Vector3 d = s.transform.position - p;
            rig.Motor.TeleportTo(p, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            EditorApplication.delayCall += () => EditorApplication.delayCall += () => { if (Application.isPlaying && s != null) s.Probar(); };
        }

        [MenuItem("Dark Mutant/Entorno/Probar: final del laboratorio (en Play)")]
        public static void ProbarFinal()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Entra a Play primero."); return; }
            if (GameStateManager.Instance != null) GameStateManager.Instance.SetVictory();
        }

        // ------------------------------------------------------------------ utilidades

        private static T Asegurar<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            if (c == null) c = Undo.AddComponent<T>(go);
            return c;
        }

        private static Image Img(string n, Transform padre, Color c, bool raycast)
        {
            GameObject go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(padre, false);
            go.layer = padre.gameObject.layer;
            Image i = go.AddComponent<Image>();
            i.color = c; i.raycastTarget = raycast;
            return i;
        }

        private static TMP_Text Texto(string n, Transform padre, TMP_FontAsset f, float tam, Color c, TextAlignmentOptions al)
        {
            GameObject go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(padre, false);
            go.layer = padre.gameObject.layer;
            TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
            if (f != null) t.font = f;
            t.fontSize = tam; t.color = c; t.alignment = al; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        private static void Estirar(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

        private static void Centrar(RectTransform r, Vector2 tam, Vector2 pivote, Vector2 pos)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = pivote; r.sizeDelta = tam; r.anchoredPosition = pos;
        }

        private static void Anclar(RectTransform r, Vector2 ancla, Vector2 pos, Vector2 tam)
        {
            r.anchorMin = r.anchorMax = ancla; r.pivot = new Vector2(0.5f, ancla.y); r.anchoredPosition = pos; r.sizeDelta = tam;
        }

        private static GameObject Buscar(string n)
        {
            foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                Transform t = Profundo(root.transform, n);
                if (t != null) return t.gameObject;
            }
            return null;
        }

        private static Transform Profundo(Transform t, string n)
        {
            if (t.name == n) return t;
            foreach (Transform c in t) { Transform r = Profundo(c, n); if (r != null) return r; }
            return null;
        }

        private static void Ok(string s) => log.AppendLine("  ok  " + s);
        private static void Fail(string s) => log.AppendLine("  !!  " + s);

        private static void Escribir(string nombre)
        {
            Debug.Log(log.ToString());
            try { File.WriteAllText("Logs/" + nombre + ".txt", log.ToString()); } catch { }
        }
    }
}
#endif
