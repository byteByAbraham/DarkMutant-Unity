using UnityEngine;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    public sealed class WorldAmbientMusic : MonoBehaviour
    {
        [Header("Música ambiental de Mundo")]
        [SerializeField] private AudioClip musicClip;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.35f;
        [SerializeField, Range(0.5f, 2f)] private float musicPitch = 1f;
        [SerializeField] private bool playOnStart = true;

        [Header("Transiciones")]
        [SerializeField, Min(0f)] private float fadeInSeconds = 3f;
        [SerializeField, Min(0f)] private float fadeOutSeconds = 2f;

        [Header("Balance durante persecuciones")]
        [SerializeField] private bool lowerMusicDuringChase = true;
        [SerializeField, Range(0f, 1f)] private float chaseMusicMultiplier = 0.20f;
        [SerializeField, Min(0f)] private float chaseFadeOutSeconds = 1.2f;
        [SerializeField, Min(0f)] private float chaseFadeInSeconds = 3f;
        [SerializeField] private CreatureAI creature;

        private float chaseLevel = 1f;
        private AudioSource musicSource;
        private bool shouldPlay;
        private bool pausedByGame;
        private float fade;

        private void Awake()
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            musicSource.priority = 200;
            musicSource.volume = 0f;
            musicSource.ignoreListenerPause = false;
            musicSource.clip = musicClip;
            musicSource.pitch = musicPitch;
        }

        private void Start()
        {
            if (playOnStart) PlayMusic();
        }

        public void PlayMusic()
        {
            if (musicClip == null || musicSource == null) return;
            shouldPlay = true;
            musicSource.clip = musicClip;
            musicSource.pitch = musicPitch;
            if (!musicSource.isPlaying && !pausedByGame)
            {
                musicSource.volume = 0f;
                musicSource.Play();
            }
        }

        public void StopMusic()
        {
            shouldPlay = false;
        }

        private void Update()
        {
            if (musicSource == null) return;

            bool paused = Time.timeScale < 0.001f;
            if (paused)
            {
                if (!pausedByGame)
                {
                    musicSource.Pause();
                    pausedByGame = true;
                }
                return;
            }

            if (pausedByGame)
            {
                musicSource.UnPause();
                pausedByGame = false;
            }

            musicSource.pitch = musicPitch;

            if (lowerMusicDuringChase && creature == null)
                creature = FindFirstObjectByType<CreatureAI>();

            bool isChasing = lowerMusicDuringChase && creature != null &&
                creature.State == CreatureState.Chase;
            float chaseTarget = isChasing ? chaseMusicMultiplier : 1f;
            float chaseFadeSeconds = isChasing ? chaseFadeOutSeconds : chaseFadeInSeconds;
            chaseLevel = chaseFadeSeconds <= 0f
                ? chaseTarget
                : Mathf.MoveTowards(chaseLevel, chaseTarget,
                    Time.unscaledDeltaTime * ((1f - chaseMusicMultiplier) / chaseFadeSeconds));

            if (shouldPlay && musicClip != null && !musicSource.isPlaying)
            {
                musicSource.clip = musicClip;
                musicSource.Play();
            }

            float seconds = shouldPlay ? fadeInSeconds : fadeOutSeconds;
            float target = shouldPlay ? 1f : 0f;
            fade = seconds <= 0f ? target : Mathf.MoveTowards(fade, target, Time.unscaledDeltaTime / seconds);
            musicSource.volume = fade * musicVolume * chaseLevel * GameSettings.AmbientVolume;

            if (!shouldPlay && fade <= 0f && musicSource.isPlaying)
                musicSource.Stop();
        }

        private void OnDisable()
        {
            if (musicSource != null) musicSource.Stop();
            pausedByGame = false;
        }
    }
}
