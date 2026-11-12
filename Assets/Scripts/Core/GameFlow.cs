using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkMutant
{
    public static class GameFlow
    {
        public static string MenuScene = "MainMenu";
        public static string GameScene = "Mundo";
        private static SaveData pendingContinue;
        public static SaveData ConsumePendingContinue()
        {
            SaveData d = pendingContinue;
            pendingContinue = null;
            return d;
        }

        public static bool StartNewGame(out string error)
        {
            error = null;
            if (!Application.CanStreamedLevelBeLoaded(GameScene))
            { error = "Añade la escena '" + GameScene + "' a Build Profiles > Scene List."; return false; }
            // No borra el guardado previo hasta poder cargar la escena.
            if (!SaveSystem.Delete(out error)) return false;
            pendingContinue = null;
            GameProgress.ResetAll();
            return Load(GameScene, true);
        }

        public static bool ContinueGame(out string error)
        {
            if (!SaveSystem.TryLoad(out SaveData data, out error))
            {
                if (error == null) error = "Todavía no hay una partida guardada.";
                return false;
            }
            // Nunca cargar otra escena arbitraria: debe estar en la lista del build.
            if (!Application.CanStreamedLevelBeLoaded(data.scene))
            { error = "La escena guardada '" + data.scene + "' no está en Build Profiles > Scene List."; return false; }
            pendingContinue = data;
            if (Load(data.scene, true)) { error = null; return true; }
            pendingContinue = null;
            error = "No se pudo iniciar la carga de la escena.";
            return false;
        }

        public static bool ReturnToMenu(out string error)
        {
            error = null;
            if (!Application.CanStreamedLevelBeLoaded(MenuScene))
            { error = "La escena MainMenu no está incluida en Build Profiles > Scene List."; return false; }
            pendingContinue = null;
            return Load(MenuScene);
        }

        private static bool Load(string scene, bool showLoadingAudio = false)
        {
            Time.timeScale = 1f;
            if (SceneFader.Instance != null) return SceneFader.Instance.LoadScene(scene, showLoadingAudio);
            SceneManager.LoadScene(scene);
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { pendingContinue = null; }
    }
}