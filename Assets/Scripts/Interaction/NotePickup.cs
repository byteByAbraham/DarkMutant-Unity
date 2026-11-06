using UnityEngine;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    public sealed class NotePickup : Interactable
    {
        [Header("Documento")]
        [SerializeField] private string noteId = "note.cabin.01";
        [SerializeField] private string noteTitle = "Nota antigua";
        [TextArea(5, 16)] [SerializeField] private string noteBody = "Un documento que cuenta parte de la historia.";
        [SerializeField] private string objectiveAfterPickup;
        [SerializeField] private bool hideAfterPickup = true;

        private Renderer[] renderersCache;
        private Collider[] collidersCache;
        private bool collected;

        public override string Prompt => collected ? string.Empty : "Leer documento";

        private void Awake()
        {
            renderersCache = GetComponentsInChildren<Renderer>(true);
            collidersCache = GetComponentsInChildren<Collider>(true);
        }

        private void OnEnable() => GameProgress.Restored += Refresh;
        private void Start() => Refresh();
        private void OnDisable() => GameProgress.Restored -= Refresh;

        private void Refresh()
        {
            collected = GameProgress.HasNote(noteId) || GameProgress.HasFlag(GameProgress.PickupFlag(noteId));
            if (!hideAfterPickup) return;
            foreach (Renderer r in renderersCache) if (r != null) r.enabled = !collected;
            foreach (Collider c in collidersCache) if (c != null) c.enabled = !collected;
        }

        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = collected ? "Este documento ya fue recogido." : null;
            return !collected;
        }

        public override void Interact(PlayerRig player)
        {
            if (player == null || collected || string.IsNullOrWhiteSpace(noteId)) return;
            if (!GameProgress.AddNote(new ArchiveEntry(noteId, noteTitle, noteBody))) return;
            GameProgress.SetFlag(GameProgress.PickupFlag(noteId));
            GameEvents.ShowReader(noteTitle, noteBody);
            if (!string.IsNullOrWhiteSpace(objectiveAfterPickup)) GameProgress.SetObjective(objectiveAfterPickup);
            Refresh();
        }
    }
}
