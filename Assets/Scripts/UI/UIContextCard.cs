using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    /// <summary>La tarjeta sigue la visibilidad del texto controlado por los sistemas existentes.</summary>
    public sealed class UIContextCard : MonoBehaviour
    {
        [SerializeField] private Graphic[] decoration = new Graphic[0];
        public void Configure(params Graphic[] graphics)
        {
            decoration = graphics;
            SetVisible(isActiveAndEnabled);
        }
        private void OnEnable() => SetVisible(true);
        private void OnDisable() => SetVisible(false);
        private void SetVisible(bool visible)
        {
            foreach (Graphic graphic in decoration) if (graphic != null) graphic.enabled = visible;
        }
    }
}
