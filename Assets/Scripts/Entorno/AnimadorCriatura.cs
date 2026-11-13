using UnityEngine;
using UnityEngine.AI;

namespace DarkMutant
{
    /// Entorno: conecta el modelo animado de la criatura con su IA (CreatureAI) sin modificarla.
    /// Lee el estado y la velocidad del NavMeshAgent y los pasa al Animator del modelo.
    /// También ajusta la velocidad del agente: camina al patrullar y corre al perseguir.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class AnimadorCriatura : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [Tooltip("Velocidad al patrullar, investigar o buscar (m/s).")]
        [SerializeField, Min(0.5f)] private float velocidadPatrulla = 1.8f;
        [Tooltip("Velocidad al perseguir al jugador (m/s). El jugador corre a 4.5.")]
        [SerializeField, Min(0.5f)] private float velocidadPersecucion = 4.2f;

        private static readonly int ParamVelocidad = Animator.StringToHash("Velocidad");
        private static readonly int ParamBuscando = Animator.StringToHash("Buscando");
        private static readonly int ParamAtrapado = Animator.StringToHash("Atrapado");

        private CreatureAI ai;
        private NavMeshAgent agent;

        private void Awake()
        {
            ai = GetComponent<CreatureAI>();
            agent = GetComponent<NavMeshAgent>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null) animator.applyRootMotion = false;
        }

        private void Update()
        {
            if (ai == null || agent == null || animator == null) return;

            CreatureState state = ai.State;
            agent.speed = state == CreatureState.Chase ? velocidadPersecucion : velocidadPatrulla;

            float v = agent.isOnNavMesh ? agent.velocity.magnitude : 0f;
            animator.SetFloat(ParamVelocidad, v, 0.12f, Time.deltaTime);
            animator.SetBool(ParamBuscando, state == CreatureState.Search && v < 0.3f);
            animator.SetBool(ParamAtrapado, state == CreatureState.Captured);
        }
    }
}
