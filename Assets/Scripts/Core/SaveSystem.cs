using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DarkMutant
{
    [Serializable]
    public sealed class SaveData
    {
        public int version = SaveSystem.CurrentVersion;
        public string scene = "";
        public string savedAtUtc = "";
        public float px, py, pz, yaw;
        public float battery = 100f;
        public string objective = "";
        public List<string> flags = new List<string>();
        public List<ArchiveEntry> notes = new List<ArchiveEntry>();
        public List<ArchiveEntry> keys = new List<ArchiveEntry>();
    }

    public static class SaveSystem
    {
        public const int CurrentVersion = 1;
        private const string FileName = "darkmutant_save.json";
        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
        public static bool Exists => File.Exists(FilePath);

        public static bool Save(SaveData data, out string error)
        {
            error = null;
            if (!Validate(data, out error)) return false;
            string temp = FilePath + ".tmp";
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(FilePath))
                {
                    // File.Replace mantiene el guardado anterior como respaldo si el sistema lo permite.
                    try { File.Replace(temp, FilePath, FilePath + ".bak"); }
                    catch (PlatformNotSupportedException) { File.Delete(FilePath); File.Move(temp, FilePath); }
                }
                else File.Move(temp, FilePath);
                return true;
            }
            catch (Exception ex)
            {
                error = "No fue posible guardar la partida: " + ex.Message;
                Debug.LogError("[DarkMutant Save] " + error);
                return false;
            }
        }

        public static bool TryLoad(out SaveData data, out string error)
        {
            data = null;
            error = null;
            if (!Exists) return false;
            try
            {
                string json = File.ReadAllText(FilePath);
                data = JsonUtility.FromJson<SaveData>(json);
                if (!Validate(data, out error)) { data = null; return false; }
                return true;
            }
            catch (Exception ex)
            {
                data = null;
                error = "El archivo de guardado no pudo leerse: " + ex.Message;
                Debug.LogWarning("[DarkMutant Save] " + error);
                return false;
            }
        }

        public static bool Delete(out string error)
        {
            error = null;
            try
            {
                if (Exists) File.Delete(FilePath);
                return true;
            }
            catch (Exception ex) { error = "No se pudo borrar la partida: " + ex.Message; return false; }
        }

        private static bool Validate(SaveData data, out string error)
        {
            error = null;
            if (data == null) { error = "Datos de guardado vacíos."; return false; }
            if (data.version != CurrentVersion) { error = "Versión de guardado incompatible."; return false; }
            if (string.IsNullOrWhiteSpace(data.scene)) { error = "Escena de guardado no válida."; return false; }
            if (!Finite(data.px) || !Finite(data.py) || !Finite(data.pz) || !Finite(data.yaw) || !Finite(data.battery))
            { error = "Los datos contienen valores no válidos."; return false; }
            data.battery = Mathf.Clamp(data.battery, 0f, 100f);
            if (data.flags == null) data.flags = new List<string>();
            if (data.notes == null) data.notes = new List<ArchiveEntry>();
            if (data.keys == null) data.keys = new List<ArchiveEntry>();
            if (data.objective == null) data.objective = "";
            return true;
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        public static string FormatSavedAt(SaveData data)
        {
            if (data == null || !DateTime.TryParse(data.savedAtUtc, null,
                System.Globalization.DateTimeStyles.RoundtripKind, out DateTime when)) return "";
            return when.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
        }
    }
}
