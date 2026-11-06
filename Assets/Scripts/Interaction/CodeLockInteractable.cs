using UnityEngine;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    public sealed class CodeLockInteractable : Interactable
    {
        [SerializeField] private DoorInteractable targetDoor;
        [Tooltip("Exactamente 4 digitos, incluyendo ceros iniciales.")]
        [SerializeField] private string correctCode = "1981";
        [SerializeField] private CodeLockCanvas codeLockCanvas;
        [SerializeField] private string objectiveAfterUnlock = "Entra por la puerta desbloqueada.";
        [SerializeField] private string alreadyUnlockedMessage = "El candado ya esta abierto.";

        public override string Prompt => IsUnlocked ? "Candado abierto" : "Introducir codigo";
        public bool IsUnlocked => targetDoor != null && !targetDoor.IsLocked;

        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = null;
            if (targetDoor == null) { failMessage = "Este candado no tiene una puerta asignada."; return false; }
            if (codeLockCanvas == null) { failMessage = "Falta configurar el panel de codigo."; return false; }
            return true;
        }

        public override void Interact(PlayerRig player)
        {
            if (IsUnlocked) { GameEvents.ShowMessage(alreadyUnlockedMessage); return; }
            if (codeLockCanvas == null) { GameEvents.ShowMessage("El panel de codigo no esta disponible."); return; }
            codeLockCanvas.Open(this);
        }

        public bool Submit(string candidate)
        {
            if (targetDoor == null || string.IsNullOrEmpty(correctCode) || candidate != correctCode) return false;
            targetDoor.UnlockByCode();
            if (!string.IsNullOrWhiteSpace(objectiveAfterUnlock)) GameProgress.SetObjective(objectiveAfterUnlock);
            return true;
        }

        private void OnValidate()
        {
            if (correctCode == null || correctCode.Length != 4 ||
                !System.Text.RegularExpressions.Regex.IsMatch(correctCode, "^[0-9]{4}$"))
                Debug.LogWarning("[Dark Mutant] El codigo debe tener cuatro digitos (0000-9999).", this);
        }
    }
}
