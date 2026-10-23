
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
            Debug.Log("You interacted with: " + objectName);
        }
    }
}
