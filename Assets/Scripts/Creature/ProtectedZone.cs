using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace DarkMutant
{
    [RequireComponent(typeof(Collider))]
    public class ProtectedZone : MonoBehaviour
    {
        private static readonly List<ProtectedZone> Zones = new List<ProtectedZone>();

        [Header("Navigation")]
        [Tooltip("Añade un NavMeshObstacle con carving para que la criatura no pueda trazar rutas al interior.")]
        [SerializeField] private bool blockCreatureNavigation = true;

        private Collider zoneCollider;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Awake()
        {
            zoneCollider = GetComponent<Collider>();

            if (blockCreatureNavigation)
                SetupNavMeshObstacle();
        }

        private void OnEnable()
        {
            if (!Zones.Contains(this)) Zones.Add(this);
        }

        private void OnDisable()
        {
            Zones.Remove(this);
        }

        private void SetupNavMeshObstacle()
        {
            if (GetComponent<NavMeshObstacle>() != null) return;

            NavMeshObstacle obstacle = gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.carving = true;

            BoxCollider box = zoneCollider as BoxCollider;

            if (box != null)
            {
                obstacle.center = box.center;
                obstacle.size = box.size;
            }
            else
            {
                // Cualquier otro collider: se usa su caja envolvente convertida a espacio local.
                Bounds bounds = zoneCollider.bounds;
                Vector3 scale = transform.lossyScale;

                obstacle.center = transform.InverseTransformPoint(bounds.center);
                obstacle.size = new Vector3(
                    scale.x != 0f ? bounds.size.x / Mathf.Abs(scale.x) : bounds.size.x,
                    scale.y != 0f ? bounds.size.y / Mathf.Abs(scale.y) : bounds.size.y,
                    scale.z != 0f ? bounds.size.z / Mathf.Abs(scale.z) : bounds.size.z);
            }
        }

        public static bool IsProtected(Vector3 point)
        {
            for (int i = 0; i < Zones.Count; i++)
            {
                Collider c = Zones[i].zoneCollider;
                if (c == null || !c.enabled) continue;
                if ((c.ClosestPoint(point) - point).sqrMagnitude < 0.0001f) return true;
            }

            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Zones.Clear();
        }
    }
}