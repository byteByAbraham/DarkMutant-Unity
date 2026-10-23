
using UnityEngine;

namespace DarkMutant
{
    public class Interactable : MonoBehaviour
    {
        [Header("Object information")]
        [SerializeField] private string objectName = "Object";

        public string ObjectName => objectName;


        public virtual void Interact()
        {
            GameEvents.ShowMessage("You interacted with: " + objectName);
        }

    }
}
