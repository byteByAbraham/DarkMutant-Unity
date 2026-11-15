using UnityEngine;

namespace DarkMutant
{
    /// <summary>Aplica el volumen ambiental del juego al AudioSource guardado en el menu.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class MainMenuAudio : MonoBehaviour
    {
        [Header("Volumen del menu")]
        [Tooltip("Volumen base. Se combina con Ambiente y Maestro de las opciones del juego. El clip y el bucle se cambian en Audio Source.")]
        [SerializeField, Range(0f, 1f)] private float volume = 0.35f;

        private AudioSource source;

        private void OnEnable()
        {
            source = GetComponent<AudioSource>();
            GameSettings.Changed += ApplyVolume;
            ApplyVolume();
        }

        private void OnDisable() => GameSettings.Changed -= ApplyVolume;

        private void ApplyVolume()
        {
            if (source != null) source.volume = volume * GameSettings.AmbientVolume;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            source = GetComponent<AudioSource>();
            if (source != null) source.volume = volume * (Application.isPlaying ? GameSettings.AmbientVolume : 1f);
        }
#endif
    }
}
