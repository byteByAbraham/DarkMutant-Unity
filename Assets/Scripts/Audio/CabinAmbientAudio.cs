using UnityEngine;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource), typeof(BoxCollider))]
    public sealed class CabinAmbientAudio : MonoBehaviour
    {
        [Header("Variaciones de crujidos")]
        [SerializeField] private AudioClip[] creaks;

        [Header("Intervalos (segundos)")]
        [SerializeField, Min(0f)] private float firstDelayMin = 4f;
        [SerializeField, Min(0f)] private float firstDelayMax = 9f;
        [SerializeField, Min(0f)] private float repeatDelayMin = 15f;
        [SerializeField, Min(0f)] private float repeatDelayMax = 45f;

        [Header("Audio espacial")]
        [SerializeField, Range(0f, 1f)] private float creakVolume = 0.55f;
        [SerializeField, Range(0.1f, 1f)] private float minPitch = 0.92f;
        [SerializeField, Range(1f, 2f)] private float maxPitch = 1.07f;
        [SerializeField, Min(0.1f)] private float minDistance = 2f;
        [SerializeField, Min(0.2f)] private float maxDistance = 15f;

        [Header("Balance durante persecuciones")]
        [SerializeField] private bool lowerCreaksDuringChase = true;
        [SerializeField, Range(0f, 1f)] private float chaseVolumeMultiplier = 0.45f;
        [SerializeField, Min(0f)] private float chaseFadeOutSeconds = 1.2f;
        [SerializeField, Min(0f)] private float chaseFadeInSeconds = 2.5f;
        [SerializeField] private CreatureAI creature;

        private float chaseMix = 1f;
        private AudioSource source;
        private BoxCollider area;
        private float nextSoundIn;
        private bool wasInside;
        private bool waitingForClipToFinish;
        private bool pausedByGame;
        private int lastClipIndex = -1;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void Awake()
        {
            area = GetComponent<BoxCollider>();
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Custom;
            source.minDistance = minDistance;
            source.maxDistance = Mathf.Max(minDistance + 0.1f, maxDistance);
            // AudioSource usa distancia normalizada en la curva custom.
            // El volumen llega a 0 al alcanzar maxDistance.
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff,
                new AnimationCurve(
                    new Keyframe(0f, 1f),
                    new Keyframe(0.4f, 0.30f),
                    new Keyframe(1f, 0f)));
            source.dopplerLevel = 0f;
            source.priority = 180;
            source.volume = 0f;
            source.Stop();
        }

        private void Update()
        {
            bool inside = IsPlayerInside();
            if (!inside)
            {
                if (wasInside || source.isPlaying || pausedByGame)
                {
                    source.Stop();
                    pausedByGame = false;
                    waitingForClipToFinish = false;
                }
                wasInside = false;
                return;
            }

            if (!wasInside)
            {
                wasInside = true;
                nextSoundIn = Delay(firstDelayMin, firstDelayMax);
            }

            bool paused = Time.timeScale < 0.001f;
            if (paused)
            {
                if (!pausedByGame)
                {
                    if (source.isPlaying) source.Pause();
                    pausedByGame = true;
                }
                return;
            }
            if (pausedByGame)
            {
                source.UnPause();
                pausedByGame = false;
            }

            // Atenuar los crujidos mientras se oyen los sonidos de persecucion.
            if (lowerCreaksDuringChase && creature == null)
                creature = FindFirstObjectByType<CreatureAI>();

            bool chasing = lowerCreaksDuringChase && creature != null &&
                           creature.State == CreatureState.Chase;
            float chaseTarget = chasing ? chaseVolumeMultiplier : 1f;
            float chaseDuration = chasing ? chaseFadeOutSeconds : chaseFadeInSeconds;
            chaseMix = chaseDuration <= 0f ? chaseTarget :
                Mathf.MoveTowards(chaseMix, chaseTarget, Time.deltaTime / chaseDuration);

            // El volumen maestro lo aplica GameSettings al AudioListener.
            source.volume = creakVolume * chaseMix * GameSettings.AmbientVolume;

            if (waitingForClipToFinish)
            {
                if (source.isPlaying) return;
                waitingForClipToFinish = false;
                nextSoundIn = Delay(repeatDelayMin, repeatDelayMax);
            }

            nextSoundIn -= Time.deltaTime;
            if (nextSoundIn > 0f) return;

            AudioClip clip = SelectClip();
            if (clip == null)
            {
                nextSoundIn = Delay(repeatDelayMin, repeatDelayMax);
                return;
            }

            source.pitch = Random.Range(Mathf.Min(minPitch, maxPitch), Mathf.Max(minPitch, maxPitch));
            source.clip = clip;
            source.Play();
            waitingForClipToFinish = true;
        }

        private bool IsPlayerInside()
        {
            if (area == null || !area.enabled) return false;
            PlayerRig rig = PlayerRig.Instance;
            if (rig == null) return false;

            // A diferencia de bounds.Contains, funciona con cabanas rotadas.
            Vector3 local = transform.InverseTransformPoint(rig.transform.position) - area.center;
            Vector3 half = area.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x &&
                   Mathf.Abs(local.y) <= half.y &&
                   Mathf.Abs(local.z) <= half.z;
        }

        private AudioClip SelectClip()
        {
            if (creaks == null || creaks.Length == 0) return null;
            // Evita repetir el mismo sonido si hay varias opciones validas.
            int count = 0;
            for (int i = 0; i < creaks.Length; i++)
                if (creaks[i] != null) count++;
            if (count == 0) return null;

            int selected = Random.Range(0, count);
            if (count > 1 && lastClipIndex >= 0)
            {
                // Selecciona entre las opciones distintas a la ultima, cuando sea posible.
                int previousValid = -1;
                for (int i = 0; i < creaks.Length; i++)
                    if (creaks[i] != null && i == lastClipIndex) previousValid = i;
                if (previousValid >= 0)
                {
                    selected = Random.Range(0, count - 1);
                    int validOrdinal = 0;
                    for (int i = 0; i < creaks.Length; i++)
                    {
                        if (creaks[i] == null || i == previousValid) continue;
                        if (validOrdinal++ == selected)
                        {
                            lastClipIndex = i;
                            return creaks[i];
                        }
                    }
                }
            }
            for (int i = 0; i < creaks.Length; i++)
            {
                if (creaks[i] == null) continue;
                if (selected-- != 0) continue;
                lastClipIndex = i;
                return creaks[i];
            }
            return null;
        }

        private static float Delay(float low, float high) =>
            Random.Range(Mathf.Max(0f, Mathf.Min(low, high)), Mathf.Max(0f, Mathf.Max(low, high)));

        private void OnDisable()
        {
            if (source != null) source.Stop();
            wasInside = false;
            pausedByGame = false;
            waitingForClipToFinish = false;
            chaseMix = 1f;
        }
    }
}
