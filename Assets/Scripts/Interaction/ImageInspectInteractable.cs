using UnityEngine;

namespace DarkMutant
{
    /// <summary>Imagen inspeccionable. No recoge ni guarda el objeto.</summary>
    [DisallowMultipleComponent]
    public sealed class ImageInspectInteractable : Interactable
    {
        [SerializeField] private Sprite inspectionImage;
        [Header("Vista de examen")]
        [Tooltip("Opcional. Vacío: utiliza las mallas de esta imagen en la escena.")]
        [SerializeField] private GameObject inspectionModel;
        [TextArea] [SerializeField] private string inspectionDescription;
        [SerializeField] private Vector3 inspectionRotation;
        [SerializeField] private string imageTitle = "Fotografia";
        [SerializeField] private string imageId = "image.world.01";
        [SerializeField] private bool recordInspection = true;
        public override string Prompt => "Inspeccionar imagen";

        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = null;
            return player != null;
        }
        public override void Interact(PlayerRig player)
        {
            if (player == null) return;
            if (!ImageInspectionUI.Show(new InspectionContent { title = imageTitle, description = inspectionDescription,
                image = inspectionImage, model = inspectionModel != null ? inspectionModel : gameObject, rotation = inspectionRotation })) return;
            if (recordInspection && !string.IsNullOrWhiteSpace(imageId))
                GameProgress.SetFlag("image.viewed:" + imageId);
        }
    }
}
