using UnityEngine;

namespace DarkMutant
{
    [RequireComponent(typeof(Collider))]
    public class CheckpointTrigger : MonoBehaviour
    {
        [SerializeField] private Transform respawnPoint;
        [SerializeField] private bool oneTime = true;
        [Header("Patrulla de Jereth (opcional)")]
        [Tooltip("Identificador único y estable, por ejemplo: cabana-1, bosque, laboratorio")]
        [SerializeField] private string patrolZoneId = "";
        [Tooltip("Waypoints de patrulla que se activan al llegar a este checkpoint")]
        [SerializeField] private Transform[] creaturePatrolPoints;

        public string PatrolZoneId => patrolZoneId;
        public Transform[] CreaturePatrolPoints => creaturePatrolPoints;
        private bool activated;

        private void Awake() { GetComponent<Collider>().isTrigger = true; }
        private void OnTriggerEnter(Collider other)
        {
            if (activated && oneTime) return;
            PlayerRig player = other.GetComponentInParent<PlayerRig>();
            CheckpointManager manager = CheckpointManager.Instance;
            if (player == null || manager == null) return;
            bool saved = manager.SetCheckpoint(respawnPoint != null ? respawnPoint : transform,
                true, patrolZoneId);
            activated = saved;
            GameEvents.ShowMessage(saved ? "Punto de control guardado." :
                "Checkpoint alcanzado, pero NO se pudo guardar en disco.");
        }
    }
}
