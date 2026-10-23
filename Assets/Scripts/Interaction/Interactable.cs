
using UnityEngine;

namespace DarkMutant
{
    public class Interactable : MonoBehaviour
    {
        [Header("Object information")]
        [SerializeField] private string objectName = "Object";
        [SerializeField] protected string prompt = "Interactuar";

        public string ObjectName => objectName;

        public virtual string Prompt => prompt;

        public virtual bool CanInteract(
            PlayerRig player,
            out string failMessage)
        {
            failMessage = null;
            return true;
        }

        public virtual void Interact()
        {
            GameEvents.ShowMessage(
                "Has interactuado con: " + objectName
            );
        }

        public virtual void Interact(PlayerRig player)
        {
            Interact();
        }
    }
}
