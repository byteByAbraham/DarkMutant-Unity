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
        [Header("Pasos por superficie")]
        [Tooltip("Si no hay clips de superficie, se utilizan los pasos anteriores.")]
        [SerializeField] private AudioClip[] footsteps;
        [SerializeField] private AudioClip[] dirtFootsteps;
        [SerializeField] private AudioClip[] woodFootsteps;
        [SerializeField] private AudioClip[] concreteFootsteps;

        [Header("Deteccion de superficie")]
        [SerializeField] private LayerMask surfaceLayers = ~0;
        [SerializeField, Min(0.2f)] private float surfaceRayDistance = 2f;
        [SerializeField] private FootstepSurface.SurfaceType defaultSurface = FootstepSurface.SurfaceType.Dirt;
        [SerializeField, Range(0f, 1f)] private float volume = 0.38f;
        [SerializeField, Range(0f, 1f)] private float crouchVolumeMultiplier = 0.42f;
        [SerializeField, Range(0f, 1f)] private float runVolumeMultiplier = 1f;

        [Header("Balance por superficie")]
        [SerializeField, Range(0f, 1f)] private float walkVolumeMultiplier = 0.7f;
        [SerializeField, Range(0f, 1f)] private float dirtVolumeMultiplier = 1f;
        [SerializeField, Range(0f, 1f)] private float woodVolumeMultiplier = 0.85f;
        [SerializeField, Range(0f, 1f)] private float concreteVolumeMultiplier = 0.8f;
        [SerializeField] private bool respectAmbientVolume = true;
        [SerializeField] private float eventMatchDistance = 1.5f;
        [SerializeField] private Vector2 pitchRange = new Vector2(0.94f, 1.06f);

        private AudioSource source;
        private int clipIndex = -1;
        private int dirtIndex = -1;
        private int woodIndex = -1;
        private int concreteIndex = -1;
        private readonly RaycastHit[] surfaceHits = new RaycastHit[16];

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
            if (kind != NoiseKind.Footstep || playerMotor == null) return;
            if (GameStateManager.Instance != null && GameStateManager.Instance.State != GameState.Playing) return;
            if ((playerMotor.transform.position - point).sqrMagnitude > eventMatchDistance * eventMatchDistance) return;

            FootstepSurface.SurfaceType surface = DetectSurface();
            AudioClip[] clips = surface switch
            {
                FootstepSurface.SurfaceType.Wood => woodFootsteps,
                FootstepSurface.SurfaceType.Concrete => concreteFootsteps,
                _ => dirtFootsteps
            };
            // Compatibilidad con las referencias anteriores del prefab.
            if (clips == null || clips.Length == 0) clips = footsteps;
            if (clips == null || clips.Length == 0) return;

            int previous = surface switch
            {
                FootstepSurface.SurfaceType.Wood => woodIndex,
                FootstepSurface.SurfaceType.Concrete => concreteIndex,
                _ => dirtIndex
            };
            if (clips == footsteps) previous = clipIndex;
            int next = clips.Length == 1 ? 0 : (previous + Random.Range(1, clips.Length)) % clips.Length;
            if (clips == footsteps) clipIndex = next;
            else if (surface == FootstepSurface.SurfaceType.Wood) woodIndex = next;
            else if (surface == FootstepSurface.SurfaceType.Concrete) concreteIndex = next;
            else dirtIndex = next;

            AudioClip clip = clips[next];
            if (clip == null) return;

            float movementMultiplier = playerMotor.IsCrouched ? crouchVolumeMultiplier :
                playerMotor.IsRunning ? runVolumeMultiplier : walkVolumeMultiplier;
            float surfaceMultiplier = surface switch
            {
                FootstepSurface.SurfaceType.Wood => woodVolumeMultiplier,
                FootstepSurface.SurfaceType.Concrete => concreteVolumeMultiplier,
                _ => dirtVolumeMultiplier
            };
            float settingsMultiplier = respectAmbientVolume ? GameSettings.AmbientVolume : 1f;
            source.pitch = Random.Range(Mathf.Min(pitchRange.x, pitchRange.y), Mathf.Max(pitchRange.x, pitchRange.y));
            source.PlayOneShot(clip, volume * movementMultiplier * surfaceMultiplier * settingsMultiplier);
        }

        private FootstepSurface.SurfaceType DetectSurface()
        {
            // Las zonas Trigger (cabanas, escaleras) tienen prioridad sobre el suelo fisico.
            // Se consulta el volumen directamente: no depende de OnTriggerEnter ni de un Rigidbody.
            Vector3 feetPosition = playerMotor.transform.position + Vector3.up * 0.35f;
            if (FootstepZone.TryGetSurface(feetPosition, out FootstepSurface.SurfaceType zoneSurface))
                return zoneSurface;

            // Fuera de las zonas, se conserva el Raycast original y sus colliders normales.
            Vector3 origin = feetPosition;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, surfaceHits,
                surfaceRayDistance, surfaceLayers, QueryTriggerInteraction.Ignore);

            float nearestDistance = float.MaxValue;
            Collider nearest = null;
            for (int i = 0; i < count; i++)
            {
                Collider hit = surfaceHits[i].collider;
                if (hit == null || hit.transform == playerMotor.transform ||
                    hit.transform.IsChildOf(playerMotor.transform)) continue;
                if (surfaceHits[i].distance >= nearestDistance) continue;
                nearest = hit;
                nearestDistance = surfaceHits[i].distance;
            }

            if (nearest != null)
            {
                FootstepSurface surface = nearest.GetComponentInParent<FootstepSurface>();
                if (surface != null) return surface.Type;
            }
            return defaultSurface;
        }
    }
}
