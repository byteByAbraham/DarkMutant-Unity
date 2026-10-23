
using UnityEngine;

namespace DarkMutant
{
    public class HidingSpot : Interactable
    {
        [Header("Hiding spots")]
        [SerializeField] private Transform hidePoint;
        [SerializeField] private Transform exitPoint;

        [Header("Camera limits")]
        [SerializeField] private float yawLimit = 70f;
        [SerializeField] private float pitchLimit = 45f;

        public bool Occupied { get; set; }

        public Transform HidePoint =>
            hidePoint != null ? hidePoint : transform;

        public Transform ExitPoint =>
            exitPoint != null ? exitPoint : null;

        public float YawLimit => yawLimit;
        public float PitchLimit => pitchLimit;

        public override string Prompt => "Esconderse";

        public override bool CanInteract(
            PlayerRig player,
            out string failMessage)
        {
            failMessage = null;

            if (Occupied)
            {
                failMessage = "No puedes esconderte aquí.";
                return false;
            }

            if (exitPoint == null)
            {
                failMessage = "Este escondite no tiene punto de salida.";
                return false;
            }

            return true;
        }

        public override void Interact(PlayerRig player)
        {
            if (player == null || player.Hiding == null)
                return;

            player.Hiding.TryEnter(this);
        }

        public void Configure(Transform hide, Transform exit)
        {
            hidePoint = hide;
            exitPoint = exit;
        }
    }
}
