using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace DarkMutant
{
    [Serializable]
    public struct ArchiveEntry
    {
        public string Id;
        public string Title;
        public string Body;

        public ArchiveEntry(string id, string title, string body)
        {
            Id = id;
            Title = title;
            Body = body;
        }
    }

    public static class GameProgress
    {
        public sealed class Snapshot
        {
            public readonly HashSet<string> Flags;
            public readonly List<ArchiveEntry> Notes;
            public readonly List<ArchiveEntry> Keys;
            public readonly string Objective;

            public Snapshot(HashSet<string> flags, List<ArchiveEntry> notes, List<ArchiveEntry> keys, string objective = "")
            {
                Flags = flags;
                Notes = notes;
                Keys = keys;
                Objective = objective ?? "";
            }
        }

        public const string RainFlag = "weather.rain";

        private static readonly HashSet<string> flags = new HashSet<string>();
        private static readonly List<ArchiveEntry> notes = new List<ArchiveEntry>();
        private static readonly List<ArchiveEntry> keys = new List<ArchiveEntry>();

        public static event Action Changed;
        public static event Action Restored;
        public static event Action<ArchiveEntry> NoteAdded;
        public static event Action<ArchiveEntry> KeyAdded;

        public static IReadOnlyList<ArchiveEntry> Notes => notes;
        public static IReadOnlyList<ArchiveEntry> Keys => keys;

        private static string objective = "";

        // Objetivo en pantalla actual (se guarda en los checkpoints)
        public static string Objective => objective;

        public static event Action<string> ObjectiveChanged;

        public static void SetObjective(string text)
        {
            text = text ?? "";
            if (objective == text) return;

            objective = text;
            ObjectiveChanged?.Invoke(objective);
            Changed?.Invoke();
        }

        public static bool HasFlag(string id)
        {
            return !string.IsNullOrEmpty(id) && flags.Contains(id);
        }

        public static bool SetFlag(string id)
        {
            if (string.IsNullOrEmpty(id) || !flags.Add(id)) return false;
            Changed?.Invoke();
            return true;
        }

        public static bool ClearFlag(string id)
        {
            if (string.IsNullOrEmpty(id) || !flags.Remove(id)) return false;
            Changed?.Invoke();
            return true;
        }

        public static string PickupFlag(string id) => "pickup:" + id;
        public static string NoteReadFlag(string id) => "note.read:" + id;
        // Fusibles y llaves comparten el listado persistente de objetos para mantener
        // compatibilidad con los guardados y checkpoints existentes.
        public static bool HasFuse(string id) => !string.IsNullOrWhiteSpace(id) && HasKey(id);
        public static bool AddFuse(ArchiveEntry entry) => AddKey(entry);

        // Activacion y consumo se notifican juntos para no guardar un estado intermedio.
        public static bool ActivateGenerator(string generatorId, string fuseId)
        {
            if (string.IsNullOrWhiteSpace(generatorId)) return false;
            string flag = GeneratorInteractable.ActiveFlag(generatorId);
            if (HasFlag(flag)) return false;
            if (!string.IsNullOrWhiteSpace(fuseId) && !RemoveFuse(fuseId)) return false;

            flags.Add(flag);
            Changed?.Invoke();
            return true;
        }

        // Reconciliar guardados anteriores donde el generador ya estaba encendido.
        public static bool ConsumeFuse(string id)
        {
            if (!RemoveFuse(id)) return false;
            Changed?.Invoke();
            return true;
        }

        private static bool RemoveFuse(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            int index = keys.FindIndex(entry => entry.Id == id);
            if (index < 0) return false;
            keys.RemoveAt(index);
            // Haberlo usado no permite volver a recogerlo ni perder ese paso de la historia.
            flags.Add(PickupFlag(id));
            return true;
        }

        public static string DoorUnlockedFlag(string id) => "door.unlocked:" + id;
        public static string DoorOpenFlag(string id) => "door.open:" + id;

        public static bool HasNote(string id)
        {
            for (int i = 0; i < notes.Count; i++)
                if (notes[i].Id == id) return true;

            return false;
        }

        public static bool AddNote(ArchiveEntry entry)
        {
            if (string.IsNullOrEmpty(entry.Id) || HasNote(entry.Id)) return false;

            notes.Add(entry);
            NoteAdded?.Invoke(entry);
            Changed?.Invoke();
            return true;
        }

        public static bool HasKey(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;

            for (int i = 0; i < keys.Count; i++)
                if (keys[i].Id == id) return true;

            return false;
        }

        public static bool AddKey(ArchiveEntry entry)
        {
            if (string.IsNullOrEmpty(entry.Id) || HasKey(entry.Id)) return false;

            keys.Add(entry);
            KeyAdded?.Invoke(entry);
            Changed?.Invoke();
            return true;
        }

        public static Snapshot TakeSnapshot()
        {
            return new Snapshot(
                new HashSet<string>(flags),
                new List<ArchiveEntry>(notes),
                new List<ArchiveEntry>(keys),
                objective
            );
        }

        public static void Restore(Snapshot snapshot)
        {
            if (snapshot == null) return;

            flags.Clear();
            flags.UnionWith(snapshot.Flags);

            notes.Clear();
            notes.AddRange(snapshot.Notes);

            keys.Clear();
            keys.AddRange(snapshot.Keys);

            objective = snapshot.Objective ?? "";
            ObjectiveChanged?.Invoke(objective);

            Changed?.Invoke();
            Restored?.Invoke();
        }

        public static void ResetAll()
        {
            flags.Clear();
            notes.Clear();
            keys.Clear();

            objective = "";
            ObjectiveChanged?.Invoke(objective);

            Changed?.Invoke();
            Restored?.Invoke();
        }

        public static string ResolveId(Component owner, string explicitId, string prefix)
        {
            if (!string.IsNullOrWhiteSpace(explicitId)) return explicitId.Trim();
            if (owner == null) return prefix + ":unknown";

            StringBuilder path = new StringBuilder();
            Transform current = owner.transform;

            while (current != null)
            {
                path.Insert(0, "/" + current.name + "#" + current.GetSiblingIndex());
                current = current.parent;
            }

            return prefix + ":" + owner.gameObject.scene.name + path;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            flags.Clear();
            notes.Clear();
            keys.Clear();
            objective = "";
            ObjectiveChanged = null;
            Changed = null;
            Restored = null;
            NoteAdded = null;
            KeyAdded = null;
        }
    }
}
