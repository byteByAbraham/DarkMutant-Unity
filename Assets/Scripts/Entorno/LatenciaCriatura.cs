using UnityEngine;
using UnityEngine.AI;

namespace DarkMutant
{
    /// Entorno: la criatura "duerme" al principio para que el jugador explore tranquilo la cabaña 1.
    /// Mientras duerme: sin IA, sin agente, invisible y lejos (los sonidos de proximidad no se activan).
    /// Despierta cuando existe alguna de las banderas (por defecto, al abrir la puerta de la cabaña 2)
    /// y aparece en la patrulla de la cabaña 2, en el punto más lejano al jugador.
    /// Si se carga un punto de control anterior a esa bandera, vuelve a dormir.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public sealed class LatenciaCriatura : MonoBehaviour
    {
        [Tooltip("Basta con una de estas banderas para despertar a la criatura.")]
        [SerializeField] private string[] banderas = { "door.open:door.world.cabin02", "pickup:key.world.cabin03", "pickup:fuse.world.lab01" };
        [Tooltip("Zona de patrulla (CheckpointTrigger.patrolZoneId) donde aparece al despertar.")]
        [SerializeField] private string zonaAlDespertar = "cabin02";
        [SerializeField] private Vector3 escondite = new Vector3(430f, 10f, 290f);

        private CreatureAI ia;
        private NavMeshAgent agente;
        private AnimadorCriatura animador;
        private Renderer[] renderers;
        private Collider[] colliders;
        private bool[] renderersOriginal;
        private bool[] collidersOriginal;
        private Vector3 origen;
        private Quaternion origenRot;
        private bool dormida;
        private bool iniciado;

        private bool Despierta()
        {
            foreach (string b in banderas)
                if (!string.IsNullOrWhiteSpace(b) && GameProgress.HasFlag(b)) return true;
            return false;
        }

        private void Awake()
        {
            ia = GetComponent<CreatureAI>();
            agente = GetComponent<NavMeshAgent>();
            animador = GetComponent<AnimadorCriatura>();
            renderers = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
            // Recordar cuáles estaban encendidos: la cápsula de prueba de la criatura está apagada
            // y no debe aparecer al despertar.
            renderersOriginal = new bool[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) renderersOriginal[i] = renderers[i] != null && renderers[i].enabled;
            collidersOriginal = new bool[colliders.Length];
            for (int i = 0; i < colliders.Length; i++) collidersOriginal[i] = colliders[i] != null && colliders[i].enabled;
            origen = transform.position;
            origenRot = transform.rotation;
        }

        private void Start()
        {
            iniciado = true;
            if (!Despierta()) Dormir();
        }

        private void Update()
        {
            if (!iniciado) return;
            bool despierta = Despierta();
            if (dormida && despierta) Despertar();
            else if (!dormida && !despierta) Dormir(); // se cargó un punto de control anterior
        }

        private void Dormir()
        {
            dormida = true;
            if (ia != null) ia.enabled = false;
            if (animador != null) animador.enabled = false;
            if (agente != null) agente.enabled = false;
            foreach (Renderer r in renderers) if (r != null) r.enabled = false;
            foreach (Collider c in colliders) if (c != null) c.enabled = false;
            transform.position = escondite;
        }

        private void Despertar()
        {
            dormida = false;
            transform.SetPositionAndRotation(origen, origenRot);
            for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].enabled = renderersOriginal[i];
            for (int i = 0; i < colliders.Length; i++) if (colliders[i] != null) colliders[i].enabled = collidersOriginal[i];
            if (agente != null)
            {
                agente.enabled = true;
                if (NavMesh.SamplePosition(origen, out NavMeshHit h, 5f, NavMesh.AllAreas)) agente.Warp(h.position);
            }
            if (animador != null) animador.enabled = true;
            if (ia != null) ia.enabled = true;

            Transform[] puntos = PuntosZona();
            if (ia != null && puntos != null && puntos.Length > 0) ia.ResetToPatrolZone(OrdenarDesdeLejano(puntos));
        }

        private Transform[] PuntosZona()
        {
            foreach (CheckpointTrigger c in FindObjectsByType<CheckpointTrigger>(FindObjectsInactive.Include))
                if (c.PatrolZoneId == zonaAlDespertar && c.CreaturePatrolPoints != null && c.CreaturePatrolPoints.Length > 0)
                    return c.CreaturePatrolPoints;
            return null;
        }

        // Empieza por el punto más lejano al jugador para no aparecer frente a él
        private static Transform[] OrdenarDesdeLejano(Transform[] puntos)
        {
            Vector3 j = PlayerRig.Instance != null ? PlayerRig.Instance.transform.position : Vector3.zero;
            int lejano = 0; float max = -1f;
            for (int i = 0; i < puntos.Length; i++)
            {
                if (puntos[i] == null) continue;
                float d = (puntos[i].position - j).sqrMagnitude;
                if (d > max) { max = d; lejano = i; }
            }
            Transform[] r = new Transform[puntos.Length];
            for (int i = 0; i < puntos.Length; i++) r[i] = puntos[(lejano + i) % puntos.Length];
            return r;
        }
    }
}
