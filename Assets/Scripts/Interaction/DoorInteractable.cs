using UnityEngine;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    public sealed class DoorInteractable : Interactable
    {
        [Header("Identidad persistente (única por puerta)")]
        [SerializeField] private string doorId = "door.cabin.entrance";

        [Header("Bisagra y movimiento")]
        [Tooltip("Transform con la bisagra en su pivote. Debe contener el collider de la hoja como hijo.")]
        [SerializeField] private Transform hinge;
        [SerializeField] private float openAngle = 95f;
        [SerializeField, Min(1f)] private float rotationSpeed = 160f;

        [Header("Cerradura")]
        [SerializeField] private bool requiresKey;
        [SerializeField] private string requiredKeyId = "key.cabin";
        [SerializeField] private string lockedMessage = "La puerta está cerrada. Necesitas una llave.";
        [SerializeField] private string unlockedMessage = "Has desbloqueado la puerta.";
        [Header("Etapa 11B - candado numerico opcional")]
        [SerializeField] private bool requiresCode;
        [SerializeField] private string codeLockedMessage = "La puerta tiene un candado numerico.";

        [Header("Progresión opcional")]
        [SerializeField] private string objectiveAfterFirstOpen;
        [SerializeField] private float noiseRadius = 0f;

        private Quaternion closedRotation;
        private bool isOpen;
        private bool initialized;

        public override string Prompt => isOpen ? "Cerrar puerta" : (IsLocked ? "Abrir puerta (cerrada)" : "Abrir puerta");
        private string Id => GameProgress.ResolveId(this, doorId, "door");
        public bool IsOpen => isOpen;
        public bool IsLocked => (requiresKey || requiresCode) && !GameProgress.HasFlag(GameProgress.DoorUnlockedFlag(Id));
        public string DoorId => Id;
        public bool RequiresCode => requiresCode;

        /// <summary>El candado correcto habilita esta puerta; persiste en GameProgress.</summary>
        public void UnlockByCode()
        {
            if (!requiresCode) return;
            if (GameProgress.SetFlag(GameProgress.DoorUnlockedFlag(Id)))
                GameEvents.ShowMessage(unlockedMessage);
        }

        private void Awake()
        {
            if (hinge == null) hinge = transform;
            closedRotation = hinge.localRotation;
            initialized = true;
            if (string.IsNullOrWhiteSpace(doorId))
                Debug.LogWarning("[Dark Mutant] Se recomienda asignar un doorId único en " + name, this);
        }

        private void OnEnable()
        {
            GameProgress.Restored += RestoreFromProgress;
            // También al empezar una escena después de cargar una partida.
            GameProgress.Changed += OnProgressChanged;
        }

        private void Start() => RestoreFromProgress();

        private void OnDisable()
        {
            GameProgress.Restored -= RestoreFromProgress;
            GameProgress.Changed -= OnProgressChanged;
        }

        private void OnProgressChanged()
        {
            // Si se restaura/borra el flag de apertura por otra mecánica, sincronizar.
            if (!initialized) return;
            bool desired = GameProgress.HasFlag(GameProgress.DoorOpenFlag(Id));
            if (isOpen != desired) isOpen = desired;
        }

        private void RestoreFromProgress()
        {
            if (!initialized || hinge == null) return;
            bool hasSavedState = GameProgress.HasFlag(GameProgress.DoorOpenFlag(Id));
            isOpen = hasSavedState;
            // La posición al restaurar un checkpoint es inmediata.
            hinge.localRotation = RotationFor(isOpen);
        }

        private Quaternion RotationFor(bool open) => closedRotation * Quaternion.Euler(0f, open ? openAngle : 0f, 0f);

        private void Update()
        {
            if (!initialized || hinge == null) return;
            hinge.localRotation = Quaternion.RotateTowards(hinge.localRotation, RotationFor(isOpen), rotationSpeed * Time.deltaTime);
        }

        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = null;
            if (!IsLocked) return true;
            if (requiresCode)
            {
                failMessage = codeLockedMessage;
                return false;
            }
            if (GameProgress.HasKey(requiredKeyId)) return true;
            failMessage = lockedMessage;
            return false;
        }

        public override void Interact(PlayerRig player)
        {
            if (player == null) return;
            if (IsLocked)
            {
                if (requiresCode)
                {
                    GameEvents.ShowMessage(codeLockedMessage);
                    return;
                }
                if (!GameProgress.HasKey(requiredKeyId))
                {
                    GameEvents.ShowMessage(lockedMessage);
                    return;
                }
                GameProgress.SetFlag(GameProgress.DoorUnlockedFlag(Id));
                GameEvents.ShowMessage(unlockedMessage);
            }
            isOpen = !isOpen;
            string openFlag = GameProgress.DoorOpenFlag(Id);
            if (isOpen) GameProgress.SetFlag(openFlag);
            else GameProgress.ClearFlag(openFlag);
            if (isOpen && !string.IsNullOrWhiteSpace(objectiveAfterFirstOpen))
                GameProgress.SetObjective(objectiveAfterFirstOpen);
            if (noiseRadius > 0.1f) NoiseEmitter.Emit(transform.position, noiseRadius, NoiseKind.Other);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            rotationSpeed = Mathf.Max(1f, rotationSpeed);
            noiseRadius = Mathf.Max(0f, noiseRadius);
        }
#endif
    }
}