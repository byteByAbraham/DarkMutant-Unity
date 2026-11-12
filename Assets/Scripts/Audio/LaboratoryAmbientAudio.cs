using UnityEngine;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource), typeof(BoxCollider))]
    public sealed class LaboratoryAmbientAudio : MonoBehaviour
    {
        [Header("Ambiente del laboratorio")]
        [SerializeField] private AudioClip laboratoryAmbience;
        [SerializeField, Range(0f, 1f)] private float maxVolume = 0.30f;
        [SerializeField, Min(0f)] private float fadeInSeconds = 3f;
        [SerializeField, Min(0f)] private float fadeOutSeconds = 3f;

        [Header("Balance durante persecuciones")]
        [SerializeField] private bool lowerAmbienceDuringChase = true;
        [SerializeField, Range(0f, 1f)] private float chaseVolumeMultiplier = 0.35f;
        [SerializeField, Min(0f)] private float chaseFadeOutSeconds = 1.2f;
        [SerializeField, Min(0f)] private float chaseFadeInSeconds = 2.5f;
        [SerializeField] private CreatureAI creature;

        private float chaseMix = 1f;
        private AudioSource ambienceSource;
        private BoxCollider area;
        private float fade;
        private bool pausedByGame;

        private void Reset()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box != null) box.isTrigger = true;
        }

        private void Awake()
        {
            area = GetComponent<BoxCollider>();
            ambienceSource = GetComponent<AudioSource>();
            ambienceSource.playOnAwake = false;
            ambienceSource.loop = true;
            ambienceSource.spatialBlend = 0f;
            ambienceSource.priority = 170;
            ambienceSource.volume = 0f;
            ambienceSource.clip = laboratoryAmbience;
            ambienceSource.Stop();
        }

        private void Update()
        {
            if (ambienceSource == null) return;

            bool paused = Time.timeScale < 0.001f;
            if (paused)
            {
                if (!pausedByGame)
                {
                    if (ambienceSource.isPlaying) ambienceSource.Pause();
                    pausedByGame = true;
                }
                return;
            }

            if (pausedByGame)
            {
                ambienceSource.UnPause();
                pausedByGame = false;
            }

            bool inside = IsPlayerInside();
            if (laboratoryAmbience != ambienceSource.clip)
            {
                ambienceSource.Stop();
                ambienceSource.clip = laboratoryAmbience;
                fade = 0f;
            }

            if (inside && laboratoryAmbience != null && !ambienceSource.isPlaying)
            {
                ambienceSource.volume = 0f;
                ambienceSource.Play();
            }

            float target = inside && laboratoryAmbience != null ? 1f : 0f;
            float seconds = target > fade ? fadeInSeconds : fadeOutSeconds;
            fade = seconds <= 0f
                ? target
                : Mathf.MoveTowards(fade, target, Time.deltaTime / seconds);

            if (lowerAmbienceDuringChase && creature == null && inside)
                creature = FindFirstObjectByType<CreatureAI>();

            bool chasing = lowerAmbienceDuringChase && creature != null &&
                           creature.State == CreatureState.Chase;
            float chaseTarget = chasing ? chaseVolumeMultiplier : 1f;
            float chaseDuration = chasing ? chaseFadeOutSeconds : chaseFadeInSeconds;
            chaseMix = chaseDuration <= 0f
                ? chaseTarget
                : Mathf.MoveTowards(chaseMix, chaseTarget, Time.deltaTime / chaseDuration);

            ambienceSource.volume = fade * maxVolume * chaseMix * GameSettings.AmbientVolume;

            if (!inside && fade <= 0f && ambienceSource.isPlaying)
                ambienceSource.Stop();
        }

        private bool IsPlayerInside()
        {
            if (area == null || !area.enabled) return false;
            PlayerRig rig = PlayerRig.Instance;
            if (rig == null) return false;

            // En espacio local funciona tambien con laboratorios rotados.
            Vector3 local = transform.InverseTransformPoint(rig.transform.position) - area.center;
            Vector3 half = area.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x &&
                   Mathf.Abs(local.y) <= half.y &&
                   Mathf.Abs(local.z) <= half.z;
        }

        private void OnDisable()
        {
            if (ambienceSource != null) ambienceSource.Stop();
            pausedByGame = false;
            fade = 0f;
            chaseMix = 1f;
        }
    }
}
