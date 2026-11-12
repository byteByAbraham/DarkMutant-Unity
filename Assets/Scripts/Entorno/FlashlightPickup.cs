using UnityEngine;

namespace DarkMutant
{

    public sealed class FlashlightPickup : Interactable
    {
        [Header("Linterna")]
        [SerializeField] private string itemFlag = "item.flashlight";
        [SerializeField] private string itemTitle = "linterna";
        [SerializeField] private string pickupMessage = "Tomaste la linterna. Pulsa F para encenderla.";
        [Tooltip("Componente Flashlight del jugador (arrastra el objeto Player).")]
        [SerializeField] private Flashlight playerFlashlight;
        [Tooltip("Se activan al recogerla (por ejemplo, la linterna en la mano).")]
        [SerializeField] private GameObject[] showWhenPicked = new GameObject[0];

        [Header("Sonido")]
        [SerializeField] private AudioClip pickupClip;
        [SerializeField, Range(0f, 1f)] private float pickupVolume = 0.85f;

        private Renderer[] renderersCache;
        private Collider[] collidersCache;
        private Light[] lightsCache;
        private bool picked;

        public override string Prompt => picked ? string.Empty : "Tomar " + itemTitle;

        private void OnEnable() => GameProgress.Restored += Refresh;
        private void OnDisable() => GameProgress.Restored -= Refresh;
        private void Start() => Refresh();

        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = null;
            return !picked;
        }

        public override void Interact(PlayerRig player)
        {
            if (picked) return;
            GameProgress.SetFlag(itemFlag);
            if (pickupClip != null) AudioSource.PlayClipAtPoint(pickupClip, transform.position, pickupVolume);
            if (!string.IsNullOrWhiteSpace(pickupMessage)) GameEvents.ShowMessage(pickupMessage);
            Refresh();
        }

        private void Refresh()
        {
            if (renderersCache == null) renderersCache = GetComponentsInChildren<Renderer>(true);
            if (collidersCache == null) collidersCache = GetComponentsInChildren<Collider>(true);
            if (lightsCache == null) lightsCache = GetComponentsInChildren<Light>(true);

            picked = !string.IsNullOrWhiteSpace(itemFlag) && GameProgress.HasFlag(itemFlag);

            if (playerFlashlight != null)
            {
                if (!picked) playerFlashlight.ForceOff();
                playerFlashlight.enabled = picked;
            }
            foreach (GameObject go in showWhenPicked) if (go != null) go.SetActive(picked);
            foreach (Renderer r in renderersCache) if (r != null) r.enabled = !picked;
            foreach (Collider c in collidersCache) if (c != null) c.enabled = !picked;
            foreach (Light l in lightsCache) if (l != null) l.enabled = !picked;
        }
    }
}