using System;
using UnityEngine;

namespace DarkMutant
{
    public static class GameEvents
    {
        public static event Action<string> MessageRequested;
        public static event Action<string, string> ReadRequested;
        public static event Action<InspectionContent> InspectionRequested;
        public static event Action<string> PromptChanged;
        public static event Action<string, float> SubtitleRequested;

        public static void ShowMessage(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            MessageRequested?.Invoke(text);
        }

        public static void ShowReader(string title, string body)
        {
            ReadRequested?.Invoke(title, body);
        }

        public static void ShowReader(InspectionContent content)
        {
            if (InspectionRequested != null) InspectionRequested.Invoke(content);
            else ShowReader(content.title, content.documentText ?? content.description);
        }

        public static void SetPrompt(string text)
        {
            PromptChanged?.Invoke(text);
        }

        public static void ShowSubtitle(string text, float seconds = 4f)
        {
            if (string.IsNullOrEmpty(text)) return;
            SubtitleRequested?.Invoke(text, seconds);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            MessageRequested = null;
            ReadRequested = null;
            InspectionRequested = null;
            PromptChanged = null;
            SubtitleRequested = null;
        }
    }
}
