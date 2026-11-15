using UnityEngine;

namespace DarkMutant
{
    /// <summary>Anima los objetos guardados del fondo sin crear escenarios en runtime.</summary>
    [DisallowMultipleComponent]
    public sealed class MenuBackgroundAtmosphere : MonoBehaviour
    {
        [Header("Camara")]
        [SerializeField] private Transform backgroundCamera;
        [SerializeField] private Vector2 cameraDrift = new Vector2(0.065f, 0.025f);
        [SerializeField, Min(0f)] private float driftSpeed = 0.12f;
        [Header("Niebla")]
        [SerializeField] private Renderer[] mistLayers;
        [SerializeField, Min(0f)] private float mistSpeed = 0.035f;
        [SerializeField] private ParticleSystem rain;
        [Header("Luz de la cabana")]
        [SerializeField] private Light porchLight;
        [SerializeField, Range(0f, 0.3f)] private float lightVariation = 0.06f;

        private Vector3 cameraPosition;
        private float lightIntensity;
        private float clock;
        private MaterialPropertyBlock mistProperties;
        private static readonly int DriftTime = Shader.PropertyToID("_DriftTime");

        public void Configure(Transform cameraTransform, Renderer[] mist, Light lamp, ParticleSystem rainSystem)
        {
            backgroundCamera = cameraTransform;
            mistLayers = mist;
            porchLight = lamp;
            rain = rainSystem;
        }

        private void OnEnable()
        {
            if (backgroundCamera != null) cameraPosition = backgroundCamera.localPosition;
            if (porchLight != null) lightIntensity = porchLight.intensity;
            mistProperties = new MaterialPropertyBlock();
            clock = 0f;
        }

        private void Update()
        {
            if (GameSettings.ReducedEffects)
            {
                if (rain != null && !rain.isStopped) rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                Restore();
                return;
            }
            if (rain != null && !rain.isPlaying) rain.Play();
            clock += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (backgroundCamera != null)
                backgroundCamera.localPosition = cameraPosition + new Vector3(
                    Mathf.Sin(clock * driftSpeed) * cameraDrift.x,
                    Mathf.Sin(clock * driftSpeed * 0.73f) * cameraDrift.y, 0f);
            if (porchLight != null)
                porchLight.intensity = lightIntensity * (1f + (Mathf.PerlinNoise(clock * 0.6f, 1.7f) - 0.5f) * lightVariation * 2f);
            if (mistLayers == null) return;
            foreach (Renderer layer in mistLayers)
            {
                if (layer == null) continue;
                layer.GetPropertyBlock(mistProperties);
                mistProperties.SetFloat(DriftTime, clock * mistSpeed);
                layer.SetPropertyBlock(mistProperties);
            }
        }

        private void Restore()
        {
            if (backgroundCamera != null) backgroundCamera.localPosition = cameraPosition;
            if (porchLight != null) porchLight.intensity = lightIntensity;
        }

        private void OnDisable() => Restore();
    }
}
