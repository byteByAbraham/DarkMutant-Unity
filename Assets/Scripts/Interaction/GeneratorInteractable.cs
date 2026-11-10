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
        [SerializeField] private string objectiveAfterActivation;
        [SerializeField, Min(0f)] private float noiseRadius = 8f;
        [SerializeField] private GameObject[] enabledWhenActive;
        [SerializeField] private GameObject[] disabledWhenActive;
        [Tooltip("Renderer que cambia de color segun el estado (opcional)")]
        [SerializeField] private Renderer statusRenderer;
        [SerializeField] private Color inactiveColor = new Color(.65f, .12f, .11f, 1f);
        [SerializeField] private Color activeColor = new Color(.10f, .65f, .35f, 1f);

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
        }

        private void Restore()
        {
            bool now = GameProgress.HasFlag(ActiveFlag(GeneratorId));
            if (active == now && block != null) return;
            active = now;
            if (enabledWhenActive != null)
                foreach (GameObject go in enabledWhenActive) if (go != null) go.SetActive(active);
            if (disabledWhenActive != null)
                foreach (GameObject go in disabledWhenActive) if (go != null) go.SetActive(!active);
            if (statusRenderer == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            statusRenderer.GetPropertyBlock(block);
            Color color = active ? activeColor : inactiveColor;
            block.SetColor("_BaseColor", color); // URP Lit
            block.SetColor("_Color", color);     // Standard/Unlit
            statusRenderer.SetPropertyBlock(block);
        }

        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = null;
            if (active) { failMessage = "Este generador ya esta encendido."; return false; }
            if ((!string.IsNullOrWhiteSpace(requiredKeyId) && !GameProgress.HasKey(requiredKeyId)) ||
                (!string.IsNullOrWhiteSpace(requiredProgressFlag) && !GameProgress.HasFlag(requiredProgressFlag)) ||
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
            if (!GameProgress.SetFlag(ActiveFlag(GeneratorId))) return;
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
            if (string.IsNullOrWhiteSpace(generatorId))
                Debug.LogWarning("[Dark Mutant] Asigna un generatorId unico.", this);
        }
#endif
    }
}
