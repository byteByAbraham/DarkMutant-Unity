using System;
using UnityEngine;

namespace DarkMutant
{
    public static class GameEvents
    {
        public static event Action<string> MessageRequested;
        public static event Action<string, string> ReadRequested;

        public static void ShowMessage(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            MessageRequested?.Invoke(text);
        }

        public static void ShowReader(string title, string body)
        {
            ReadRequested?.Invoke(title, body);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            MessageRequested = null;
            ReadRequested = null;
        }
    }
}
