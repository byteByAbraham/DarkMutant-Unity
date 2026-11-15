using System.Collections;
using UnityEngine;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    public sealed class GeneratorInteractable : Interactable
    {
        [Header("Identidad persistente (unica por generador)")]
        [SerializeField] private string generatorId = "generator.lab.01";
        [SerializeField] private string generatorName = "Generador";

        [Header("Requisitos opcionales")]
        [SerializeField] private string requiredKeyId;
        [Tooltip("ID del fusible necesario, por ejemplo fuse.world.lab01. Deja vacio si no requiere fusible.")]
        [SerializeField] private string requiredFuseId;
        [SerializeField] private string requiredProgressFlag;

        [Header("Respuesta")]
        [SerializeField] private string activatedMessage = "Generador encendido.";
        [SerializeField] private string missingRequirementMessage = "No puedes arrancar este generador todavia.";
        [Tooltip("Aviso al intentar activar el generador sin completar el paso de historia requerido.")]
        [SerializeField] private string missingProgressMessage = "Primero completa el objetivo pendiente antes de encender este generador.";
        [SerializeField] private string objectiveAfterActivation;
        [SerializeField, Min(0f)] private float noiseRadius = 8f;
        [SerializeField] private GameObject[] enabledWhenActive;
        [SerializeField] private GameObject[] disabledWhenActive;
        [Tooltip("Renderer que cambia de color segun el estado (opcional)")]
        [SerializeField] private Renderer statusRenderer;
        [SerializeField] private Color inactiveColor = new Color(.65f, .12f, .11f, 1f);
        [SerializeField] private Color activeColor = new Color(.10f, .65f, .35f, 1f);

        [Header("Audio del generador")]
        [Tooltip("Se reproduce una sola vez al activar el generador manualmente.")]
        [SerializeField] private AudioClip startupClip;
        [Tooltip("Se reproduce en bucle mientras el generador permanece encendido.")]
        [SerializeField] private AudioClip runningClip;
        [SerializeField, Range(0f, 1f)] private float audioVolume = 0.8f;
        [SerializeField, Range(0.5f, 2f)] private float startupPitch = 1f;
        [SerializeField, Range(0.5f, 2f)] private float runningPitch = 1f;
        [SerializeField, Min(1f)] private float audioMaxDistance = 18f;

        [Header("Balance del motor")]
        [SerializeField, Range(0f, 1f)] private float startupVolumeMultiplier = 1f;
        [SerializeField, Range(0f, 1f)] private float runningVolumeMultiplier = 0.65f;
        [SerializeField] private bool respectAmbientVolume = true;

        private AudioSource generatorAudio;
        private Coroutine startupRoutine;
        private bool activatingManually;
        private bool audioInitialized;
        private MaterialPropertyBlock block;
        private bool active;
        public string GeneratorId => GameProgress.ResolveId(this, generatorId, "generator");
        public bool IsActive => active;
        public static string ActiveFlag(string id) => "generator.active:" + id;
        public override string Prompt => active ? "Generador encendido" : "Activar " + generatorName;

        private void OnEnable()
        {
            GameProgress.Restored += Restore;
            GameProgress.Changed += Restore;
        }

        private void Start() => Restore();

        private void OnDisable()
        {
            GameProgress.Restored -= Restore;
            GameProgress.Changed -= Restore;
            StopGeneratorAudio();
            audioInitialized = false;
        }

        private void Restore()
        {
            bool now = GameProgress.HasFlag(ActiveFlag(GeneratorId));
            bool stateChanged = active != now;
            if (!stateChanged && block != null && audioInitialized)
            {
                if (now) GameProgress.ConsumeFuse(requiredFuseId);
                return;
            }

            active = now;
            if (enabledWhenActive != null)
                foreach (GameObject go in enabledWhenActive) if (go != null) go.SetActive(active);
            if (disabledWhenActive != null)
                foreach (GameObject go in disabledWhenActive) if (go != null) go.SetActive(!active);

            if (statusRenderer != null)
            {
                if (block == null) block = new MaterialPropertyBlock();
                statusRenderer.GetPropertyBlock(block);
                Color color = active ? activeColor : inactiveColor;
                block.SetColor("_BaseColor", color); // URP Lit
                block.SetColor("_Color", color);     // Standard/Unlit
                statusRenderer.SetPropertyBlock(block);
            }

            if (stateChanged || !audioInitialized)
            {
                // Al restaurar una partida NO reproducimos el arranque de nuevo.
                // Durante la activacion manual, Interact iniciara la secuencia completa.
                if (!active) StopGeneratorAudio();
                else if (!activatingManually) PlayRunningAudio();
                audioInitialized = true;
            }
            if (active) GameProgress.ConsumeFuse(requiredFuseId);
        }

        private AudioSource GetGeneratorAudio()
        {
            if (generatorAudio != null) return generatorAudio;
            // Fuente propia: no altera otros AudioSource que tenga este prefab.
            Transform child = transform.Find("GeneratorAudio_Runtime");
            if (child == null)
            {
                GameObject go = new GameObject("GeneratorAudio_Runtime");
                go.transform.SetParent(transform, false);
                child = go.transform;
            }
            generatorAudio = child.GetComponent<AudioSource>();
            if (generatorAudio == null) generatorAudio = child.gameObject.AddComponent<AudioSource>();
            generatorAudio.playOnAwake = false;
            generatorAudio.spatialBlend = 1f;
            generatorAudio.minDistance = 1.5f;
            // Distancia de atenuacion con silencio real al superar Max Distance.
            // En Logarithmic Rolloff, Max Distance no equivale a volumen cero.
            generatorAudio.rolloffMode = AudioRolloffMode.Custom;
            generatorAudio.maxDistance = Mathf.Max(1.5f, audioMaxDistance);
            generatorAudio.SetCustomCurve(AudioSourceCurveType.CustomRolloff,
                new AnimationCurve(
                    new Keyframe(0f, 1f),
                    new Keyframe(0.12f, 1f),
                    new Keyframe(0.4f, 0.4f),
                    new Keyframe(0.7f, 0.12f),
                    new Keyframe(1f, 0f)));
            return generatorAudio;
        }


        private float GetTargetAudioVolume(bool isRunning)
        {
            float stateMultiplier = isRunning ? runningVolumeMultiplier : startupVolumeMultiplier;
            float settingsMultiplier = respectAmbientVolume ? GameSettings.AmbientVolume : 1f;
            return Mathf.Clamp01(audioVolume * stateMultiplier * settingsMultiplier);
        }

        private void Update()
        {
            // Actualiza el volumen sin reiniciar el audio cuando se cambia Opciones.
            if (generatorAudio != null && generatorAudio.isPlaying)
                generatorAudio.volume = GetTargetAudioVolume(generatorAudio.loop);
        }

        private void StopGeneratorAudio()
        {
            if (startupRoutine != null)
            {
                StopCoroutine(startupRoutine);
                startupRoutine = null;
            }
            if (generatorAudio != null) generatorAudio.Stop();
        }

        private void PlayRunningAudio()
        {
            StopGeneratorAudio();
            if (runningClip == null || !active) return;
            AudioSource source = GetGeneratorAudio();
            source.clip = runningClip;
            source.loop = true;
            source.pitch = runningPitch;
            source.volume = GetTargetAudioVolume(source.loop);
            source.Play();
        }

        private void PlayActivationAudio()
        {
            StopGeneratorAudio();
            if (!active) return;
            if (startupClip == null) { PlayRunningAudio(); return; }

            AudioSource source = GetGeneratorAudio();
            source.clip = startupClip;
            source.loop = false;
            source.pitch = startupPitch;
            source.volume = GetTargetAudioVolume(source.loop);
            source.Play();
            startupRoutine = StartCoroutine(PlayMotorAfterStartup());
        }

        private IEnumerator PlayMotorAfterStartup()
        {
            // Usa la duracion real del clip (incluyendo ajustes de pitch).
            while (active && generatorAudio != null && generatorAudio.isPlaying)
                yield return null;

            startupRoutine = null;
            if (active && isActiveAndEnabled) PlayRunningAudio();
        }

        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = null;
            if (active) { failMessage = "Este generador ya esta encendido."; return false; }
            if (!string.IsNullOrWhiteSpace(requiredProgressFlag) && !GameProgress.HasFlag(requiredProgressFlag))
            {
                failMessage = missingProgressMessage;
                return false;
            }
            if ((!string.IsNullOrWhiteSpace(requiredKeyId) && !GameProgress.HasKey(requiredKeyId)) ||
                (!string.IsNullOrWhiteSpace(requiredFuseId) && !GameProgress.HasFuse(requiredFuseId)))
            {
                failMessage = missingRequirementMessage;
                return false;
            }
            return true;
        }

        public override void Interact(PlayerRig player)
        {
            if (player == null) return;
            if (!CanInteract(player, out string message))
            {
                if (!string.IsNullOrWhiteSpace(message)) GameEvents.ShowMessage(message);
                return;
            }
            // Changed se emite sincronicamente al guardar el flag; evitamos que
            // Restore inicie el motor antes de reproducir el arranque.
            activatingManually = true;
            bool activated = GameProgress.ActivateGenerator(GeneratorId, requiredFuseId);
            activatingManually = false;
            if (!activated) return;
            PlayActivationAudio();
            GameEvents.ShowMessage(activatedMessage);
            if (!string.IsNullOrWhiteSpace(objectiveAfterActivation))
                GameProgress.SetObjective(objectiveAfterActivation);
            if (noiseRadius > .1f)
                NoiseEmitter.Emit(transform.position, noiseRadius, NoiseKind.Other);
            Restore();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            noiseRadius = Mathf.Max(0f, noiseRadius);
            audioMaxDistance = Mathf.Max(1f, audioMaxDistance);
            if (string.IsNullOrWhiteSpace(generatorId))
                Debug.LogWarning("[Dark Mutant] Asigna un generatorId unico.", this);
        }
#endif
    }
}
