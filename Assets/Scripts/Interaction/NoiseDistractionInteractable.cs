using UnityEngine;

namespace DarkMutant
{
    /// <summary>Objeto de prueba que atrae a Jereth usando NoiseEmitter existente.</summary>
    [DisallowMultipleComponent]
    public sealed class NoiseDistractionInteractable : Interactable
    {
        [SerializeField] private float noiseRadius = 12f;
        [SerializeField] private float cooldown = 3f;
        [SerializeField] private AudioClip impactSound;
        [SerializeField] private string actionPrompt = "Golpear objeto";
        [SerializeField] private string emittedMessage = "Has hecho ruido. Mejor aléjate.";
        private float nextAllowedTime;

        public override string Prompt => actionPrompt;

        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = null;
            if (Time.time < nextAllowedTime)
            {
                failMessage = "Todavía no puedes volver a golpearlo.";
                return false;
            }
            return true;
        }

        public override void Interact(PlayerRig player)
        {
            if (player == null || !CanInteract(player, out _)) return;
            nextAllowedTime = Time.time + Mathf.Max(0f, cooldown);
            NoiseEmitter.Emit(transform.position, Mathf.Max(0f, noiseRadius), NoiseKind.Other);
            if (impactSound != null) AudioSource.PlayClipAtPoint(impactSound, transform.position, 0.7f);
            GameEvents.ShowMessage(emittedMessage);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.65f, 0.15f, .7f);
            Gizmos.DrawWireSphere(transform.position, noiseRadius);
        }
    }
}
