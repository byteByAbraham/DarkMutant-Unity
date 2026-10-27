
using UnityEngine;

namespace DarkMutant
{
    [RequireComponent(typeof(Collider))]
    public class CheckpointTrigger : MonoBehaviour
    {
        [SerializeField] private Transform respawnPoint;
        [SerializeField] private bool oneTime = true;

        private bool activated;

        private void Awake()
        {
            Collider trigger = GetComponent<Collider>();
            trigger.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (activated && oneTime) return;

            PlayerRig player = other.GetComponentInParent<PlayerRig>();
            CheckpointManager manager = CheckpointManager.Instance;

            if (player == null || manager == null) return;

            Transform point = respawnPoint != null ? respawnPoint : transform;

            manager.SetCheckpoint(point.position, point.eulerAngles.y);
            activated = true;

            GameEvents.ShowMessage("Punto de control guardado.");
        }
    }
}
