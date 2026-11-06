using UnityEngine;

namespace DarkMutant
{
    public sealed class BatteryModel
    {
        public const float Max = 100f;

        public float Percent { get; private set; }

        public bool IsEmpty => Percent <= 0f;

        public BatteryModel(float initialPercent = Max)
        {
            Percent = Mathf.Clamp(initialPercent, 0f, Max);
        }

        public void Drain(float amount)
        {
            if (amount <= 0f) return;

            Percent = Mathf.Max(0f, Percent - amount);
        }

        public void Add(float amount)
        {
            if (amount <= 0f) return;

            Percent = Mathf.Min(Max, Percent + amount);
        }

        public void Set(float percent)
        {
            Percent = Mathf.Clamp(percent, 0f, Max);
        }

        public void EnsureMinimum(float minimumPercent)
        {
            if (Percent < minimumPercent) Percent = Mathf.Clamp(minimumPercent, 0f, Max);
        }
    }
}