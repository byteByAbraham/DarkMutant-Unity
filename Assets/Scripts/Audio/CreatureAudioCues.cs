using UnityEngine;
using UnityEngine.AI;

namespace DarkMutant
{
    /// Sonido espacial de Jereth ligado a sus estados existentes.
    /// No modifica su inteligencia ni crea otro controlador de IA.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CreatureAI))]
    public sealed class CreatureAudioCues : MonoBehaviour
    {
        [Header("Clips provisionales; sustituibles por audio final")]
        [SerializeField] private AudioClip ambientBreathing;
        [SerializeField] private AudioClip investigatingBreathing;
        [SerializeField] private AudioClip chasingBreathing;
        [SerializeField] private AudioClip chaseAlert;
        [SerializeField] private AudioClip footstep;

        [Header("Mezcla")]
        [SerializeField, Range(0f, 1f)] private float voiceVolume = 0.55f;
        [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.45f;
        [SerializeField] private float minDistance = 1.5f;
        [SerializeField] private float maxDistance = 24f;
        [SerializeField] private float stepInterval = 0.55f;

        private CreatureAI creature;
        private NavMeshAgent agent;
        private AudioSource voice;
        private AudioSource steps;
        private AudioSource alerts;
        private CreatureState previousState;
        private bool initialized;
        private float footstepTimer;
        private bool audioPaused;

        private void Awake()
        {
            creature = GetComponent<CreatureAI>();
            agent = GetComponent<NavMeshAgent>();
            voice = CreateSource("JerethVoiceAudio");
            steps = CreateSource("JerethStepAudio");
            alerts = CreateSource("JerethAlertAudio");
            voice.loop = true;
            voice.volume = voiceVolume;
            steps.volume = footstepVolume;
            alerts.volume = voiceVolume;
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
                if (initialized && state == CreatureState.Chase && chaseAlert != null)
                    alerts.PlayOneShot(chaseAlert);
                previousState = state;
                initialized = true;
            }

            if (state == CreatureState.Captured || agent == null || !agent.isOnNavMesh || agent.velocity.sqrMagnitude < 0.12f)
            {
                footstepTimer = 0f;
                return;
            }

            footstepTimer += Time.deltaTime;
            if (footstepTimer >= Mathf.Max(0.15f, stepInterval))
            {
                footstepTimer = 0f;
                if (footstep != null) steps.PlayOneShot(footstep);
            }
        }

        private void UpdateVoice(CreatureState state)
        {
            AudioClip desired = state == CreatureState.Chase ? chasingBreathing :
                state == CreatureState.Investigate || state == CreatureState.Search ? investigatingBreathing :
                state == CreatureState.Patrol ? ambientBreathing : null;
            if (voice.clip == desired && voice.isPlaying == (desired != null)) return;
            voice.Stop();
            voice.clip = desired;
            if (desired != null) voice.Play();
        }

        private void OnDisable()
        {
            if (voice != null) voice.Stop();
            if (steps != null) steps.Stop();
            if (alerts != null) alerts.Stop();
            initialized = false;
            audioPaused = false;
        }
    }
}
