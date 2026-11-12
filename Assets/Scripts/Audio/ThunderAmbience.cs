using UnityEngine;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    public sealed class ThunderAmbience : MonoBehaviour
    {
        [Header("Tormenta")]
        [SerializeField] private AudioClip thunderClip;
        [SerializeField, Range(0f, 1f)] private float thunderVolume = 0.65f;
        [SerializeField, Range(0.1f, 2f)] private float thunderPitch = 1f;

        [Header("Intervalos entre reproducciones (segundos)")]
        [SerializeField, Min(0f)] private float firstDelayMin = 2f;
        [SerializeField, Min(0f)] private float firstDelayMax = 6f;
        [SerializeField, Min(0f)] private float repeatDelayMin = 12f;
        [SerializeField, Min(0f)] private float repeatDelayMax = 30f;

        [Header("Interior / exterior")]
        [SerializeField, Range(0f, 1f)] private float shelteredVolumeMultiplier = 0.22f;
        [SerializeField, Min(0f)] private float volumeSmoothing = 3f;

        private AudioSource thunderSource;
        private float nextSoundIn;
        private bool stormWasActive;
        private bool pausedByGame;

        private void Awake()
        {
            // Una fuente exclusiva: no se superponen sonidos de tormenta.
            thunderSource = gameObject.AddComponent<AudioSource>();
            thunderSource.playOnAwake = false;
            thunderSource.loop = false;
            thunderSource.spatialBlend = 0f; // Ambiente global (2D)
            thunderSource.volume = 0f;
            thunderSource.priority = 155;
        }

        private void Update()
        {
            bool raining = WeatherState.IsRaining && WeatherState.RainIntensity > 0.01f;
            if (!raining || thunderClip == null)
            {
                StopStorm();
                return;
            }

            if (!stormWasActive)
            {
                stormWasActive = true;
                nextSoundIn = Random.Range(Mathf.Min(firstDelayMin, firstDelayMax),
                    Mathf.Max(firstDelayMin, firstDelayMax));
            }

            // Los audios no deben avanzar durante la pausa ni al leer documentos.
            bool gamePaused = Time.timeScale < 0.001f;
            if (gamePaused)
            {
                if (!pausedByGame && thunderSource.isPlaying)
                {
                    thunderSource.Pause();
                    pausedByGame = true;
                }
                return;
            }
            if (pausedByGame)
            {
                thunderSource.UnPause();
                pausedByGame = false;
            }

            bool sheltered = PlayerRig.Instance != null &&
                WeatherState.IsSheltered(PlayerRig.Instance.transform.position);
            float shelter = sheltered ? shelteredVolumeMultiplier : 1f;
            float goal = thunderVolume * GameSettings.AmbientVolume * shelter * WeatherState.RainIntensity;
            float t = 1f - Mathf.Exp(-volumeSmoothing * Time.unscaledDeltaTime);
            thunderSource.volume = Mathf.Lerp(thunderSource.volume, goal, t);

            if (thunderSource.isPlaying) return;

            nextSoundIn -= Time.deltaTime;
            if (nextSoundIn > 0f) return;

            thunderSource.clip = thunderClip;
            thunderSource.pitch = thunderPitch;
            thunderSource.Play();
            // Cuenta la siguiente espera solo DESPUES de terminar el clip.
            nextSoundIn = Random.Range(Mathf.Min(repeatDelayMin, repeatDelayMax),
                Mathf.Max(repeatDelayMin, repeatDelayMax));
        }

        private void StopStorm()
        {
            if (thunderSource != null && (stormWasActive || pausedByGame))
            {
                thunderSource.Stop();
                thunderSource.volume = 0f;
            }
            stormWasActive = false;
            pausedByGame = false;
        }

        private void OnDisable() => StopStorm();
    }
}
