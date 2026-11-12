using UnityEngine;

namespace DarkMutant
{
    /// <summary>Fusible persistente, compatible con guardados existentes.</summary>
    [DisallowMultipleComponent]
    public sealed class FusePickup : Interactable
    {
        [SerializeField] private string fuseId = "fuse.world.lab01";
        [SerializeField] private string fuseTitle = "Fusible";
        [TextArea(2, 6)] [SerializeField] private string fuseDescription = "Permite activar un generador.";
        [SerializeField] private bool hideAfterPickup = true;
        [SerializeField] private string objectiveAfterPickup;
        private Renderer[] visuals;
        private Collider[] colliders;
        [Header("Sonido al recoger")]
        [SerializeField] private AudioClip pickupClip;
        [SerializeField, Range(0f, 1f)] private float pickupVolume = 0.85f;
        private bool picked;

        public override string Prompt => picked ? string.Empty : "Recoger fusible";
        private void Awake()
        {
            visuals = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
        }
        private void OnEnable() => GameProgress.Restored += Refresh;
        private void Start() => Refresh();
        private void OnDisable() => GameProgress.Restored -= Refresh;
        private void Refresh()
        {
            picked = GameProgress.HasFuse(fuseId) || GameProgress.HasFlag(GameProgress.PickupFlag(fuseId));
            if (!hideAfterPickup) return;
            foreach (Renderer r in visuals) if (r != null) r.enabled = !picked;
            foreach (Collider c in colliders) if (c != null) c.enabled = !picked;
        }
        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = picked ? "Ya recogiste este fusible." : null;
            return player != null && !picked;
        }
        public override void Interact(PlayerRig player)
        {
            if (player == null || picked || string.IsNullOrWhiteSpace(fuseId)) return;
            if (!GameProgress.AddFuse(new ArchiveEntry(fuseId, fuseTitle, fuseDescription))) return;
            GameProgress.SetFlag(GameProgress.PickupFlag(fuseId));
            if (pickupClip != null) AudioSource.PlayClipAtPoint(pickupClip, player.transform.position, pickupVolume);
            GameEvents.ShowMessage("Fusible obtenido: " + fuseTitle);
            if (!string.IsNullOrWhiteSpace(objectiveAfterPickup)) GameProgress.SetObjective(objectiveAfterPickup);
            Refresh();
        }
    }
}
