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



    public static class WeatherState
    {
        public static bool IsRaining;
        public static float RainIntensity;

        public static bool IsRainingAt(Vector3 point)
        {
            return IsRaining;
        }

        public static bool IsRainingBetween(Vector3 a, Vector3 b)
        {
            return IsRaining;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsRaining = false;
            RainIntensity = 0f;
        }
    }

}
