using UnityEngine;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    public sealed class KeyPickup : Interactable
    {
        [Header("Identidad de llave")]
        [SerializeField] private string keyId = "key.cabin";
        [SerializeField] private string keyTitle = "Llave de la cabaña";
        [TextArea(2, 5)] [SerializeField] private string keyDescription = "Una llave metálica antigua.";
        [SerializeField] private string objectiveAfterPickup;
        [SerializeField] private bool hideAfterPickup = true;

        [Header("Sonido al recoger")]
        [SerializeField] private AudioClip pickupClip;
        [SerializeField, Range(0f, 1f)] private float pickupVolume = 0.85f;

        private Renderer[] renderersCache;
        private Collider[] collidersCache;
        private bool collected;

        public override string Prompt => collected ? string.Empty : "Recoger " + keyTitle;
        public bool Collected => collected;

        private void Awake()
        {
            renderersCache = GetComponentsInChildren<Renderer>(true);
            collidersCache = GetComponentsInChildren<Collider>(true);
        }

        private void OnEnable()
        {
            GameProgress.Restored += Refresh;
        }

        private void Start() => Refresh();

        private void OnDisable() => GameProgress.Restored -= Refresh;

        private void Refresh()
        {
            collected = GameProgress.HasKey(keyId) || GameProgress.HasFlag(GameProgress.PickupFlag(keyId));
            if (!hideAfterPickup) return;
            foreach (Renderer r in renderersCache) if (r != null) r.enabled = !collected;
            foreach (Collider c in collidersCache) if (c != null) c.enabled = !collected;
        }

        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = collected ? "Ya recogiste esta llave." : null;
            return !collected;
        }

        public override void Interact(PlayerRig player)
        {
            if (player == null || collected || string.IsNullOrWhiteSpace(keyId)) return;
            if (!GameProgress.AddKey(new ArchiveEntry(keyId, keyTitle, keyDescription))) return;
            GameProgress.SetFlag(GameProgress.PickupFlag(keyId));
            if (pickupClip != null) AudioSource.PlayClipAtPoint(pickupClip, player.transform.position, pickupVolume);
            GameEvents.ShowMessage("Llave obtenida: " + keyTitle);
            if (!string.IsNullOrWhiteSpace(objectiveAfterPickup)) GameProgress.SetObjective(objectiveAfterPickup);
            Refresh();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(keyId)) Debug.LogWarning("KeyPickup requiere un keyId único.", this);
        }
#endif
    }
}
