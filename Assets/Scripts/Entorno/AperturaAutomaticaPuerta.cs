using UnityEngine;

namespace DarkMutant
{

    [RequireComponent(typeof(DoorInteractable))]
    public sealed class AperturaAutomaticaPuerta : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float retraso = 0.6f;

        private DoorInteractable door;
        private bool pendiente;

        private string FlagAbierta => "door.autoopened:" + door.DoorId;

        private void Awake() => door = GetComponent<DoorInteractable>();

        private void OnEnable()
        {
            GameProgress.Changed += Revisar;
            GameProgress.Restored += Revisar;
        }

        private void OnDisable()
        {
            GameProgress.Changed -= Revisar;
            GameProgress.Restored -= Revisar;
            CancelInvoke();
            pendiente = false;
        }

        private void Revisar()
        {
            if (door == null || pendiente || door.IsOpen || door.IsLocked) return;
            if (GameProgress.HasFlag(FlagAbierta)) return;
            if (!GameProgress.HasFlag(GameProgress.DoorUnlockedFlag(door.DoorId))) return;
            pendiente = true;
            Invoke(nameof(Abrir), retraso);
        }

        private void Abrir()
        {
            pendiente = false;
            if (door.IsOpen || door.IsLocked) return;
            PlayerRig player = FindAnyObjectByType<PlayerRig>();
            if (player == null) return;
            GameProgress.SetFlag(FlagAbierta);
            door.Interact(player);
        }
    }
}