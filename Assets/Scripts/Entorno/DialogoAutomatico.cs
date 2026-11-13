using UnityEngine;

namespace DarkMutant
{
    /// Entorno: hace obligatoria una conversación.
    /// - Mientras no exista la bandera requerida (por ejemplo, terminar la cabaña 3), oculta al personaje.
    /// - Cuando existe, el personaje aparece y la conversación se abre sola al acercarse el jugador.
    /// Se coloca en el mismo objeto que ConversationInteractable (Nino_Fogata).
    [DisallowMultipleComponent]
    public sealed class DialogoAutomatico : MonoBehaviour
    {
        [SerializeField] private ConversationInteractable conversacion;
        [Tooltip("Bandera que habilita la conversación. Vacía = siempre disponible.")]
        [SerializeField] private string banderaRequerida = "";
        [SerializeField, Min(1f)] private float radio = 5f;
        [Tooltip("Si el jugador cierra la conversación sin terminarla, se vuelve a abrir tras este tiempo o al volver a entrar.")]
        [SerializeField, Min(1f)] private float esperaReintento = 8f;

        [Header("Ocultar hasta que esté disponible")]
        [SerializeField] private GameObject[] ocultarHastaDisponible = new GameObject[0];
        [SerializeField] private Collider[] collidersHastaDisponible = new Collider[0];

        private int ultimoEstado = -1; // -1 = forzar, 0 = no disponible, 1 = disponible
        private bool esperandoSalida;
        private float siguienteIntento;
        private float siguienteRevision;

        private bool Disponible => string.IsNullOrWhiteSpace(banderaRequerida) || GameProgress.HasFlag(banderaRequerida);
        private bool Terminada => conversacion != null && GameProgress.HasFlag(conversacion.FinishedFlag);

        private void Awake()
        {
            if (conversacion == null) conversacion = GetComponent<ConversationInteractable>();
        }

        private void OnEnable() => GameProgress.Restored += AlRestaurar;
        private void OnDisable() => GameProgress.Restored -= AlRestaurar;

        private void AlRestaurar()
        {
            // EventoTrasDialogo vuelve a mostrar al personaje al restaurar: se reaplica en el siguiente Update.
            ultimoEstado = -1;
            esperandoSalida = false;
        }

        private void Update()
        {
            if (Time.unscaledTime < siguienteRevision) return;
            siguienteRevision = Time.unscaledTime + 0.2f;

            bool disponible = Disponible;
            int estado = disponible ? 1 : 0;
            if (estado != ultimoEstado)
            {
                // Al pasar a disponible se muestra (si no terminó); después, EventoTrasDialogo decide.
                if (!disponible) Mostrar(false);
                else if (!Terminada) Mostrar(true);
                ultimoEstado = estado;
            }

            if (!disponible || Terminada || conversacion == null || !conversacion.enabled) return;
            if (GameStateManager.Instance == null || GameStateManager.Instance.State != GameState.Playing) return;
            PlayerRig jugador = PlayerRig.Instance;
            if (jugador == null) return;

            float d = Vector3.Distance(jugador.transform.position, transform.position);
            if (esperandoSalida)
            {
                if (d > radio + 1.5f || Time.unscaledTime >= siguienteIntento) esperandoSalida = false;
                else return;
            }
            if (d > radio) return;

            esperandoSalida = true;
            siguienteIntento = Time.unscaledTime + esperaReintento;
            conversacion.Interact(jugador);
        }

        private void Mostrar(bool mostrar)
        {
            foreach (GameObject g in ocultarHastaDisponible) if (g != null) g.SetActive(mostrar);
            foreach (Collider c in collidersHastaDisponible) if (c != null) c.enabled = mostrar;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, radio);
        }
    }
}
