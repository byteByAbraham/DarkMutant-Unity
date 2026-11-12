using UnityEngine;

namespace DarkMutant
{

    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerRig))]
    public sealed class PlayerFearBreathingAudio : MonoBehaviour
    {
        [Header("Audio")]
        [SerializeField] private AudioClip fearBreathing;
        [SerializeField, Range(0f, 1f)] private float maxVolume = 0.38f;

        [Header("Proximidad a Jereth")]
        [SerializeField, Min(0.1f)] private float nearDistance = 4f;
        [SerializeField, Min(0.2f)] private float farDistance = 19f;
        [SerializeField, Range(0f, 1f)] private float startAtIntensity = 0.22f;
        [SerializeField, Range(0f, 1f)] private float chaseMinimumIntensity = 0.65f;

        [Header("Al esconderse")]
        [Tooltip("La respiracion permanece contenida al esconderse, sin desaparecer por completo si Jereth esta cerca.")]
        [SerializeField, Range(0f, 1f)] private float hiddenVolumeMultiplier = 0.55f;

        [Header("Transiciones")]
        [SerializeField, Min(0.01f)] private float fadeInSeconds = 1.8f;
        [SerializeField, Min(0.01f)] private float fadeOutSeconds = 3f;

        [Header("Referencias")]
        [SerializeField] private CreatureAI creature;

        private PlayerRig player;
        private AudioSource breathingSource;
        private float currentIntensity;
        private float nextResolveTime;
        private bool pausedByGame;

        private void Awake()
        {
            player = GetComponent<PlayerRig>();
            Transform child = transform.Find("PlayerFearBreathing");
            if (child == null)
            {
                GameObject go = new GameObject("PlayerFearBreathing");
                go.transform.SetParent(transform, false);
                child = go.transform;
            }

            breathingSource = child.GetComponent<AudioSource>();
            if (breathingSource == null) breathingSource = child.gameObject.AddComponent<AudioSource>();
            breathingSource.playOnAwake = false;
            breathingSource.loop = true;
            breathingSource.spatialBlend = 0f;
            breathingSource.dopplerLevel = 0f;
            breathingSource.volume = 0f;
            breathingSource.clip = fearBreathing;
        }

        private void Update()
        {
            GameStateManager game = GameStateManager.Instance;
            bool playing = (game == null || game.State == GameState.Playing) && Time.timeScale > 0.001f;
            if (!playing)
            {
                if (!pausedByGame)
                {
                    breathingSource.Pause();
                    pausedByGame = true;
                }
                return;
            }

            if (pausedByGame)
            {
                breathingSource.UnPause();
                pausedByGame = false;
            }

            if (creature == null && Time.unscaledTime >= nextResolveTime)
            {
                creature = FindAnyObjectByType<CreatureAI>();
                nextResolveTime = Time.unscaledTime + 1f;
            }

            float desiredIntensity = 0f;
            bool hasCreature = creature != null && creature.isActiveAndEnabled &&
                               creature.State != CreatureState.Captured;
            if (hasCreature)
            {
                float distance = Vector3.Distance(transform.position, creature.transform.position);
                desiredIntensity = Mathf.InverseLerp(Mathf.Max(nearDistance + 0.1f, farDistance), nearDistance, distance);
                desiredIntensity = desiredIntensity * desiredIntensity * (3f - 2f * desiredIntensity);

                // Si Jereth persigue al jugador se percibe nerviosismo incluso a cierta distancia.
                if (creature.State == CreatureState.Chase)
                    desiredIntensity = Mathf.Max(desiredIntensity, chaseMinimumIntensity);
            }

            // Solo aparece al existir peligro real; escondido y lejos no se reproduce.
            float audibleIntensity = Mathf.InverseLerp(startAtIntensity, 1f, desiredIntensity);
            if (player != null && player.Motor != null && player.Motor.IsHidden)
                audibleIntensity *= hiddenVolumeMultiplier;

            float fadeSeconds = audibleIntensity > currentIntensity ? fadeInSeconds : fadeOutSeconds;
            currentIntensity = Mathf.MoveTowards(currentIntensity, audibleIntensity, Time.deltaTime / fadeSeconds);

            if (breathingSource.clip != fearBreathing)
            {
                breathingSource.Stop();
                breathingSource.clip = fearBreathing;
            }

            // MasterVolume ya se aplica en AudioListener mediante GameSettings.
            float volume = currentIntensity * maxVolume * GameSettings.AmbientVolume;
            breathingSource.volume = Mathf.Clamp01(volume);
            if (fearBreathing != null && volume > 0.0005f && !breathingSource.isPlaying)
                breathingSource.Play();
            else if (volume <= 0.0005f && breathingSource.isPlaying)
                breathingSource.Stop();
        }

        private void OnDisable()
        {
            if (breathingSource != null)
            {
                breathingSource.Stop();
                breathingSource.volume = 0f;
            }
            currentIntensity = 0f;
            pausedByGame = false;
        }

        private void OnValidate()
        {
            nearDistance = Mathf.Max(0.1f, nearDistance);
            farDistance = Mathf.Max(nearDistance + 0.1f, farDistance);
            startAtIntensity = Mathf.Clamp(startAtIntensity, 0f, 0.99f);
        }
    }
}
