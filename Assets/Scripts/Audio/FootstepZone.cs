using System.Collections.Generic;
using UnityEngine;

namespace DarkMutant
{
    /// <summary>
    /// Volumen invisible que fuerza el tipo de pisada sin alterar los colliders del escenario.
    /// Colocar en un GameObject VACIO con BoxCollider marcado Is Trigger.
    /// La consulta usa la posicion de los pies; no requiere Rigidbody ni OnTriggerEnter.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class FootstepZone : MonoBehaviour
    {
        [SerializeField] private FootstepSurface.SurfaceType surfaceType = FootstepSurface.SurfaceType.Wood;
        [SerializeField] private int priority = 0;

        private static readonly List<FootstepZone> ActiveZones = new List<FootstepZone>();
        private BoxCollider zoneCollider;

        private void Reset()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box != null) box.isTrigger = true;
        }

        private void Awake()
        {
            zoneCollider = GetComponent<BoxCollider>();
            if (zoneCollider != null && !zoneCollider.isTrigger)
                Debug.LogWarning("FootstepZone: el BoxCollider debe tener Is Trigger activado.", this);
        }

        private void OnEnable()
        {
            if (!ActiveZones.Contains(this)) ActiveZones.Add(this);
        }

        private void OnDisable() => ActiveZones.Remove(this);
        private void OnDestroy() => ActiveZones.Remove(this);

        public static bool TryGetSurface(Vector3 feetPosition, out FootstepSurface.SurfaceType surface)
        {
            surface = default;
            FootstepZone bestZone = null;
            int bestPriority = int.MinValue;

            for (int i = ActiveZones.Count - 1; i >= 0; i--)
            {
                FootstepZone zone = ActiveZones[i];
                if (zone == null)
                {
                    ActiveZones.RemoveAt(i);
                    continue;
                }

                if (!zone.isActiveAndEnabled || !zone.Contains(feetPosition)) continue;
                if (bestZone == null || zone.priority > bestPriority)
                {
                    bestZone = zone;
                    bestPriority = zone.priority;
                }
            }

            if (bestZone == null) return false;
            surface = bestZone.surfaceType;
            return true;
        }

        private bool Contains(Vector3 worldPoint)
        {
            if (zoneCollider == null) zoneCollider = GetComponent<BoxCollider>();
            if (zoneCollider == null || !zoneCollider.enabled || !zoneCollider.isTrigger) return false;

            Vector3 localPoint = zoneCollider.transform.InverseTransformPoint(worldPoint) - zoneCollider.center;
            Vector3 half = zoneCollider.size * 0.5f;
            return Mathf.Abs(localPoint.x) <= half.x &&
                   Mathf.Abs(localPoint.y) <= half.y &&
                   Mathf.Abs(localPoint.z) <= half.z;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetZones() => ActiveZones.Clear();

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.color = new Color(0.2f, 0.75f, 1f, 0.55f);
            Matrix4x4 oldMatrix = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(box.center, box.size);
            Gizmos.matrix = oldMatrix;
        }
#endif
    }
}
