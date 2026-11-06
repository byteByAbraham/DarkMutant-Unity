using UnityEngine;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ProgressionZone : MonoBehaviour
    {
        [SerializeField] private string milestoneFlag = "progress.demo.exit";
        [SerializeField] private string requiredFlag;
        [SerializeField] private string successMessage = "Has alcanzado la siguiente zona.";

        private void Reset()
        {
            Collider trigger = GetComponent<Collider>();
            if (trigger != null) trigger.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerRig>() == null) return;
            if (string.IsNullOrWhiteSpace(milestoneFlag)) return;
            if (!string.IsNullOrWhiteSpace(requiredFlag) && !GameProgress.HasFlag(requiredFlag)) return;
            if (!GameProgress.SetFlag(milestoneFlag)) return;
            if (!string.IsNullOrWhiteSpace(successMessage)) GameEvents.ShowMessage(successMessage);
        }
    }
}
