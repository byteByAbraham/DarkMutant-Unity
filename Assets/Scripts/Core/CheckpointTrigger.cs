using UnityEngine;

namespace DarkMutant
{
    [RequireComponent(typeof(Collider))]
    public class CheckpointTrigger : MonoBehaviour
    {
        [SerializeField] private Transform respawnPoint;
        [SerializeField] private bool oneTime = true;
        private bool activated;

        private void Awake() { GetComponent<Collider>().isTrigger = true; }
        private void OnTriggerEnter(Collider other)
        {
            if (activated && oneTime) return;
            PlayerRig player = other.GetComponentInParent<PlayerRig>();
            CheckpointManager manager = CheckpointManager.Instance;
            if (player == null || manager == null) return;
            bool saved = manager.SetCheckpoint(respawnPoint != null ? respawnPoint : transform);
            activated = saved;
            GameEvents.ShowMessage(saved ? "Punto de control guardado." :
                "Checkpoint alcanzado, pero NO se pudo guardar en disco.");
        }
    }
}
