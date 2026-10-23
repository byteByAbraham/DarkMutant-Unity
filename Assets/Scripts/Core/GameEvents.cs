using System;
using UnityEngine;

namespace DarkMutant
{
    public static class GameEvents
    {
        public static event Action<string> MessageRequested;

        public static void ShowMessage(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            MessageRequested?.Invoke(text);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            MessageRequested = null;
        }
    }
}
