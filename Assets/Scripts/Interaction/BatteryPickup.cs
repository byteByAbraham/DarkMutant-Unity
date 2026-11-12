using UnityEngine;

namespace DarkMutant
{
    public class BatteryPickup : Interactable
    {
        [Header("Battery configuration")]
        [SerializeField] private float rechargePercent = 40f;
        [SerializeField] private string pickupId;

        [Header("Sonido al recoger")]
        [SerializeField] private AudioClip pickupClip;
        [SerializeField, Range(0f, 1f)] private float pickupVolume = 0.85f;

        private Renderer[] renderers;
        private Collider[] colliders;
        private bool[] originalRendererStates;
        private bool[] originalColliderStates;
        private string flagId;

        public override string Prompt => "Recoger pila";

        private void Awake()
        {
            flagId = GameProgress.PickupFlag(
                GameProgress.ResolveId(this, pickupId, "battery")
            );

            renderers = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);

            originalRendererStates = new bool[renderers.Length];
            originalColliderStates = new bool[colliders.Length];

            for (int i = 0; i < renderers.Length; i++)
            {
                originalRendererStates[i] = renderers[i].enabled;

            }

            for (int i = 0; i < colliders.Length; i++)
            {
                originalColliderStates[i] = colliders[i].enabled;

            }
        }

        private void OnEnable()
        {
            GameProgress.Restored += SyncState;
            SyncState();
        }

        private void OnDisable()
        {
            GameProgress.Restored -= SyncState;
        }

        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = null;

            if (player == null || player.Flashlight == null)
            {
                failMessage = "No se puede recoger esta pila.";
                return false;
            }

            if (GameProgress.HasFlag(flagId))
            {
                failMessage = "Esta pila ya fue recogida.";
                return false;
            }

            return true;
        }

        public override void Interact(PlayerRig player)
        {
            if (player == null || player.Flashlight == null) return;
            if (GameProgress.HasFlag(flagId)) return;

            player.Flashlight.AddCharge(rechargePercent);
            GameProgress.SetFlag(flagId);
            if (pickupClip != null) AudioSource.PlayClipAtPoint(pickupClip, player.transform.position, pickupVolume);
            SyncState();

            GameEvents.ShowMessage($"Pila recogida (+{rechargePercent:0}% de batería).");
        }

        private void SyncState()
        {
            SyncState(GameProgress.HasFlag(flagId));
        }

        private void SyncState(bool collected)
        {
            if (renderers == null || colliders == null) return;

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].enabled = collected ? false : originalRendererStates[i];

                }
            }

            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                {
                    colliders[i].enabled = collected ? false : originalColliderStates[i];
                }
            }
        }
    }
}
