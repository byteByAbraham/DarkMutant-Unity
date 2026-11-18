using UnityEngine;

namespace DarkMutant
{
    /// Entorno: filtro de sangre a pantalla completa durante el jumpscare de captura.
    /// Aparece de golpe cuando la criatura atrapa al jugador y se desvanece al mostrarse la pantalla de captura
    /// o al reintentar. No modifica CreatureAI ni CreatureCaptureJumpscare: solo lee su estado.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class FiltroSangre : MonoBehaviour
    {
        [SerializeField] private CreatureAI criatura;
        [SerializeField] private RectTransform salpicadura;
        [SerializeField, Range(0f, 1f)] private float opacidadMaxima = 0.9f;
        [SerializeField, Min(0.01f)] private float entrada = 0.08f;
        [SerializeField, Min(0.05f)] private float salida = 1.2f;
        [Tooltip("Escala inicial de la salpicadura (se reduce a 1 al aparecer).")]
        [SerializeField, Min(1f)] private float golpe = 1.25f;

        private static float forzadoHasta = -1f;

        // El proyecto entra a Play sin recargar el dominio: los estáticos sobreviven entre partidas
        // y Time.unscaledTime vuelve a 0, así que hay que reiniciar el valor al empezar.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reiniciar() => forzadoHasta = -1f;

        /// Muestra la sangre durante unos segundos aunque no sea una captura (sustos que no matan).
        public static void Mostrar(float segundos) => forzadoHasta = Mathf.Max(forzadoHasta, Time.unscaledTime + segundos);

        private CanvasGroup grupo;
        private bool mostrando;
        private float tiempoMostrado;

        private void Awake()
        {
            forzadoHasta = -1f; // cada carga de escena empieza sin sangre
            grupo = GetComponent<CanvasGroup>();
            grupo.alpha = 0f;
            grupo.interactable = false;
            grupo.blocksRaycasts = false;
        }

        private void Update()
        {
            if (criatura == null) criatura = FindAnyObjectByType<CreatureAI>();
            bool atrapado = (criatura != null && criatura.State == CreatureState.Captured
                && GameStateManager.Instance != null && GameStateManager.Instance.State == GameState.Playing)
                || Time.unscaledTime < forzadoHasta;

            if (atrapado && !mostrando) { mostrando = true; tiempoMostrado = 0f; }
            if (!atrapado) mostrando = false;

            float dt = Time.unscaledDeltaTime;
            if (mostrando)
            {
                tiempoMostrado += dt;
                grupo.alpha = Mathf.MoveTowards(grupo.alpha, opacidadMaxima, dt / entrada);
                if (salpicadura != null)
                {
                    float k = Mathf.Clamp01(tiempoMostrado / 0.35f);
                    salpicadura.localScale = Vector3.one * Mathf.Lerp(golpe, 1f, 1f - (1f - k) * (1f - k));
                }
            }
            else if (grupo.alpha > 0f)
            {
                grupo.alpha = Mathf.MoveTowards(grupo.alpha, 0f, dt / salida);
            }
        }
    }
}
