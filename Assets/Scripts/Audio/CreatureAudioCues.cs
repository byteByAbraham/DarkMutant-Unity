using UnityEngine;
using UnityEngine.AI;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CreatureAI))]
    public sealed class CreatureAudioCues : MonoBehaviour
    {
        [Header("Audios")]
        [SerializeField] private AudioClip ambientBreathing;
        [SerializeField] private AudioClip investigatingBreathing;
        [SerializeField] private AudioClip chasingBreathing;
        [SerializeField] private AudioClip chaseAlert;
        [SerializeField] private AudioClip footstep;
        [Tooltip("Variantes opcionales de pisadas. Si estan vacias, utiliza Footstep.")]
        [SerializeField] private AudioClip[] footstepVariations;

        [Header("Mezcla")]
        [SerializeField, Range(0f, 1f)] private float voiceVolume = 0.55f;
        [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.45f;

        [Header("Respiraciones por estado")]
        [SerializeField, Range(0f, 1f)] private float patrolBreathingMultiplier = 0.45f;
        [SerializeField, Range(0f, 1f)] private float investigateBreathingMultiplier = 0.75f;
        [SerializeField, Range(0f, 1f)] private float chaseBreathingMultiplier = 0.65f;
        [SerializeField, Min(0.05f)] private float voiceFadeOutSeconds = 0.3f;
        [SerializeField, Min(0.05f)] private float voiceFadeInSeconds = 0.6f;
        [SerializeField, Range(0f, 1f)] private float chaseAlertVolume = 0.75f;
        [SerializeField, Min(0.1f)] private float alertCooldownSeconds = 2f;
        [SerializeField] private float minDistance = 1.5f;
        [SerializeField] private float maxDistance = 24f;
        [SerializeField, Min(0.15f)] private float stepInterval = 0.55f;
        [SerializeField, Min(0.15f)] private float chaseStepInterval = 0.38f;

        private CreatureAI creature;
        private NavMeshAgent agent;
        private AudioSource voice;
        private AudioSource steps;
        private AudioSource alerts;
        private CreatureState previousState;
        private bool initialized;
        private float footstepTimer;
        private int previousFootstepIndex = -1;
        private bool audioPaused;
        private AudioClip pendingVoiceClip;
        private float targetVoiceVolume;
        private bool waitingForVoiceSwap;
        private float lastAlertTime = -100f;

        private void Awake()
        {
            creature = GetComponent<CreatureAI>();
            agent = GetComponent<NavMeshAgent>();
            voice = CreateSource("JerethVoiceAudio");
            steps = CreateSource("JerethStepAudio");
            alerts = CreateSource("JerethAlertAudio");
            voice.loop = true;
            voice.volume = 0f;
            steps.volume = footstepVolume;
            alerts.volume = chaseAlertVolume;
        }

        private AudioSource CreateSource(string childName)
        {
            Transform child = transform.Find(childName);
            if (child == null)
            {
                GameObject go = new GameObject(childName);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = Vector3.up * 1.2f;
                child = go.transform;
            }
            AudioSource src = child.GetComponent<AudioSource>();
            if (src == null) src = child.gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = Mathf.Max(0.1f, minDistance);
            src.maxDistance = Mathf.Max(minDistance + 1f, maxDistance);
            src.dopplerLevel = 0f;
            return src;
        }

        private void Update()
        {
            if (creature == null) return;
            bool playing = GameStateManager.Instance == null || GameStateManager.Instance.State == GameState.Playing;
            if (!playing)
            {
                if (!audioPaused)
                {
                    voice.Pause();
                    steps.Pause();
                    alerts.Pause();
                    audioPaused = true;
                }
                return;
            }
            if (audioPaused)
            {
                voice.UnPause();
                steps.UnPause();
                alerts.UnPause();
                audioPaused = false;
            }

            CreatureState state = creature.State;
            if (!initialized || state != previousState)
            {
                UpdateVoice(state);
                if (initialized && state == CreatureState.Chase && chaseAlert != null &&
                    Time.time - lastAlertTime >= alertCooldownSeconds)
                {
                    // La alerta usa su propia fuente y no interrumpe la respiracion.
                    alerts.PlayOneShot(chaseAlert);
                    lastAlertTime = Time.time;
                }
                previousState = state;
                initialized = true;
            }

            UpdateVoiceFade();

            if (state == CreatureState.Captured || agent == null || !agent.isOnNavMesh || agent.velocity.sqrMagnitude < 0.12f)
            {
                footstepTimer = 0f;
                return;
            }

            footstepTimer += Time.deltaTime;
            float interval = state == CreatureState.Chase ? chaseStepInterval : stepInterval;
            if (footstepTimer >= Mathf.Max(0.15f, interval))
            {
                footstepTimer = 0f;
                PlayFootstep();
            }
        }

        private void PlayFootstep()
        {
            AudioClip chosen = footstep;
            if (footstepVariations != null && footstepVariations.Length > 0)
            {
                // Ignorar referencias vacias y evitar repetir el mismo indice consecutivamente.
                int validCount = 0;
                for (int i = 0; i < footstepVariations.Length; i++)
                    if (footstepVariations[i] != null) validCount++;

                if (validCount > 0)
                {
                    int pick = Random.Range(0, validCount);
                    if (validCount > 1 && previousFootstepIndex >= 0)
                    {
                        int previousRank = -1;
                        int rank = 0;
                        for (int i = 0; i < footstepVariations.Length; i++)
                        {
                            if (footstepVariations[i] == null) continue;
                            if (i == previousFootstepIndex) previousRank = rank;
                            rank++;
                        }
                        if (previousRank >= 0)
                        {
                            pick = Random.Range(0, validCount - 1);
                            if (pick >= previousRank) pick++;
                        }
                    }
                    int currentRank = 0;
                    for (int i = 0; i < footstepVariations.Length; i++)
                    {
                        if (footstepVariations[i] == null) continue;
                        if (currentRank == pick)
                        {
                            chosen = footstepVariations[i];
                            previousFootstepIndex = i;
                            break;
                        }
                        currentRank++;
                    }
                }
            }
            if (chosen != null) steps.PlayOneShot(chosen);
        }

        private void UpdateVoice(CreatureState state)
        {
            AudioClip desired = state == CreatureState.Chase ? chasingBreathing :
                state == CreatureState.Investigate || state == CreatureState.Search ? investigatingBreathing :
                state == CreatureState.Patrol ? ambientBreathing : null;

            float multiplier = state == CreatureState.Chase ? chaseBreathingMultiplier :
                state == CreatureState.Investigate || state == CreatureState.Search ? investigateBreathingMultiplier :
                state == CreatureState.Patrol ? patrolBreathingMultiplier : 0f;

            targetVoiceVolume = Mathf.Clamp01(voiceVolume * multiplier);
            pendingVoiceClip = desired;

            // Primer estado: sin retardo perceptible, pero con entrada suave.
            if (!initialized)
            {
                voice.Stop();
                voice.clip = desired;
                voice.volume = 0f;
                if (desired != null) voice.Play();
                waitingForVoiceSwap = false;
                return;
            }

            // Con el mismo clip solo cambia el volumen de destino.
            waitingForVoiceSwap = voice.clip != desired;
        }

        private void UpdateVoiceFade()
        {
            if (waitingForVoiceSwap)
            {
                voice.volume = Mathf.MoveTowards(voice.volume, 0f,
                    Time.deltaTime * Mathf.Max(0.01f, voiceVolume) / Mathf.Max(0.05f, voiceFadeOutSeconds));
                if (voice.volume > 0.001f) return;

                voice.Stop();
                voice.clip = pendingVoiceClip;
                if (pendingVoiceClip != null) voice.Play();
                waitingForVoiceSwap = false;
            }

            // Si no hay clip, permanece en silencio.
            float destination = voice.clip != null ? targetVoiceVolume : 0f;
            voice.volume = Mathf.MoveTowards(voice.volume, destination,
                Time.deltaTime * Mathf.Max(0.01f, voiceVolume) / Mathf.Max(0.05f, voiceFadeInSeconds));
        }

        private void OnDisable()
        {
            if (voice != null) voice.Stop();
            if (steps != null) steps.Stop();
            if (alerts != null) alerts.Stop();
            initialized = false;
            audioPaused = false;
            waitingForVoiceSwap = false;
            pendingVoiceClip = null;
            lastAlertTime = -100f;
        }
    }
}
