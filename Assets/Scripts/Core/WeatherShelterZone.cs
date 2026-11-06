using UnityEngine;

namespace DarkMutant
{
    /// <summary>
    /// Volumen interior en el que la lluvia no afecta al jugador ni a la vision exterior.
    /// Usa un BoxCollider trigger; funciona tambien con cajas rotadas.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class WeatherShelterZone : MonoBehaviour
    {
        private BoxCollider area;

        private void Awake()
        {
            area = GetComponent<BoxCollider>();
        }

        private void Reset()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            box.isTrigger = true;
        }

        private void OnEnable() => WeatherState.Register(this);
        private void OnDisable() => WeatherState.Unregister(this);

        public bool Contains(Vector3 worldPoint)
        {
            if (area == null) area = GetComponent<BoxCollider>();
            if (area == null || !area.enabled) return false;

            // Transform.InverseTransformPoint permite comparar incluso con rotacion y escala.
            Vector3 local = transform.InverseTransformPoint(worldPoint) - area.center;
            Vector3 half = area.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x &&
                   Mathf.Abs(local.y) <= half.y &&
                   Mathf.Abs(local.z) <= half.z;
        }
    }
}
