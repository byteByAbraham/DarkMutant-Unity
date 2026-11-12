using UnityEngine;

namespace DarkMutant
{
    /// <summary>Marca el collider del suelo para seleccionar su audio de pasos.</summary>
    [DisallowMultipleComponent]
    public sealed class FootstepSurface : MonoBehaviour
    {
        public enum SurfaceType { Dirt, Wood, Concrete }

        [SerializeField] private SurfaceType surfaceType = SurfaceType.Wood;
        public SurfaceType Type => surfaceType;
    }
}
