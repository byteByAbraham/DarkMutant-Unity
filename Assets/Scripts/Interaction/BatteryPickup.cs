
using UnityEngine;

namespace DarkMutant
{
    public class BatteryPickup : Interactable
    {
        [Header("Battery configuration")]
        [SerializeField] private float rechargePercent = 40f;

        public override string Prompt => "Recoger pila";

        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = null;

            if (player == null || player.Flashlight == null)
            {
                failMessage = "No se puede recoger esta pila.";
                return false;
            }

            return true;
        }

        public override void Interact(PlayerRig player)
        {
            if (player == null || player.Flashlight == null) return;

            player.Flashlight.AddCharge(rechargePercent);
            GameEvents.ShowMessage($"Pila recogida (+{rechargePercent:0}% de batería).");
            gameObject.SetActive(false);
        }
    }
}
