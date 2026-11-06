using UnityEngine;
using DarkMutant;

[ExecuteAlways]
public class NightSkyController : MonoBehaviour
{
    [Header("References")]
    public Material skyboxMaterial;
    public Light moonLight;

    [Header("Syncs")]
    public bool syncFog = true;
    [Range(0f, 0.2f)] public float fogDensity = 0.03f;
    public bool syncAmbient = true;
    [Range(0f, 1f)] public float ambientIntensity = 0.6f;
    public Color moonLightColor = new Color(0.45f, 0.55f, 0.85f);
    [Range(0f, 2f)] public float moonLightIntensity = 0.35f;

    [Header("Movement")]
    public float rotationSpeed = 0.5f;
    public bool animateRotation = true;

    [Header("Lightings")]
    public bool enableLightning = false;
    public Vector2 lightningInterval = new Vector2(8f, 25f);
    public float lightningStrength = 2.0f;
    public float lightningDuration = 0.25f;

    static readonly int MoonDirId = Shader.PropertyToID("_MoonDirection");
    static readonly int RotationId = Shader.PropertyToID("_Rotation");
    static readonly int ExposureId = Shader.PropertyToID("_Exposure");
    static readonly int HorizonId = Shader.PropertyToID("_HorizonColor");
    static readonly int ZenithId = Shader.PropertyToID("_ZenithColor");

    float rotation;
    float baseExposure = 1f;
    float nextLightning;
    float lightningTimer;

    void OnEnable()
    {
        if (skyboxMaterial != null)
        {
            RenderSettings.skybox = skyboxMaterial;
            baseExposure = skyboxMaterial.GetFloat(ExposureId);
            rotation = skyboxMaterial.GetFloat(RotationId);
        }
        ScheduleLightning();
        Apply();
    }

    void OnValidate()
    {
        Apply();
    }

    void Update()
    {
        if (skyboxMaterial == null) return;

        if (Application.isPlaying)
        {
            if (animateRotation)
            {
                rotation = (rotation + rotationSpeed * Time.deltaTime) % 360f;
                skyboxMaterial.SetFloat(RotationId, rotation);
            }
            UpdateLightning();
        }

        if (moonLight != null)
            AlignMoonLight();
    }

    void Apply()
    {
        if (skyboxMaterial == null) return;

        RenderSettings.skybox = skyboxMaterial;
        Color horizon = skyboxMaterial.GetColor(HorizonId);
        Color zenith = skyboxMaterial.GetColor(ZenithId);

        if (syncFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = horizon;
            RenderSettings.fogDensity = fogDensity;
        }

        if (syncAmbient)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(zenith, horizon, 0.5f) * ambientIntensity;
        }

        if (moonLight != null)
        {
            moonLight.type = LightType.Directional;
            moonLight.color = moonLightColor;
            moonLight.intensity = moonLightIntensity;
            AlignMoonLight();
        }
    }

    void AlignMoonLight()
    {
        Vector3 dir = skyboxMaterial.GetVector(MoonDirId);
        if (dir.sqrMagnitude < 0.0001f) return;
        moonLight.transform.rotation = Quaternion.LookRotation(-dir.normalized);
    }

    void ScheduleLightning()
    {
        nextLightning = Time.time + Random.Range(lightningInterval.x, lightningInterval.y);
    }

    void UpdateLightning()
    {
        // "Efectos reducidos" (accesibilidad) elimina los relámpagos.
        if (!enableLightning || GameSettings.ReducedEffects) { skyboxMaterial.SetFloat(ExposureId, baseExposure); return; }

        if (lightningTimer > 0f)
        {
            lightningTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(lightningTimer / lightningDuration);
            // Doble destello: parpadeo rápido
            float flicker = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f)) * t;
            skyboxMaterial.SetFloat(ExposureId, baseExposure + flicker * lightningStrength);
        }
        else
        {
            skyboxMaterial.SetFloat(ExposureId, baseExposure);
            if (Time.time >= nextLightning)
            {
                lightningTimer = lightningDuration;
                ScheduleLightning();
            }
        }
    }

    void OnDisable()
    {
        if (skyboxMaterial != null)
            skyboxMaterial.SetFloat(ExposureId, baseExposure);
    }
}
