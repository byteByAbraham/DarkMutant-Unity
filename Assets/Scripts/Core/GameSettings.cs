using System;
using UnityEngine;

namespace DarkMutant
{
    public static class GameSettings
    {
        private const string Prefix = "dm.settings.";

        public const float DefaultMaster = 1f;
        public const float DefaultAmbient = 0.8f;
        public const float DefaultVoices = 1f;

        public const float MinSensitivity = 0.2f;
        public const float MaxSensitivity = 2f;

        public static readonly string[] TextSizeNames = { "Pequeño", "Normal", "Grande", "Muy grande" };
        private static readonly float[] TextScales = { 0.9f, 1f, 1.2f, 1.4f };

        public static readonly string[] ScreenModeNames = { "Ventana", "Sin bordes", "Pantalla completa" };

        private static float master = DefaultMaster;
        private static float ambient = DefaultAmbient;
        private static float voices = DefaultVoices;
        private static float sensitivity = 1f;
        private static bool invertY;
        private static bool subtitles = true;
        private static int textSizeIndex = 1;
        private static bool reducedEffects;
        private static int screenModeIndex = 1;
        private static int qualityLevel;
        private static bool vSync;

        public static event Action Changed;

        // ---------- Audio ----------
        public static float MasterVolume { get => master; set { master = Mathf.Clamp01(value); Commit(); } }
        public static float AmbientVolume { get => ambient; set { ambient = Mathf.Clamp01(value); Commit(); } }
        public static float VoicesVolume { get => voices; set { voices = Mathf.Clamp01(value); Commit(); } }

        // ---------- Controles (solo sensibilidad e inversión del eje) ----------
        public static float SensitivityMultiplier
        {
            get => sensitivity;
            set { sensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity); Commit(); }
        }

        public static bool InvertY { get => invertY; set { invertY = value; Commit(); } }

        // ---------- Accesibilidad ----------
        public static bool Subtitles { get => subtitles; set { subtitles = value; Commit(); } }

        public static int TextSizeIndex
        {
            get => textSizeIndex;
            set { textSizeIndex = Mathf.Clamp(value, 0, TextScales.Length - 1); Commit(); }
        }

        public static float TextScale => TextScales[Mathf.Clamp(textSizeIndex, 0, TextScales.Length - 1)];

        public static bool ReducedEffects { get => reducedEffects; set { reducedEffects = value; Commit(); } }

        // ---------- Video ----------
        public static int ScreenModeIndex
        {
            get => screenModeIndex;
            set { screenModeIndex = Mathf.Clamp(value, 0, ScreenModeNames.Length - 1); Commit(); }
        }

        public static int QualityLevel
        {
            get => qualityLevel;
            set { qualityLevel = Mathf.Clamp(value, 0, Mathf.Max(0, QualitySettings.names.Length - 1)); Commit(); }
        }

        public static bool VSync { get => vSync; set { vSync = value; Commit(); } }

        // ---------- Ciclo de vida ----------
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Changed = null;
            Load();
            Apply();
        }

        public static void ResetToDefaults()
        {
            master = DefaultMaster;
            ambient = DefaultAmbient;
            voices = DefaultVoices;
            sensitivity = 1f;
            invertY = false;
            subtitles = true;
            textSizeIndex = 1;
            reducedEffects = false;
            screenModeIndex = 1;
            qualityLevel = Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            vSync = false;
            Commit();
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(Prefix + "master", master);
            PlayerPrefs.SetFloat(Prefix + "ambient", ambient);
            PlayerPrefs.SetFloat(Prefix + "voices", voices);
            PlayerPrefs.SetFloat(Prefix + "sensitivity", sensitivity);
            PlayerPrefs.SetInt(Prefix + "invertY", invertY ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "subtitles", subtitles ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "textSize", textSizeIndex);
            PlayerPrefs.SetInt(Prefix + "reducedFx", reducedEffects ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "screenMode", screenModeIndex);
            PlayerPrefs.SetInt(Prefix + "quality", qualityLevel);
            PlayerPrefs.SetInt(Prefix + "vsync", vSync ? 1 : 0);
            PlayerPrefs.Save();
        }

        private static void Load()
        {
            master = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "master", DefaultMaster));
            ambient = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "ambient", DefaultAmbient));
            voices = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "voices", DefaultVoices));
            sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "sensitivity", 1f), MinSensitivity, MaxSensitivity);
            invertY = PlayerPrefs.GetInt(Prefix + "invertY", 0) == 1;
            subtitles = PlayerPrefs.GetInt(Prefix + "subtitles", 1) == 1;
            textSizeIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "textSize", 1), 0, TextScales.Length - 1);
            reducedEffects = PlayerPrefs.GetInt(Prefix + "reducedFx", 0) == 1;

            int currentMode = Screen.fullScreenMode == FullScreenMode.Windowed ? 0
                : Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ? 2 : 1;
            screenModeIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "screenMode", currentMode), 0, ScreenModeNames.Length - 1);
            qualityLevel = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "quality", QualitySettings.GetQualityLevel()),
                0, Mathf.Max(0, QualitySettings.names.Length - 1));
            vSync = PlayerPrefs.GetInt(Prefix + "vsync", QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;
        }

        private static void Commit()
        {
            Apply();
            Changed?.Invoke();
        }

        private static void Apply()
        {
            AudioListener.volume = master;

            if (QualitySettings.GetQualityLevel() != qualityLevel)
                QualitySettings.SetQualityLevel(qualityLevel, true);

            QualitySettings.vSyncCount = vSync ? 1 : 0;

            FullScreenMode mode = screenModeIndex == 0 ? FullScreenMode.Windowed
                : screenModeIndex == 2 ? FullScreenMode.ExclusiveFullScreen
                : FullScreenMode.FullScreenWindow;

            if (Screen.fullScreenMode != mode)
                Screen.fullScreenMode = mode;
        }
    }
}
