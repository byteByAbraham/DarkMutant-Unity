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
        [Header("Candado numerico (opcional)")]
        [SerializeField] private bool requiresCode;
        [SerializeField] private string codeLockedMessage = "La puerta tiene un candado numerico.";

        [Header("Suministro electrico (opcional)")]
        [SerializeField] private bool requiresPower;
        [Tooltip("IDs de generadores necesarios para abrir esta puerta. Deben coincidir con GeneratorInteractable.")]
        [SerializeField] private string[] requiredGeneratorIds = new string[0];
        [SerializeField] private string noPowerMessage = "Sin energia. Activa los generadores.";

        [Header("Progresión opcional")]
        [SerializeField] private string objectiveAfterFirstOpen;
        [SerializeField] private float noiseRadius = 0f;

        [Header("Sonidos de puerta")]
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;
        [SerializeField, Range(0f, 1f)] private float doorVolume = 0.85f;
        [Tooltip("Velocidad del sonido al abrir. 1 = original; mas de 1 = mas rapido y agudo.")]
        [SerializeField, Range(0.5f, 2f)] private float openPitch = 1f;
        [Tooltip("Velocidad del sonido al cerrar. 1 = original; mas de 1 = mas rapido y agudo.")]
        [SerializeField, Range(0.5f, 2f)] private float closePitch = 1f;

        private Quaternion closedRotation;
        private bool isOpen;
        private bool initialized;
        private AudioSource doorAudioSource;

        public override string Prompt => isOpen ? "Cerrar puerta" : (IsLocked ? "Abrir puerta (cerrada)" : "Abrir puerta");
        private string Id => GameProgress.ResolveId(this, doorId, "door");
        public bool IsOpen => isOpen;
        private bool NeedsMechanicalUnlock => (requiresKey || requiresCode) && !GameProgress.HasFlag(GameProgress.DoorUnlockedFlag(Id));
        public bool HasPower
        {
            get
            {
                if (!requiresPower) return true;
                if (requiredGeneratorIds == null || requiredGeneratorIds.Length == 0) return false;
                foreach (string generatorId in requiredGeneratorIds)
                    if (string.IsNullOrWhiteSpace(generatorId) ||
                        !GameProgress.HasFlag(GeneratorInteractable.ActiveFlag(generatorId))) return false;
                return true;
            }
        }
        public bool IsLocked => NeedsMechanicalUnlock || !HasPower;
        public string DoorId => Id;
        public bool RequiresCode => requiresCode;

        // El candado correcto habilita esta puerta; persiste en GameProgress.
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
            if (doorAudioSource != null) doorAudioSource.Stop();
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

        private void PlayDoorSound(AudioClip clip, float pitch)
        {
            // Una sola fuente por puerta: interrumpir el sonido anterior antes
            // de reproducir el clip correspondiente al nuevo estado.
            if (doorAudioSource != null)
                doorAudioSource.Stop();

            if (clip == null) return;

            if (doorAudioSource == null)
            {
                GameObject audioObject = new GameObject("DoorAudio");
                audioObject.transform.SetParent(hinge != null ? hinge : transform, false);
                audioObject.transform.localPosition = Vector3.zero;
                doorAudioSource = audioObject.AddComponent<AudioSource>();
                doorAudioSource.playOnAwake = false;
                doorAudioSource.loop = false;
                doorAudioSource.spatialBlend = 1f;
            }

            doorAudioSource.clip = clip;
            doorAudioSource.volume = doorVolume;
            doorAudioSource.pitch = pitch;
            doorAudioSource.Play();
        }

        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = null;
            if (!HasPower)
            {
                failMessage = noPowerMessage;
                return false;
            }
            if (!NeedsMechanicalUnlock) return true;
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
            if (!HasPower)
            {
                GameEvents.ShowMessage(noPowerMessage);
                return;
            }
            if (NeedsMechanicalUnlock)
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
            // El audio se dispara solo por la interacción exitosa del jugador,
            // nunca al restaurar el estado guardado o actualizar el progreso.
            PlayDoorSound(isOpen ? openClip : closeClip, isOpen ? openPitch : closePitch);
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
            doorVolume = Mathf.Clamp01(doorVolume);
            openPitch = Mathf.Clamp(openPitch, 0.5f, 2f);
            closePitch = Mathf.Clamp(closePitch, 0.5f, 2f);
            if (requiresPower && (requiredGeneratorIds == null || requiredGeneratorIds.Length == 0))
                Debug.LogWarning("[Dark Mutant] La puerta requiere energia pero no tiene IDs de generadores configurados.", this);
        }
#endif
    }
}