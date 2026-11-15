using UnityEngine;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    public sealed class NotePickup : Interactable
    {
        [Header("Documento")]
        [SerializeField] private string noteId = "note.cabin.01";
        [SerializeField] private string noteTitle = "Nota antigua";
        [Header("Vista de examen")]
        [Tooltip("Opcional. Vacío: utiliza las mallas de esta nota en la escena.")]
        [SerializeField] private GameObject inspectionModel;
        [TextArea] [SerializeField] private string inspectionDescription;
        [SerializeField] private Vector3 inspectionRotation = new Vector3(0, 180, 0);
        [TextArea(5, 16)] [SerializeField] private string noteBody = "Un documento que cuenta parte de la historia.";
        [SerializeField] private string objectiveAfterPickup;
        [SerializeField] private bool hideAfterPickup = true;

        private Renderer[] renderersCache;
        private Collider[] collidersCache;
        

        public override string Prompt => "Inspeccionar documento";

        // Las notas permanecen en el escenario: no se recogen ni se archivan.
        // Solo se registra que se inspeccionaron, para permitir objetivos y guardado.
        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = null;
            return player != null;
        }

        public override void Interact(PlayerRig player)
        {
            if (player == null) return;
            GameEvents.ShowReader(new InspectionContent { title = noteTitle, description = inspectionDescription,
                documentText = noteBody, model = inspectionModel != null ? inspectionModel : gameObject, rotation = inspectionRotation });
            if (!string.IsNullOrWhiteSpace(noteId))
                GameProgress.SetFlag(GameProgress.NoteReadFlag(noteId));
            if (!string.IsNullOrWhiteSpace(objectiveAfterPickup))
                GameProgress.SetObjective(objectiveAfterPickup);
        }

    }
}
