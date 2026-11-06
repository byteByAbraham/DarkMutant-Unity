using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkMutant
{

    public static class BackStackUI
    {
        private static readonly List<Action> Handlers = new List<Action>();

        public static int Count => Handlers.Count;

        public static void Push(Action handler)
        {
            if (handler == null) return;
            Handlers.Remove(handler);
            Handlers.Add(handler);
        }

        public static void Remove(Action handler)
        {
            Handlers.Remove(handler);
        }

        public static bool TryHandleBack()
        {
            if (Handlers.Count == 0) return false;

            Action handler = Handlers[Handlers.Count - 1];
            handler?.Invoke();
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Handlers.Clear();
        }
    }
}
