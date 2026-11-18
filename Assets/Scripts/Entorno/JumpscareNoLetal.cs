using System.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace DarkMutant
{
    /// Susto de Jereth que NO termina la partida (fogata y final del laboratorio).
    /// Primer plano que sigue la cara de Jereth (mismo encuadre que el jumpscare de captura) con su
    /// animación y grito, y le añade un "screamer": destello rojo, zoom de golpe, distorsión de lente,
    /// aberración cromática, grano y viñeta roja. Opcionalmente, sangre en pantalla al terminar.
    [DisallowMultipleComponent]
    public sealed class JumpscareNoLetal : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private AnimationClip clip;
        [SerializeField] private AudioClip sonido;
        [SerializeField, Range(0f, 1f)] private float volumen = 1f;
        [SerializeField, Min(0.3f)] private float distanciaCamara = 0.7f;
        [SerializeField, Range(35f, 100f)] private float campoVisual = 48f;

        [Header("Screamer")]
        [Tooltip("Luz extra sobre la cara durante el susto (la del jumpscare de captura es muy tenue).")]
        [SerializeField, Min(0f)] private float intensidadLuzCara = 2.2f;
        [SerializeField] private Color luz = new Color(0.85f, 0.9f, 1f);
        [SerializeField, Range(0f, 1f)] private float destello = 0.55f;
        [SerializeField, Range(0f, 1f)] private float distorsion = 0.55f;

        [Tooltip("El susto dura al menos esto (la animación se ralentiza un poco para llenarlo).")]
        [SerializeField, Min(0.5f)] private float duracionMinima = 1.9f;

        // Estado del primer plano: la cámara se coloca en LateUpdate, después de la animación
        private Camera camSusto;
        private Light luzSusto;
        private Transform cabeza;
        private Vector3 frente;
        private float tSusto;
        public bool Activo { get; private set; }

        public void Configurar(Animator a, AnimationClip c, AudioClip s)
        {
            animator = a; clip = c; sonido = s;
        }

        /// Reproduce el susto. Al terminar devuelve la cámara al jugador; el control solo si
        /// <paramref name="devolverControl"/> es verdadero (el final lo mantiene bloqueado).
        public IEnumerator Reproducir(float duracion, bool sangre, bool devolverControl = true)
        {
            PlayerRig rig = PlayerRig.Instance;
            if (rig == null || rig.Motor == null) yield break;
            Camera camJugador = rig.Motor.GetComponentInChildren<Camera>(true);
            if (camJugador == null) camJugador = Camera.main;
            if (camJugador == null) yield break;

            Activo = true;
            PlayerCameraEffects efectos = camJugador.GetComponent<PlayerCameraEffects>();
            bool efectosAntes = efectos != null && efectos.enabled;
            if (rig.Input != null) rig.Input.enabled = false;
            rig.Motor.enabled = false;

            Pantalla fx = Pantalla.Crear(camJugador, destello, distorsion);
            yield return Primerplano(camJugador, Mathf.Max(duracion, duracionMinima), fx);
            fx.Destruir();
            if (sangre) FiltroSangre.Mostrar(Mathf.Max(1.5f, duracion));

            // La fogata devuelve el control; el final lo mantiene bloqueado
            if (devolverControl)
            {
                rig.Motor.enabled = true;
                if (rig.Input != null) rig.Input.enabled = true;
                if (efectos != null) efectos.enabled = efectosAntes;
            }
            Activo = false;
        }

        // Zoom de golpe al inicio (75° → base), con un pequeño temblor de enfoque
        private static float Zoom(float baseFov, float t)
        {
            float golpe = Mathf.Clamp01(t / 0.14f);
            float fov = Mathf.Lerp(baseFov + 27f, baseFov - 4f, golpe * golpe);
            if (t > 0.14f) fov = Mathf.Lerp(baseFov - 4f, baseFov, Mathf.Clamp01((t - 0.14f) / 0.5f));
            return fov + Mathf.Sin(t * 47f) * 0.9f;
        }

        private Light CrearLuz(Transform padre)
        {
            if (intensidadLuzCara <= 0f) return null;
            Light l = new GameObject("Luz_Screamer").AddComponent<Light>();
            l.transform.SetParent(padre, false);
            l.transform.localPosition = new Vector3(-0.15f, 0.25f, -0.05f);
            l.type = LightType.Spot; l.spotAngle = 65f; l.innerSpotAngle = 35f;
            l.range = 3.5f; l.intensity = intensidadLuzCara; l.color = luz;
            return l;
        }

        // Cámara temporal que sigue la cara de Jereth (mismo encuadre que el jumpscare de captura)
        private IEnumerator Primerplano(Camera camJugador, float duracion, Pantalla fx)
        {
            if (animator == null) yield break;
            cabeza = BuscarCabeza();
            bool raiz = animator.applyRootMotion;
            AnimatorCullingMode culling = animator.cullingMode;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            GameObject go = new GameObject("Jereth_SustoCamara_Temporal");
            Camera cam = go.AddComponent<Camera>();
            cam.CopyFrom(camJugador);
            if (camJugador.TryGetComponent(out UniversalAdditionalCameraData origen))
            {
                UniversalAdditionalCameraData d = go.AddComponent<UniversalAdditionalCameraData>();
                d.renderPostProcessing = true;
                d.volumeLayerMask = origen.volumeLayerMask;
                d.volumeTrigger = origen.volumeTrigger != null ? origen.volumeTrigger : camJugador.transform;
                d.antialiasing = origen.antialiasing;
            }
            cam.nearClipPlane = 0.03f;
            cam.depth = camJugador.depth + 1f;
            camJugador.enabled = false;
            Light l = CrearLuz(go.transform);

            PlayableGraph grafo = default;
            if (clip != null)
            {
                grafo = PlayableGraph.Create("JerethSustoNoLetal");
                grafo.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                AnimationPlayableOutput salida = AnimationPlayableOutput.Create(grafo, "Jereth", animator);
                AnimationClipPlayable p = AnimationClipPlayable.Create(grafo, clip);
                if (clip.length > 0.05f) p.SetSpeed(Mathf.Clamp(clip.length / duracion, 0.55f, 1f));
                salida.SetSourcePlayable(p);
                grafo.Play();
                grafo.Evaluate(0f);
            }
            if (sonido != null) AudioSource.PlayClipAtPoint(sonido, camJugador.transform.position, volumen);

            frente = Vector3.ProjectOnPlane(animator.transform.forward, Vector3.up).normalized;
            if (frente.sqrMagnitude < 0.01f) frente = transform.forward;
            camSusto = cam; luzSusto = l; tSusto = 0f;
            Colocar();
            while (tSusto < duracion)
            {
                tSusto += Time.deltaTime;
                fx.Actualizar(tSusto, duracion);
                yield return null;
            }
            camSusto = null; luzSusto = null;

            if (grafo.IsValid()) grafo.Destroy();
            animator.applyRootMotion = raiz;
            animator.cullingMode = culling;
            if (animator.isActiveAndEnabled) animator.Rebind();
            Destroy(go);
            camJugador.enabled = true;
        }

        private void LateUpdate()
        {
            if (camSusto != null) Colocar();
        }

        private void Colocar()
        {
            Vector3 foco = cabeza != null ? cabeza.position : animator.transform.position + Vector3.up * 1.5f;
            Vector3 pos = foco + frente * distanciaCamara + Vector3.up * 0.05f;
            Vector3 mira = foco - pos;
            if (mira.sqrMagnitude < 0.0001f) mira = -frente;
            camSusto.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(mira, Vector3.up));
            camSusto.fieldOfView = Zoom(campoVisual, tSusto);
            if (luzSusto != null) luzSusto.transform.rotation = camSusto.transform.rotation;
        }

        private Transform BuscarCabeza()
        {
            if (animator.isHuman)
            {
                Transform h = animator.GetBoneTransform(HumanBodyBones.Head);
                if (h != null) return h;
            }
            foreach (Transform b in animator.GetComponentsInChildren<Transform>(true))
            {
                string n = b.name;
                int i = n.LastIndexOf(':');
                if (i >= 0) n = n.Substring(i + 1);
                if (string.Equals(n, "Head", System.StringComparison.OrdinalIgnoreCase)) return b;
            }
            return null;
        }

        /// Efectos de pantalla del screamer (volumen de posprocesado temporal + destello rojo).
        private sealed class Pantalla
        {
            private GameObject volumenGo, canvasGo;
            private Volume volumen;
            private LensDistortion lente;
            private ChromaticAberration croma;
            private Vignette vineta;
            private FilmGrain grano;
            private Image flash;
            private float destello, distorsion;

            public static Pantalla Crear(Camera cam, float destello, float distorsion)
            {
                Pantalla p = new Pantalla { destello = destello, distorsion = distorsion };
                int capa = 0;
                if (cam != null && cam.TryGetComponent(out UniversalAdditionalCameraData d))
                {
                    int mask = d.volumeLayerMask.value;
                    for (int i = 0; i < 32; i++) if ((mask & (1 << i)) != 0) { capa = i; break; }
                }
                p.volumenGo = new GameObject("Screamer_Volumen_Temporal") { layer = capa };
                p.volumen = p.volumenGo.AddComponent<Volume>();
                p.volumen.isGlobal = true;
                p.volumen.priority = 1000f;
                p.volumen.weight = 0f;
                VolumeProfile perfil = ScriptableObject.CreateInstance<VolumeProfile>();
                p.volumen.profile = perfil;
                p.lente = perfil.Add<LensDistortion>(true);
                p.croma = perfil.Add<ChromaticAberration>(true);
                p.vineta = perfil.Add<Vignette>(true);
                p.vineta.color.Override(new Color(0.35f, 0f, 0f));
                p.vineta.smoothness.Override(0.6f);
                p.grano = perfil.Add<FilmGrain>(true);
                p.grano.type.Override(FilmGrainLookup.Medium4);

                p.canvasGo = new GameObject("Screamer_Destello_Temporal");
                Canvas c = p.canvasGo.AddComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.sortingOrder = 940; // debajo del "Continuará..." (950)
                GameObject img = new GameObject("Destello");
                img.transform.SetParent(p.canvasGo.transform, false);
                p.flash = img.AddComponent<Image>();
                p.flash.raycastTarget = false;
                RectTransform r = p.flash.rectTransform;
                r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
                r.offsetMin = r.offsetMax = Vector2.zero;
                p.flash.color = new Color(0.55f, 0f, 0f, 0f);
                return p;
            }

            public void Actualizar(float t, float duracion)
            {
                if (volumen == null) return;
                // Golpe inmediato, se mantiene y se apaga al final
                float subida = Mathf.Clamp01(t / 0.06f);
                float bajada = 1f - Mathf.Clamp01((t - (duracion - 0.4f)) / 0.4f);
                float env = subida * Mathf.Max(0.25f, bajada);
                float pulso = 0.5f + 0.5f * Mathf.Sin(t * 31f) * Mathf.Sin(t * 13f);
                volumen.weight = env;
                lente.intensity.Override(-distorsion * (0.65f + 0.35f * pulso));
                lente.scale.Override(1f - 0.12f * env);
                croma.intensity.Override(0.6f + 0.4f * pulso);
                vineta.intensity.Override(0.28f + 0.1f * pulso);
                grano.intensity.Override(0.85f);

                // Destello rojo fuerte al inicio y parpadeos cortos después
                float a = destello * Mathf.Clamp01(1f - t / 0.16f);
                if (t > 0.3f && Random.value < 0.03f) a = Mathf.Max(a, destello * 0.22f);
                flash.color = new Color(0.55f, 0f, 0f, a * Mathf.Max(0.3f, bajada));
            }

            public void Destruir()
            {
                if (volumen != null && volumen.profile != null) Object.Destroy(volumen.profile);
                if (volumenGo != null) Object.Destroy(volumenGo);
                if (canvasGo != null) Object.Destroy(canvasGo);
            }
        }
    }
}
