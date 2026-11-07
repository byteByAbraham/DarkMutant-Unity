using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>
    /// Al abrirse el panel de pausa selecciona la primera opción para poder navegar con teclado o mando
    /// (flechas / W S + Intro). Funciona con el juego pausado (Time.timeScale = 0).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PauseMenuNavigator : MonoBehaviour
    {
        [SerializeField] private Button firstSelected;

        public void Configure(Button first) { firstSelected = first; }

        private void OnEnable()
        {
            StartCoroutine(SelectFirst());
        }

        private IEnumerator SelectFirst()
        {
            yield return null; // espera un fotograma para que el EventSystem esté listo
            EventSystem es = EventSystem.current;
            if (es == null || firstSelected == null || !firstSelected.IsInteractable()) yield break;
            if (!firstSelected.gameObject.activeInHierarchy) yield break;
            es.SetSelectedGameObject(firstSelected.gameObject);
        }
    }
}
