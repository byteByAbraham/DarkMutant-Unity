using UnityEngine;

namespace DarkMutant
{
    /// <summary>Imagen inspeccionable. No recoge ni guarda el objeto.</summary>
    [DisallowMultipleComponent]
    public sealed class ImageInspectInteractable : Interactable
    {
        [SerializeField] private Sprite inspectionImage;
        [SerializeField] private string imageTitle = "Fotografia";
        [SerializeField] private string imageId = "image.world.01";
        [SerializeField] private bool recordInspection = true;
        public override string Prompt => "Inspeccionar imagen";

        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = inspectionImage == null ? "No hay imagen asignada." : null;
            return player != null && inspectionImage != null;
        }
        public override void Interact(PlayerRig player)
        {
            if (player == null || inspectionImage == null) return;
            if (!ImageInspectionUI.Show(inspectionImage, imageTitle)) return;
            if (recordInspection && !string.IsNullOrWhiteSpace(imageId))
                GameProgress.SetFlag("image.viewed:" + imageId);
        }
    }
}
