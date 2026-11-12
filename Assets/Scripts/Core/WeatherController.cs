using UnityEngine;

namespace DarkMutant
{
    public class WeatherController : MonoBehaviour
    {
        [Header("Transition")]
        [SerializeField] private float transitionSeconds = 8f;
        [SerializeField] private bool debugStartRaining;

        [Header("Rain Particles")]
        [SerializeField] private ParticleSystem rainParticles;
        [SerializeField] private float maxEmissionRate = 800f;
        [SerializeField] private bool followPlayer = true;
        [SerializeField] private Vector3 followOffset = new(0f, 12f, 0f);

        [Header("Rain Audio")]
        [SerializeField] private AudioSource rainAudio;
        [SerializeField, Range(0f, 1f)] private float maxVolume = 0.6f;
        [SerializeField] private float volumeSmoothing = 3f;
        [SerializeField, Range(0f, 1f)] private float shelteredAudioMultiplier = 0.12f;

        [Header("Balance durante persecuciones")]
        [SerializeField] private bool lowerRainDuringChase = true;
        [SerializeField, Range(0f, 1f)] private float chaseRainMultiplier = 0.65f;
        [SerializeField, Min(0f)] private float chaseFadeOutSeconds = 1.2f;
        [SerializeField, Min(0f)] private float chaseFadeInSeconds = 2.5f;
        [SerializeField] private CreatureAI creature;

        [Header("Indoor / Outdoor")]
        [SerializeField] private bool suppressRainParticlesInShelter = true;

        [Header("Fog")]
        [SerializeField] private bool changeFog = true;
        [SerializeField] private float rainFogDensity = 0.05f;

        private float chaseMix = 1f;
        private float intensity;
        private float targetIntensity;
        private float baseFogDensity;
        private bool fogCaptured;

        private void OnEnable()
        {
            GameProgress.Restored += OnProgressRestored;
            GameProgress.Changed += OnProgressChanged;
            GameSettings.Changed += PushIntensity;
        }

        private void Start()
        {
            baseFogDensity = RenderSettings.fogDensity;
            fogCaptured = true;

            if (debugStartRaining)
                GameProgress.SetFlag(GameProgress.RainFlag);

            ApplyFromProgress();
        }

        private void Update()
        {
            if (!Mathf.Approximately(intensity, targetIntensity))
            {
                float step = transitionSeconds > 0f ? Time.deltaTime / transitionSeconds : 1f;
                intensity = Mathf.MoveTowards(intensity, targetIntensity, step);
                PushIntensity();
            }

            // Mantiene las particulas y el audio sincronizados al entrar o salir de un refugio.
            UpdateParticlesForShelter();
            UpdateAudio();
        }

        private void LateUpdate()
        {
            if (!followPlayer || rainParticles == null) return;

            PlayerRig player = PlayerRig.Instance;

            if (player != null)
                rainParticles.transform.position = player.transform.position + followOffset;
        }

        public void StartRain()
        {
            if (GameProgress.HasFlag(GameProgress.RainFlag)) return;

            GameProgress.SetFlag(GameProgress.RainFlag);
        }

        public void StopRain()
        {
            GameProgress.ClearFlag(GameProgress.RainFlag);
        }

        private void OnProgressChanged()
        {
            bool raining = GameProgress.HasFlag(GameProgress.RainFlag);
            targetIntensity = raining ? 1f : 0f;
            WeatherState.IsRaining = raining;
        }

        private bool IsPlayerSheltered()
        {
            PlayerRig player = PlayerRig.Instance;
            return player != null && WeatherState.IsSheltered(player.transform.position);
        }

        private void UpdateParticlesForShelter()
        {
            if (rainParticles == null || !suppressRainParticlesInShelter) return;

            var emission = rainParticles.emission;
            float effectsScale = GameSettings.ReducedEffects ? 0.4f : 1f;
            float localScale = IsPlayerSheltered() ? 0f : 1f;
            emission.rateOverTime = maxEmissionRate * intensity * effectsScale * localScale;
        }

        private void OnProgressRestored()
        {
            ApplyFromProgress();
        }

        private void ApplyFromProgress()
        {
            bool raining = GameProgress.HasFlag(GameProgress.RainFlag);

            targetIntensity = raining ? 1f : 0f;
            intensity = targetIntensity;
            WeatherState.IsRaining = raining;

            PushIntensity();

            if (rainAudio != null)
            {
                float shelterScale = IsPlayerSheltered() ? shelteredAudioMultiplier : 1f;
                rainAudio.volume = raining ? maxVolume * GameSettings.AmbientVolume * shelterScale * chaseMix : 0f;

                if (raining && !rainAudio.isPlaying) rainAudio.Play();
                if (!raining && rainAudio.isPlaying) rainAudio.Stop();
            }
        }

        private void PushIntensity()
        {
            WeatherState.RainIntensity = intensity;

            if (rainParticles != null)
            {
                var emission = rainParticles.emission;
                float effectsScale = GameSettings.ReducedEffects ? 0.4f : 1f;
                emission.rateOverTime = maxEmissionRate * intensity * effectsScale;

                if (intensity > 0.001f && !rainParticles.isPlaying)
                    rainParticles.Play();
                else if (intensity <= 0.001f && rainParticles.isPlaying)
                    rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (changeFog && fogCaptured && RenderSettings.fog)
                RenderSettings.fogDensity = Mathf.Lerp(baseFogDensity, rainFogDensity, intensity);
        }

        private void UpdateAudio()
        {
            if (rainAudio == null) return;

            float shelterScale = IsPlayerSheltered() ? shelteredAudioMultiplier : 1f;
            float target = maxVolume * intensity * GameSettings.AmbientVolume * shelterScale * chaseMix;

            if (target > 0.001f && !rainAudio.isPlaying)
                rainAudio.Play();

            rainAudio.volume = Mathf.Lerp(
                rainAudio.volume,
                target,
                1f - Mathf.Exp(-volumeSmoothing * Time.unscaledDeltaTime)
            );

            if (target <= 0.001f && rainAudio.volume < 0.01f && rainAudio.isPlaying)
                rainAudio.Stop();
        }

        private void OnDisable()
        {
            GameProgress.Restored -= OnProgressRestored;
            GameProgress.Changed -= OnProgressChanged;
            GameSettings.Changed -= PushIntensity;
        }

        private void OnDestroy()
        {
            if (changeFog && fogCaptured)
                RenderSettings.fogDensity = baseFogDensity;
        }
    }
}