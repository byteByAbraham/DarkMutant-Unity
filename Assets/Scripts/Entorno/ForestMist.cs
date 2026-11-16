using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DarkMutant
{
    /// <summary>Nubes procedurales persistentes alrededor del jugador, sin texturas ni objetos por nube.</summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class ForestMist : MonoBehaviour
    {
        [Header("Referencias de la escena")]
        [SerializeField] private Transform followTarget;
        [SerializeField] private Camera renderCamera;
        [SerializeField] private Terrain ground;

        [Header("Aspecto")]
        [SerializeField] private Color tint = new Color(.18f, .23f, .25f, 1);
        [SerializeField, Range(0, .5f)] private float opacity = .3f;
        [SerializeField, Range(32, 256)] private int cloudCount = 144;
        [SerializeField, Min(15)] private float coverageRadius = 42;
        [SerializeField] private Vector2 cloudSize = new Vector2(9, 17);
        [SerializeField, Range(.1f, .6f)] private float heightRatio = .23f;
        [SerializeField] private Vector2 groundHeight = new Vector2(.45f, 1.8f);
        [SerializeField, Min(.1f)] private float softDistance = 1.25f;
        [SerializeField, Min(0)] private float nearFadeDistance = 1.2f;

        [Header("Movimiento")]
        [SerializeField] private Vector2 windDirection = new Vector2(1, .3f);
        [SerializeField, Range(0, 2)] private float windSpeed = .3f;
        [SerializeField, Range(0, 1)] private float turbulence = .18f;
        [SerializeField, Range(0, .2f)] private float shapeSpeed = .045f;
        [SerializeField, Range(1, 10)] private float noiseScale = 3.2f;
        [SerializeField] private Vector2 lifetime = new Vector2(45, 85);
        [SerializeField, Min(.1f)] private float fadeSeconds = 7;
        [SerializeField] private int randomSeed = 417;

        [Header("Interiores y rendimiento")]
        [Tooltip("Usa las mismas zonas interiores que la lluvia; mantiene despejadas las cabañas y el laboratorio.")]
        [SerializeField] private bool respectShelters = true;
        [SerializeField, Min(.1f)] private float shelterFadeDistance = 2;
        [Header("Vista previa")]
        [SerializeField] private bool previewInEditor = true;

        private struct Cloud
        {
            public Vector3 position;
            public float age, duration, size, phase, height, floor, shelter;
        }

        private ParticleSystem system;
        private ParticleSystemRenderer mistRenderer;
        private MaterialPropertyBlock properties;
        private ParticleSystem.Particle[] particles;
        private Cloud[] clouds;
        private BoxCollider[] shelters;
        private System.Random random;
        private Vector3 previousAnchor;
        private float clock, terrainTimer, resolveTimer;
        private bool configurationDirty = true;
#if UNITY_EDITOR
        private double lastEditorUpdate;
#endif

        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int DriftId = Shader.PropertyToID("_DriftTime");
        private static readonly int ParticleId = Shader.PropertyToID("_ParticleMode");
        private static readonly int NoiseId = Shader.PropertyToID("_NoiseScale");
        private static readonly int SoftId = Shader.PropertyToID("_SoftDistance");
        private static readonly int NearId = Shader.PropertyToID("_NearFadeDistance");

        private void OnEnable()
        {
            system = GetComponent<ParticleSystem>();
            mistRenderer = GetComponent<ParticleSystemRenderer>();
            properties = new MaterialPropertyBlock();
            random = new System.Random(randomSeed);
            var zones = FindObjectsByType<WeatherShelterZone>();
            shelters = new BoxCollider[zones.Length];
            for (int i = 0; i < zones.Length; i++) shelters[i] = zones[i].GetComponent<BoxCollider>();
            configurationDirty = true;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= UpdateEditor;
            UnityEditor.EditorApplication.update += UpdateEditor;
            lastEditorUpdate = UnityEditor.EditorApplication.timeSinceStartup;
#endif
        }

        private void Configure()
        {
            configurationDirty = false;
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.prewarm = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.simulationSpeed = 0;
            main.useUnscaledTime = false;
            main.maxParticles = Mathf.Clamp(cloudCount, 32, 256);
            main.startSpeed = 0;
            main.startSize3D = true;
            main.startLifetime = 100000;
            var emission = system.emission; emission.enabled = false;
            var shape = system.shape; shape.enabled = false;
            var velocity = system.velocityOverLifetime; velocity.enabled = false;
            var forces = system.forceOverLifetime; forces.enabled = false;
            var noise = system.noise; noise.enabled = false;
            var sizes = system.sizeOverLifetime; sizes.enabled = false;
            var colors = system.colorOverLifetime; colors.enabled = false;
            var rotation = system.rotationOverLifetime; rotation.enabled = false;
            var collision = system.collision; collision.enabled = false;
            var trails = system.trails; trails.enabled = false;
            if (mistRenderer != null)
            {
                mistRenderer.renderMode = ParticleSystemRenderMode.Billboard;
                mistRenderer.alignment = ParticleSystemRenderSpace.View;
                mistRenderer.sortMode = ParticleSystemSortMode.Distance;
                mistRenderer.shadowCastingMode = ShadowCastingMode.Off;
                mistRenderer.receiveShadows = false;
                mistRenderer.enableGPUInstancing = false;
                mistRenderer.allowRoll = false;
                mistRenderer.maxParticleSize = .8f;
            }
            if (Application.isPlaying && renderCamera != null)
            {
                renderCamera.depthTextureMode |= DepthTextureMode.Depth;
                var data = renderCamera.GetComponent<UniversalAdditionalCameraData>();
                if (data != null) data.requiresDepthTexture = true;
            }
            clouds = null;
        }

        private float RandomRange(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        private Vector3 Anchor => followTarget != null ? followTarget.position : transform.position;

        private float GroundAt(Vector3 point)
        {
            if (ground != null && ground.terrainData != null)
            {
                Vector3 local = point - ground.transform.position;
                Vector3 size = ground.terrainData.size;
                if (local.x >= 0 && local.z >= 0 && local.x <= size.x && local.z <= size.z)
                    return ground.SampleHeight(point) + ground.transform.position.y;
            }
            return Anchor.y;
        }

        private float ShelterAt(Vector3 position, float size)
        {
            if (!respectShelters || shelters == null) return 1;
            float visibility = 1;
            foreach (BoxCollider area in shelters)
            {
                if (area == null || !area.enabled || !area.gameObject.activeInHierarchy) continue;
                float distance = Vector3.Distance(position, area.ClosestPoint(position));
                float edge = size * .5f;
                visibility = Mathf.Min(visibility, Mathf.SmoothStep(0, 1,
                    Mathf.InverseLerp(edge, edge + shelterFadeDistance, distance)));
            }
            return visibility;
        }

        private void Spawn(int index, bool prewarm)
        {
            float angle = RandomRange(0, Mathf.PI * 2);
            float radius = prewarm ? Mathf.Sqrt(RandomRange(0, 1)) * coverageRadius : RandomRange(.72f, 1) * coverageRadius;
            var c = new Cloud();
            c.position = Anchor + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
            c.floor = GroundAt(c.position);
            c.height = RandomRange(groundHeight.x, groundHeight.y);
            c.position.y = c.floor + c.height;
            c.duration = RandomRange(lifetime.x, lifetime.y);
            c.age = prewarm ? RandomRange(0, c.duration) : 0;
            c.size = RandomRange(cloudSize.x, cloudSize.y);
            c.phase = RandomRange(0, Mathf.PI * 2);
            c.shelter = ShelterAt(c.position, c.size);
            clouds[index] = c;
        }

        private void LateUpdate()
        {
            if (Application.isPlaying) Simulate(Time.deltaTime);
        }

        private void Simulate(float dt)
        {
            if (system == null) return;
            if (followTarget == null && Time.unscaledTime >= resolveTimer)
            {
                resolveTimer = Time.unscaledTime + 1;
                if (PlayerRig.Instance != null) followTarget = PlayerRig.Instance.transform;
            }
            if (configurationDirty) Configure();
            bool reduced = GameSettings.ReducedEffects;
            int count = reduced ? Mathf.Max(32, cloudCount / 3) : Mathf.Clamp(cloudCount, 32, 256);
            if (clouds == null || clouds.Length != count)
            {
                clouds = new Cloud[count]; particles = new ParticleSystem.Particle[count];
                for (int i = 0; i < count; i++) Spawn(i, true);
                system.Play(); previousAnchor = Anchor;
            }
            if ((Anchor - previousAnchor).sqrMagnitude > coverageRadius * coverageRadius)
                for (int i = 0; i < count; i++) Spawn(i, true);
            previousAnchor = Anchor;
            transform.position = Anchor;
            clock += dt;
            terrainTimer += dt;
            bool updateTerrain = terrainTimer >= .5f;
            if (updateTerrain) terrainTimer = 0;
            Vector2 wind = windDirection.sqrMagnitude > .001f ? windDirection.normalized : Vector2.right;
            for (int i = 0; i < count; i++)
            {
                var c = clouds[i]; c.age += dt;
                c.position.x += (wind.x * windSpeed + Mathf.Sin(clock * .13f + c.phase) * turbulence) * dt;
                c.position.z += (wind.y * windSpeed + Mathf.Cos(clock * .11f + c.phase) * turbulence) * dt;
                Vector3 delta = c.position - Anchor;
                if (c.age >= c.duration || delta.x * delta.x + delta.z * delta.z > coverageRadius * coverageRadius * 1.1f)
                { Spawn(i, false); c = clouds[i]; }
                if (updateTerrain)
                {
                    c.floor = GroundAt(c.position);
                    c.shelter = ShelterAt(c.position, c.size);
                }
                c.position.y = Mathf.Lerp(c.position.y, c.floor + c.height + Mathf.Sin(clock * .18f + c.phase) * .12f, 1 - Mathf.Exp(-dt * 2));
                float fade = Mathf.SmoothStep(0, 1, Mathf.Clamp01(c.age / fadeSeconds)) *
                    Mathf.SmoothStep(0, 1, Mathf.Clamp01((c.duration - c.age) / fadeSeconds));
                particles[i].position = c.position;
                particles[i].startSize3D = new Vector3(c.size, c.size * heightRatio, 1);
                particles[i].rotation = Mathf.Sin(c.phase) * 9;
                particles[i].startColor = new Color(1, 1, 1, fade * c.shelter * (.65f + .2f * Mathf.Sin(c.phase)));
                particles[i].startLifetime = particles[i].remainingLifetime = 100000;
                clouds[i] = c;
            }
            system.SetParticles(particles, count);
            if (mistRenderer != null)
            {
                mistRenderer.GetPropertyBlock(properties);
                Color color = tint; color.a = opacity * (reduced ? .6f : 1);
                properties.SetColor(ColorId, color);
                properties.SetFloat(ParticleId, 1);
                properties.SetFloat(DriftId, clock * shapeSpeed);
                properties.SetFloat(NoiseId, noiseScale);
                properties.SetFloat(SoftId, softDistance);
                properties.SetFloat(NearId, nearFadeDistance);
                mistRenderer.SetPropertyBlock(properties);
            }
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= UpdateEditor;
#endif
            if (system != null) system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            clouds = null;
            if (mistRenderer != null) mistRenderer.SetPropertyBlock(null);
        }

#if UNITY_EDITOR
        private void UpdateEditor()
        {
            if (Application.isPlaying || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode ||
                UnityEditor.EditorApplication.isCompiling || !isActiveAndEnabled) return;
            if (!previewInEditor)
            {
                if (system != null && system.particleCount > 0)
                {
                    system.Clear(); clouds = null;
                    UnityEditor.SceneView.RepaintAll();
                }
                return;
            }
            double now = UnityEditor.EditorApplication.timeSinceStartup;
            if (now - lastEditorUpdate < .05) return;
            float dt = Mathf.Min((float)(now - lastEditorUpdate), .05f);
            lastEditorUpdate = now;
            Simulate(dt);
            UnityEditor.SceneView.RepaintAll();
        }
#endif

        private void OnValidate()
        {
            cloudCount = Mathf.Clamp(cloudCount, 32, 256);
            coverageRadius = Mathf.Max(15, coverageRadius);
            cloudSize.x = Mathf.Max(1, cloudSize.x); cloudSize.y = Mathf.Max(cloudSize.x, cloudSize.y);
            lifetime.x = Mathf.Max(5, lifetime.x); lifetime.y = Mathf.Max(lifetime.x, lifetime.y);
            groundHeight.y = Mathf.Max(groundHeight.x, groundHeight.y);
            fadeSeconds = Mathf.Max(.1f, fadeSeconds);
            shelterFadeDistance = Mathf.Max(.1f, shelterFadeDistance);
            configurationDirty = true;
        }
    }
}
