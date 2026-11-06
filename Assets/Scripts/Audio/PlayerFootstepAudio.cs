using UnityEngine;

namespace DarkMutant
{
    /// Reproduce pasos cuando PlayerMotor EMITE el evento de ruido existente.
    /// No emite un segundo ruido: la IA sigue escuchando al PlayerMotor original.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class PlayerFootstepAudio : MonoBehaviour
    {
        [SerializeField] private PlayerMotor playerMotor;
        [SerializeField] private AudioClip[] footsteps;
        [SerializeField, Range(0f, 1f)] private float volume = 0.38f;
        [SerializeField, Range(0f, 1f)] private float crouchVolumeMultiplier = 0.42f;
        [SerializeField, Range(0f, 1f)] private float runVolumeMultiplier = 1f;
        [SerializeField] private float eventMatchDistance = 1.5f;
        [SerializeField] private Vector2 pitchRange = new Vector2(0.94f, 1.06f);

        private AudioSource source;
        private int clipIndex = -1;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f; // Pasos percibidos por el propio jugador, sin paneo.
            if (playerMotor == null) playerMotor = GetComponentInParent<PlayerMotor>();
        }

        private void OnEnable() => NoiseEmitter.NoiseEmitted += HandleNoise;
        private void OnDisable() => NoiseEmitter.NoiseEmitted -= HandleNoise;

        private void HandleNoise(Vector3 point, float radius, NoiseKind kind)
        {
            if (kind != NoiseKind.Footstep || playerMotor == null || footsteps == null || footsteps.Length == 0) return;
            if (GameStateManager.Instance != null && GameStateManager.Instance.State != GameState.Playing) return;
            if ((playerMotor.transform.position - point).sqrMagnitude > eventMatchDistance * eventMatchDistance) return;

            // Elegir siguiente clip sin repetir el último cuando sea posible.
            int next = footsteps.Length == 1 ? 0 : (clipIndex + Random.Range(1, footsteps.Length)) % footsteps.Length;
            clipIndex = next;
            AudioClip clip = footsteps[next];
            if (clip == null) return;

            float multiplier = playerMotor.IsCrouched ? crouchVolumeMultiplier :
                playerMotor.IsRunning ? runVolumeMultiplier : 0.7f;
            source.pitch = Random.Range(Mathf.Min(pitchRange.x, pitchRange.y), Mathf.Max(pitchRange.x, pitchRange.y));
            source.PlayOneShot(clip, volume * multiplier);
        }
    }
}
