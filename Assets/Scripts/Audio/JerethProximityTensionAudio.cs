using UnityEngine;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerRig))]
    public sealed class JerethProximityTensionAudio : MonoBehaviour
    {
        [Header("Clips (bucle)")]
        [SerializeField] private AudioClip proximityDrone;
        [SerializeField] private AudioClip tensionPulse;

        [Header("Persecucion")]
        [SerializeField] private AudioClip chaseTension;
        [SerializeField, Range(0f, 1f)] private float chaseMaxVolume = 0.38f;
        [SerializeField, Min(0.01f)] private float chaseFadeInSeconds = 1.2f;
        [SerializeField, Min(0.01f)] private float chaseFadeOutSeconds = 2.8f;

        [Header("Rango de proximidad")]
        [SerializeField, Min(0.1f)] private float nearDistance = 4f;
        [SerializeField, Min(0.2f)] private float farDistance = 19f;
        [SerializeField, Range(0f, 1f)] private float hidingMultiplier = 0.25f;

        [Header("Mezcla")]
        [SerializeField, Range(0f, 1f)] private float droneMaxVolume = 0.32f;
        [SerializeField, Range(0f, 1f)] private float pulseMaxVolume = 0.22f;
        [SerializeField, Range(0f, 1f)] private float pulseStartAt = 0.4f;
        [SerializeField, Min(0.01f)] private float fadeInSeconds = 2.5f;
        [SerializeField, Min(0.01f)] private float fadeOutSeconds = 3.5f;

        [Header("Referencias")]
        [SerializeField] private CreatureAI creature;

        private PlayerRig player;
        private AudioSource droneSource;
        private AudioSource pulseSource;
        private AudioSource chaseSource;
        private float droneLevel;
        private float pulseLevel;
        private float chaseLevel;
        private float nextResolveTime;
        private bool pausedByGame;

        private void Awake()
        {
            player = GetComponent<PlayerRig>();
            droneSource = CreateLoopSource("JerethProximityDrone", proximityDrone);
            pulseSource = CreateLoopSource("JerethTensionPulse", tensionPulse);
            chaseSource = CreateLoopSource("JerethChaseTension", chaseTension);
        }

        private AudioSource CreateLoopSource(string objectName, AudioClip clip)
        {
            Transform child = transform.Find(objectName);
            if (child == null)
            {
                GameObject go = new GameObject(objectName);
                go.transform.SetParent(transform, false);
                child = go.transform;
            }

            AudioSource source = child.GetComponent<AudioSource>();
            if (source == null) source = child.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f; // Tension subjetiva: no revela direccion exacta de Jereth.
            source.dopplerLevel = 0f;
            source.volume = 0f;
            source.clip = clip;
            return source;
        }

        private void Update()
        {
            GameStateManager game = GameStateManager.Instance;
            bool playing = (game == null || game.State == GameState.Playing) && Time.timeScale > 0.001f;
            if (!playing)
            {
                if (!pausedByGame)
                {
                    droneSource.Pause();
                    pulseSource.Pause();
                    chaseSource.Pause();
                    pausedByGame = true;
                }
                return;
            }

            if (pausedByGame)
            {
                droneSource.UnPause();
                pulseSource.UnPause();
                chaseSource.UnPause();
                pausedByGame = false;
            }

            if (creature == null && Time.unscaledTime >= nextResolveTime)
            {
                creature = FindAnyObjectByType<CreatureAI>();
                nextResolveTime = Time.unscaledTime + 1f;
            }

            // El estado Chase solo selecciona la mezcla musical; no modifica la IA.
            bool chasing = creature != null && creature.isActiveAndEnabled && creature.State == CreatureState.Chase;
            float proximity = 0f;
            if (creature != null && creature.isActiveAndEnabled && creature.State != CreatureState.Captured)
            {
                float distance = Vector3.Distance(transform.position, creature.transform.position);
                proximity = Mathf.InverseLerp(Mathf.Max(nearDistance + 0.1f, farDistance), nearDistance, distance);
                proximity = proximity * proximity * (3f - 2f * proximity); // Smoothstep

                // En persecucion el ambiente sigue dependiendo de la distancia, no es un radar de estado.
                if (player != null && player.Motor != null && player.Motor.IsHidden)
                    proximity *= hidingMultiplier;
            }

            // Durante Chase, la tension de persecucion sustituye gradualmente las capas
            // de proximidad. Al salir de Chase se recuperan los niveles por distancia.
            float desiredDrone = chasing ? 0f : proximity;
            float desiredPulse = chasing ? 0f : Mathf.InverseLerp(pulseStartAt, 1f, proximity);
            float desiredChase = chasing ? 1f : 0f;
            float dt = Time.deltaTime;
            droneLevel = Mathf.MoveTowards(droneLevel, desiredDrone, dt / (desiredDrone > droneLevel ? fadeInSeconds : fadeOutSeconds));
            pulseLevel = Mathf.MoveTowards(pulseLevel, desiredPulse, dt / (desiredPulse > pulseLevel ? fadeInSeconds : fadeOutSeconds));
            chaseLevel = Mathf.MoveTowards(chaseLevel, desiredChase, dt / (desiredChase > chaseLevel ? chaseFadeInSeconds : chaseFadeOutSeconds));

            // El MasterVolume lo aplica GameSettings a AudioListener.volume.
            float ambient = GameSettings.AmbientVolume;
            UpdateLoop(droneSource, proximityDrone, droneLevel * droneMaxVolume * ambient);
            UpdateLoop(pulseSource, tensionPulse, pulseLevel * pulseMaxVolume * ambient);
            UpdateLoop(chaseSource, chaseTension, chaseLevel * chaseMaxVolume * ambient);
        }

        private static void UpdateLoop(AudioSource source, AudioClip clip, float volume)
        {
            if (source.clip != clip)
            {
                source.Stop();
                source.clip = clip;
            }
            source.volume = Mathf.Clamp01(volume);
            if (clip != null && volume > 0.0005f && !source.isPlaying) source.Play();
            if (volume <= 0.0005f && source.isPlaying) source.Stop();
        }

        private void OnDisable()
        {
            if (droneSource != null) { droneSource.Stop(); droneSource.volume = 0f; }
            if (pulseSource != null) { pulseSource.Stop(); pulseSource.volume = 0f; }
            if (chaseSource != null) { chaseSource.Stop(); chaseSource.volume = 0f; }
            droneLevel = 0f;
            pulseLevel = 0f;
            chaseLevel = 0f;
            pausedByGame = false;
        }

        private void OnValidate()
        {
            nearDistance = Mathf.Max(0.1f, nearDistance);
            farDistance = Mathf.Max(nearDistance + 0.1f, farDistance);
            pulseStartAt = Mathf.Clamp(pulseStartAt, 0f, 0.99f);
        }
    }
}
