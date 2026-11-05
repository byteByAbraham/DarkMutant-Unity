using UnityEngine;

namespace DarkMutant
{
    // Colocar en un GameObject con Collider y Is Trigger activado.
    // Activar tras entrar el jugador cuando cumple las condiciones opcionales.
    [RequireComponent(typeof(Collider))]
    public sealed class VictoryTrigger : MonoBehaviour
    {
        [Header("Condiciones opcionales")]
        [SerializeField] private string requiredProgressFlag = "";
        [SerializeField] private string requiredKeyId = "";
        [SerializeField] private bool disableAfterUse = true;
        private bool activated;

        private void Reset()
        {
            Collider trigger = GetComponent<Collider>();
            if (trigger != null) trigger.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (activated || other.GetComponentInParent<PlayerRig>() == null) return;
            if (!string.IsNullOrWhiteSpace(requiredProgressFlag) &&
                !GameProgress.HasFlag(requiredProgressFlag)) return;
            if (!string.IsNullOrWhiteSpace(requiredKeyId) &&
                !GameProgress.HasKey(requiredKeyId)) return;
            GameStateManager manager = GameStateManager.Instance;
            if (manager == null || manager.State != GameState.Playing) return;

            activated = true;
            manager.SetVictory();
            if (disableAfterUse) enabled = false;
        }
    }
}
