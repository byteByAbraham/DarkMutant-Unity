using System;
using UnityEngine;

namespace DarkMutant
{
    public enum NoiseKind
    {
        Footstep,
        Generator,
        Other
    }
    public static class NoiseEmitter
    {
        public static event Action<Vector3, float, NoiseKind> NoiseEmitted;

        public static void Emit(Vector3 position, float radius, NoiseKind kind)
        {
            NoiseEmitted?.Invoke(position, radius, kind);
        }
        public static float FootstepRadius(bool crouched, bool running, bool raining)
        {
            if (crouched) return raining ? 1f : 2f;
            if (running) return raining ? 8f : 12f;
            return raining ? 3f : 5f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            NoiseEmitted = null;
        }
    }



    /// <summary>
    /// Estado global de lluvia y consulta de refugios registrados en la escena.
    /// No confundir lluvia global con exposicion local a la intemperie.
    /// </summary>
    public static class WeatherState
    {
        private static readonly System.Collections.Generic.List<WeatherShelterZone> Shelters =
            new System.Collections.Generic.List<WeatherShelterZone>();

        public static bool IsRaining;
        public static float RainIntensity;

        public static bool IsSheltered(Vector3 point)
        {
            for (int i = Shelters.Count - 1; i >= 0; i--)
            {
                WeatherShelterZone shelter = Shelters[i];
                if (shelter == null)
                {
                    Shelters.RemoveAt(i);
                    continue;
                }

                if (shelter.isActiveAndEnabled && shelter.Contains(point))
                    return true;
            }

            return false;
        }

        public static bool IsRainingAt(Vector3 point) => IsRaining && !IsSheltered(point);

        // Usado para la reduccion de visibilidad por lluvia entre criatura y jugador.
        // Si alguno esta a cubierto, no se aplica el modificador de lluvia.
        public static bool IsRainingBetween(Vector3 a, Vector3 b)
        {
            return IsRainingAt(a) && IsRainingAt(b);
        }

        internal static void Register(WeatherShelterZone zone)
        {
            if (zone != null && !Shelters.Contains(zone)) Shelters.Add(zone);
        }

        internal static void Unregister(WeatherShelterZone zone)
        {
            Shelters.Remove(zone);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsRaining = false;
            RainIntensity = 0f;
            Shelters.Clear();
        }
    }
}
