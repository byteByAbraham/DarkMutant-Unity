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
        // Adición opcional: guardados anteriores siguen siendo compatibles.
        public string patrolZoneId = "";
        public List<string> flags = new List<string>();
        public List<ArchiveEntry> notes = new List<ArchiveEntry>();
        public List<ArchiveEntry> keys = new List<ArchiveEntry>();
    }

    public static class SaveSystem
    {
        public const int CurrentVersion = 1;
        private const string FileName = "darkmutant_save.json";
        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
        private static string BackupPath => FilePath + ".bak";
        private static string TempPath => FilePath + ".tmp";
        public static bool Exists => File.Exists(FilePath) || File.Exists(BackupPath);

        public static bool Save(SaveData data, out string error)
        {
            error = null;
            if (!Validate(data, out error)) return false;

            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(TempPath, JsonUtility.ToJson(data, true));

                if (!File.Exists(FilePath))
                {
                    File.Move(TempPath, FilePath);
                    return true;
                }

                // No destruir un respaldo válido si el archivo principal está corrupto.
                if (!TryReadFile(FilePath, out _, out _))
                {
                    File.Delete(FilePath);
                    File.Move(TempPath, FilePath);
                    return true;
                }

                // Reemplazo atómico donde el sistema de archivos lo admite.
                try
                {
                    File.Replace(TempPath, FilePath, BackupPath);
                }
                catch (PlatformNotSupportedException)
                {
                    ReplaceWithBackupFallback();
                }
                return true;
            }
            catch (Exception ex)
            {
                error = "No fue posible guardar la partida: " + ex.Message;
                Debug.LogError("[DarkMutant Save] " + error);
                return false;
            }
            finally
            {
                // El temporal jamás se considera una partida válida.
                try { if (File.Exists(TempPath)) File.Delete(TempPath); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private static void ReplaceWithBackupFallback()
        {
            File.Copy(FilePath, BackupPath, true);
            File.Delete(FilePath);
            File.Move(TempPath, FilePath);
        }

        public static bool TryLoad(out SaveData data, out string error)
        {
            data = null;
            error = null;
            if (!Exists) return false;

            if (TryReadFile(FilePath, out data, out error)) return true;
            string mainError = error;
            if (TryReadFile(BackupPath, out data, out error))
            {
                Debug.LogWarning("[DarkMutant Save] El guardado principal no se pudo leer. " +
                    "Se recuperó la copia de seguridad anterior.");
                error = null;
                return true;
            }

            data = null;
            error = "No se pudo recuperar el guardado principal ni su respaldo. " +
                    "Principal: " + mainError + " Respaldo: " + error;
            Debug.LogWarning("[DarkMutant Save] " + error);
            return false;
        }

        private static bool TryReadFile(string path, out SaveData data, out string error)
        {
            data = null;
            error = null;
            if (!File.Exists(path))
            {
                error = "Archivo inexistente.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (!Validate(data, out error))
                {
                    data = null;
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                data = null;
                error = "Archivo ilegible: " + ex.Message;
                return false;
            }
        }

        public static bool Delete(out string error)
        {
            error = null;
            try
            {
                // Nueva partida no debe recuperar accidentalmente un guardado anterior.
                if (File.Exists(FilePath)) File.Delete(FilePath);
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
                if (File.Exists(TempPath)) File.Delete(TempPath);
                return true;
            }
            catch (Exception ex)
            {
                error = "No se pudo borrar la partida: " + ex.Message;
                return false;
            }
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
