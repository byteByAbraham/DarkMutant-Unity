using UnityEngine;

namespace DarkMutant
{
    /// <summary>
    /// Música ambiental de Mundo. No reemplaza ni controla sonidos de clima o gameplay.
    /// Añadir una sola instancia al escenario, por ejemplo en _GAMEPLAY/Audio.
    /// </summary>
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
            shouldPlay = false; // Fundido de salida; se detiene al terminar.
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
            if (shouldPlay && musicClip != null && !musicSource.isPlaying)
            {
                musicSource.clip = musicClip;
                musicSource.Play();
            }

            float seconds = shouldPlay ? fadeInSeconds : fadeOutSeconds;
            float target = shouldPlay ? 1f : 0f;
            fade = seconds <= 0f ? target : Mathf.MoveTowards(fade, target, Time.unscaledDeltaTime / seconds);
            musicSource.volume = fade * musicVolume * GameSettings.AmbientVolume;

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
