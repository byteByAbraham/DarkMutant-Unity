
using System.Collections.Generic;
using UnityEngine;

namespace DarkMutant
{
    [RequireComponent(typeof(Collider))]
    public class ProtectedZone : MonoBehaviour
    {
        private static readonly List<ProtectedZone> Zones = new List<ProtectedZone>();
        private Collider zoneCollider;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Awake()
        {
            zoneCollider = GetComponent<Collider>();
        }

        private void OnEnable()
        {
            if (!Zones.Contains(this)) Zones.Add(this);
        }

        private void OnDisable()
        {
            Zones.Remove(this);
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