using UnityEngine;

namespace DarkMutant
{

    public sealed class DocumentoInspeccionable : Interactable
    {
        [Header("Documento")]
        [SerializeField] private string documentId = "note.world.cabin01";
        [SerializeField] private string documentTitle = "Nota";
        [Header("Vista de examen")]
        [Tooltip("Opcional. Vacío: utiliza las mallas de este documento en la escena.")]
        [SerializeField] private GameObject inspectionModel;
        [TextArea] [SerializeField] private string inspectionDescription;
        [SerializeField] private Vector3 inspectionRotation = new Vector3(0, 180, 0);
        [Tooltip("Imagen que se ve al inspeccionar (Texture Type: Sprite).")]
        [SerializeField] private Sprite documentImage;
        [Tooltip("Texto que aparece en el inventario de notas.")]
        [TextArea(3, 10)] [SerializeField] private string transcription;
        [SerializeField] private bool saveToInventory = true;
        [SerializeField] private string objectiveAfterRead;
        [SerializeField] private string promptText = "Leer";

        public override string Prompt => promptText + " " + documentTitle.ToLower();

        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = null;
            return player != null;
        }

        public override void Interact(PlayerRig player)
        {
            if (player == null) return;

            var content = new InspectionContent { title = documentTitle, description = inspectionDescription,
                documentText = transcription, image = documentImage,
                model = inspectionModel != null ? inspectionModel : gameObject, rotation = inspectionRotation };
            if (documentImage == null || !ImageInspectionUI.Show(content)) GameEvents.ShowReader(content);

            if (!string.IsNullOrWhiteSpace(documentId))
            {
                if (saveToInventory && !GameProgress.HasNote(documentId))
                    GameProgress.AddNote(new ArchiveEntry(documentId, documentTitle, transcription));
                GameProgress.SetFlag(GameProgress.NoteReadFlag(documentId));
            }
            if (!string.IsNullOrWhiteSpace(objectiveAfterRead))
                GameProgress.SetObjective(objectiveAfterRead);
        }
    }
}
