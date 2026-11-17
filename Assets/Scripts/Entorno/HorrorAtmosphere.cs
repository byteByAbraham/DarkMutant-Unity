using System;
using UnityEngine;

namespace DarkMutant
{
    /// <summary>Encuentros ambientales de la primera zona. Todos sus objetos pertenecen a la escena.</summary>
    [DisallowMultipleComponent]
    public sealed class HorrorAtmosphere : MonoBehaviour
    {
        // Mantener los valores: los encuentros existentes están serializados en Mundo.
        public enum EncounterKind { Apparition, Window, TrailingFootsteps, ExteriorRunningFootsteps, RunningFootsteps }
        public enum LocationRule { Anywhere, InsideCabin, OutsideCabin }
        public enum WindowMotion { Peek, Cross }
        public enum RunningPath { Random, LeftForest, RightForest }

        [Serializable]
        public sealed class Encounter
        {
            [Tooltip("Identificador único y estable para guardar las apariciones ya vistas en los checkpoints.")]
            public string id;
            public bool enabled = true;
            public EncounterKind kind;
            [Tooltip("Zona de activación. Solo en Running Footsteps puede quedar vacía para funcionar durante toda la exploración exterior.")]
            public BoxCollider area;
            public LocationRule location;
            [Tooltip("Opcional. Bandera de GameProgress necesaria para activar este encuentro.")]
            public string requiredFlag;
            [Min(1)] public int maximumPlays = 1;
            public Vector2 entryDelay = new Vector2(2, 5);
            public Vector2 repeatDelay = new Vector2(60, 90);

            [Header("Aparición / ventana")]
            public GameObject visual;
            public Transform lookTarget;
            [Min(.1f)] public float visibleSeconds = 12;
            [Range(1, 45)] public float gazeAngle = 12;
            [Min(.05f)] public float gazeSeconds = .4f;
            [Tooltip("Retirar la figura si el jugador se acerca demasiado. 0 desactiva esta distancia.")]
            [Min(0)] public float retreatDistance;
            public bool avoidVisibleSpawn = true;
            public LayerMask sightLayers = ~0;
            [Tooltip("Cristales o colisión simplificada que no deben tapar esta aparición. En ventanas se limita la mirada a windowOpening.")]
            public Collider[] transparentColliders = new Collider[0];
            [Tooltip("Abertura real de la ventana. La mirada debe atravesarla aunque se ignore el collider de la pared.")]
            public BoxCollider windowOpening;
            public WindowMotion windowMotion;
            public Transform crossingEnd;
            [Min(.1f)] public float crossingSeconds = 1.8f;

            [Header("Sonido 3D")]
            public AudioSource source;
            public AudioClip[] clips = new AudioClip[0];
            public Transform[] soundPoints = new Transform[0];
            [Range(0, 1)] public float volume = .4f;
            public Vector2 pitch = new Vector2(.94f, 1.04f);
            [Range(1, 32)] public int soundCount = 2;
            [Min(.1f)] public float soundSpacing = .55f;

            [Header("Carreras (bosque / exterior de la cabaña)")]
            public RunningPath runningPath;
            [Tooltip("Distancia lateral del recorrido del bosque respecto al jugador. Las carreras no se acercan por detrás.")]
            [Min(5f)] public float forestDistance = 14f;
            [Tooltip("Detener la carrera del bosque cuando el jugador mira hacia el sonido.")]
            public bool stopWhenLookedAt = true;
            [Range(5f, 90f)] public float runningLookAngle = 40f;
            [Tooltip("Velocidad de desplazamiento del sonido en metros por segundo. La ruta queda fija al comenzar; no sigue los giros de la cámara.")]
            [Min(.1f)] public float runningSpeed = 5f;
            [Tooltip("Separación de la pared para las carreras exteriores de la cabaña.")]
            [Min(.5f)] public float wallClearance = 2f;

            [Header("Pasos después de detenerse")]
            [Min(1)] public int playerStepsRequired = 3;
            [Min(.1f)] public float stoppedSeconds = .45f;
            [Tooltip("Después de este tiempo quieto se descartan los pasos pendientes; hay que volver a caminar.")]
            [Min(.2f)] public float maximumStopSeconds = 3;
            [Tooltip("Distancia detrás del jugador para los pasos sueltos después de detenerse.")]
            [Min(1)] public float distanceBehind = 5;
            [Min(0)] public float lateralOffset = 1.2f;

            [NonSerialized] internal bool inside;
            [NonSerialized] internal float readyAt, appearedAt, gaze, nextSoundAt, soundEndsAt;
            [NonSerialized] internal int steps, plays, soundsPlayed, lastClip = -1;
            [NonSerialized] internal Vector3 originalPosition, originalLocalPosition;
            [NonSerialized] internal Vector3 runStart, runEnd;
            [NonSerialized] internal float runDuration;
            [NonSerialized] internal bool pausedAudio;
        }

        [Header("Referencias")]
        [SerializeField] private PlayerRig player;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private BoxCollider cabinInterior;
        [Header("Ritmo")]
        [SerializeField, Min(0)] private float initialGraceSeconds = 10;
        [SerializeField] private Vector2 timeBetweenEncounters = new Vector2(12, 20);
        [Tooltip("Las mismas banderas que despiertan a la criatura real. Detienen estos encuentros.")]
        [SerializeField] private string[] stopFlags = { "door.open:door.world.cabin02", "pickup:key.world.cabin03", "pickup:fuse.world.lab01" };
        [SerializeField] private Encounter[] encounters = new Encounter[0];

        private readonly RaycastHit[] sightHits = new RaycastHit[64];
        private Encounter active;
        private float clock, nextEncounterAt, lastPlayerStep;
        private Vector3 lastPosition;
        private bool initialized, audioPaused, storySuppressed;

        private void Awake()
        {
            if (Application.isPlaying) Initialize();
        }

        private void Initialize()
        {
            foreach (Encounter e in encounters)
            {
                if (e == null) continue;
                if (e.visual != null)
                {
                    e.originalLocalPosition = e.visual.transform.localPosition;
                    e.visual.SetActive(false);
                }
                if (e.source != null)
                {
                    e.source.playOnAwake = false;
                    e.source.loop = false;
                    e.source.spatialBlend = 1;
                    e.source.dopplerLevel = 0;
                    e.source.Stop();
                }
            }
            initialized = true;
            ResetEncounters();
        }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            // Also initialize correctly when entering Play Mode without reloading the scene/domain.
            if (!initialized) Initialize();
            else
            {
                foreach (Encounter e in encounters)
                    if (e != null && e.visual != null) e.originalLocalPosition = e.visual.transform.localPosition;
                ResetEncounters();
            }
            RegisterEvents();
        }

        private void RegisterEvents()
        {
            GameProgress.Restored += OnProgressRestored;
            NoiseEmitter.NoiseEmitted += OnPlayerNoise;
        }

        private void OnDisable()
        {
            GameProgress.Restored -= OnProgressRestored;
            NoiseEmitter.NoiseEmitted -= OnPlayerNoise;
            if (initialized) CancelAll();
            initialized = false;
        }

        private bool IsPlaying => Time.timeScale > .001f &&
            (GameStateManager.Instance == null || GameStateManager.Instance.State == GameState.Playing);

        private bool StoryBlocked()
        {
            foreach (string flag in stopFlags) if (GameProgress.HasFlag(flag)) return true;
            return false;
        }

        private void Update()
        {
            if (player == null) player = PlayerRig.Instance;
            if (playerCamera == null && player != null) playerCamera = player.GetComponentInChildren<Camera>();
            if (player == null || playerCamera == null) return;
            bool playing = IsPlaying;
            PauseAudio(!playing);
            foreach (Encounter e in encounters)
                if (e != null && e.source != null) e.source.volume = e.volume * GameSettings.AmbientVolume;
            if (!playing) { lastPosition = player.transform.position; return; }
            clock += Time.deltaTime;
            Vector3 movement = player.transform.position - lastPosition;
            lastPosition = player.transform.position;
            if (StoryBlocked())
            {
                if (!storySuppressed) CancelAll();
                storySuppressed = true;
                return;
            }
            storySuppressed = false;
            if (movement.sqrMagnitude > 64)
            {
                CancelAll();
                foreach (Encounter e in encounters) if (e != null) { e.inside = false; e.steps = 0; }
                nextEncounterAt = clock + initialGraceSeconds;
                return;
            }
            if (active != null)
            {
                if (!InArea(active, player.transform.position + Vector3.up * .5f) || !LocationMatches(active) ||
                    (player.Hiding != null && player.Hiding.IsHidden)) EndEncounter();
                else TickActive();
                return;
            }
            bool moving = new Vector2(movement.x, movement.z).magnitude > .12f * Time.deltaTime;
            foreach (Encounter e in encounters)
            {
                if (e == null || !e.enabled) continue;
                bool inside = InArea(e, player.transform.position + Vector3.up * .5f) && LocationMatches(e);
                if (!inside) { e.inside = false; e.steps = 0; continue; }
                if (!e.inside) { e.inside = true; e.readyAt = Mathf.Max(e.readyAt, clock + Delay(e.entryDelay)); }
                if (e.kind == EncounterKind.TrailingFootsteps && clock - lastPlayerStep > Mathf.Max(e.stoppedSeconds + .1f, e.maximumStopSeconds)) e.steps = 0;
                if (clock < nextEncounterAt || clock < e.readyAt || e.plays >= Mathf.Clamp(e.maximumPlays, 1, 10)) continue;
                if (!string.IsNullOrWhiteSpace(e.requiredFlag) && !GameProgress.HasFlag(e.requiredFlag)) continue;
                if (player.Hiding != null && player.Hiding.IsHidden) continue;
                if (IsVisual(e))
                {
                    if (e.visual == null || e.lookTarget == null) continue;
                    if (e.avoidVisibleSpawn && Visible(e, false)) continue;
                }
                else
                {
                    if (e.source == null || !HasClip(e)) continue;
                    if (e.kind == EncounterKind.TrailingFootsteps &&
                        (moving || e.steps < e.playerStepsRequired || clock - lastPlayerStep < e.stoppedSeconds)) continue;
                    if (e.kind == EncounterKind.RunningFootsteps && e.steps < e.playerStepsRequired) continue;
                }
                BeginEncounter(e);
                break;
            }
        }

        private void BeginEncounter(Encounter e)
        {
            if (!IsVisual(e))
            {
                Vector3 position = e.source.transform.position;
                if (IsRunning(e))
                {
                    if (!PrepareRun(e)) { e.readyAt = clock + 2f; return; }
                    position = GroundSound(e.runStart);
                }
                else if (e.kind == EncounterKind.TrailingFootsteps)
                {
                    Vector3 forward = Vector3.ProjectOnPlane(playerCamera.transform.forward, Vector3.up).normalized;
                    if (forward.sqrMagnitude < .1f) forward = player.transform.forward;
                    Vector3 right = Vector3.Cross(Vector3.up, forward);
                    position = player.transform.position - forward * e.distanceBehind + right * UnityEngine.Random.Range(-e.lateralOffset, e.lateralOffset);
                    if (Contains(cabinInterior, position)) position = player.transform.position + right * e.distanceBehind;
                    if (Contains(cabinInterior, position)) return;
                    if (Physics.Raycast(position + Vector3.up * 4, Vector3.down, out RaycastHit floor, 10, ~0, QueryTriggerInteraction.Ignore)) position.y = floor.point.y + .2f;
                    else position.y = player.transform.position.y + .2f;
                }
                else if (e.soundPoints != null && e.soundPoints.Length > 0)
                {
                    Transform point = e.soundPoints[UnityEngine.Random.Range(0, e.soundPoints.Length)];
                    if (point != null) position = point.position;
                }
                e.source.transform.position = position;
            }
            active = e;
            e.appearedAt = clock; e.gaze = 0; e.steps = 0; e.soundsPlayed = 0; e.soundEndsAt = clock;
            if (IsVisual(e))
            {
                e.originalPosition = e.visual.transform.position;
                e.visual.SetActive(true);
            }
            else PlaySound(e);
            e.plays++;
            if (!string.IsNullOrWhiteSpace(e.id)) GameProgress.SetFlag(PlayedFlag(e, e.plays));
        }

        private void TickActive()
        {
            Encounter e = active;
            if (IsVisual(e))
            {
                if (e.visual == null || e.lookTarget == null) { EndEncounter(); return; }
                if (e.retreatDistance > 0 && Vector3.Distance(player.transform.position, e.visual.transform.position) < e.retreatDistance)
                { EndEncounter(); return; }
                if (e.kind == EncounterKind.Window && e.windowMotion == WindowMotion.Cross && e.crossingEnd != null)
                {
                    float t = (clock - e.appearedAt) / Mathf.Max(.1f, e.crossingSeconds);
                    e.visual.transform.position = Vector3.Lerp(e.originalPosition, e.crossingEnd.position, t);
                    if (t >= 1) { EndEncounter(); return; }
                }
                e.gaze = Visible(e, true) ? e.gaze + Time.deltaTime : 0;
                if (e.gaze >= e.gazeSeconds || clock - e.appearedAt >= e.visibleSeconds) EndEncounter();
            }
            else
            {
                if (e.source == null) { EndEncounter(); return; }
                if (IsRunning(e))
                {
                    float t = Mathf.Clamp01((clock - e.appearedAt) / e.runDuration);
                    Vector3 position = Vector3.Lerp(e.runStart, e.runEnd, t);
                    position.y = e.source.transform.position.y;
                    e.source.transform.position = position;
                    if (e.kind == EncounterKind.RunningFootsteps && e.stopWhenLookedAt &&
                        Vector3.Angle(playerCamera.transform.forward, position + Vector3.up * .8f - playerCamera.transform.position) <= e.runningLookAngle)
                    { EndEncounter(); return; }
                }
                if (e.soundsPlayed < Mathf.Clamp(e.soundCount, 1, 32) && clock >= e.nextSoundAt) PlaySound(e);
                else if (e.soundsPlayed >= Mathf.Clamp(e.soundCount, 1, 32) && clock >= e.soundEndsAt + .1f) EndEncounter();
            }
        }

        private bool PrepareRun(Encounter e)
        {
            e.runDuration = Mathf.Max(.1f, (Mathf.Clamp(e.soundCount, 1, 32) - 1) * Mathf.Max(.1f, e.soundSpacing));
            float length = e.runDuration * Mathf.Max(.1f, e.runningSpeed);
            if (e.kind == EncounterKind.ExteriorRunningFootsteps)
            {
                if (cabinInterior == null) return false;
                // Una sola pared por recorrido: nunca interpolar entre dos esquinas atravesando la casa.
                Transform cabin = cabinInterior.transform;
                Vector3 half = cabinInterior.size * .5f;
                Vector3 local = Vector3.right;
                if (e.soundPoints != null && e.soundPoints.Length > 0)
                {
                    Transform point = e.soundPoints[UnityEngine.Random.Range(0, e.soundPoints.Length)];
                    if (point != null) local = cabin.InverseTransformPoint(point.position) - cabinInterior.center;
                }
                bool sideWall = Mathf.Abs(local.x) / Mathf.Max(.01f, half.x) > Mathf.Abs(local.z) / Mathf.Max(.01f, half.z);
                Vector3 normal = sideWall ? Vector3.right * (local.x >= 0 ? 1 : -1) : Vector3.forward * (local.z >= 0 ? 1 : -1);
                Vector3 tangent = sideWall ? Vector3.forward : Vector3.right;
                float wallHalf = sideWall ? half.x : half.z;
                Vector3 scale = cabin.lossyScale;
                float normalScale = Mathf.Max(.01f, sideWall ? Mathf.Abs(scale.x) : Mathf.Abs(scale.z));
                Vector3 center = cabin.TransformPoint(cabinInterior.center + normal * (wallHalf + Mathf.Max(.5f, e.wallClearance) / normalScale));
                Vector3 direction = cabin.TransformDirection(tangent).normalized * (UnityEngine.Random.value < .5f ? -1 : 1);
                e.runStart = center - direction * length * .5f;
                e.runEnd = center + direction * length * .5f;
            }
            else
            {
                Vector3 forward = Vector3.ProjectOnPlane(playerCamera.transform.forward, Vector3.up).normalized;
                if (forward.sqrMagnitude < .1f) forward = player.transform.forward;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                float side = e.runningPath == RunningPath.Random ? (UnityEngine.Random.value < .5f ? -1 : 1) :
                    (e.runningPath == RunningPath.LeftForest ? -1 : 1);
                Vector3 center = player.transform.position + right * side * Mathf.Max(5f, e.forestDistance);
                // Cruce lejano entre los árboles, paralelo al jugador, sin aproximarse a su espalda.
                Vector3 direction = forward * (UnityEngine.Random.value < .5f ? -1 : 1);
                e.runStart = center - direction * length * .5f;
                e.runEnd = center + direction * length * .5f;
            }
            // Rechazar rutas que cruzan la cabaña en lugar de hacer sonar pasos dentro.
            return !RunCrossesCabin(e.runStart, e.runEnd);
        }

        private bool RunCrossesCabin(Vector3 start, Vector3 end)
        {
            if (cabinInterior == null) return false;
            Vector3 a = cabinInterior.transform.InverseTransformPoint(start) - cabinInterior.center;
            Vector3 b = cabinInterior.transform.InverseTransformPoint(end) - cabinInterior.center;
            // Se comprueba la planta de la casa independientemente de la altura del suelo.
            Bounds footprint = new Bounds(Vector3.zero, new Vector3(cabinInterior.size.x, 2, cabinInterior.size.z));
            a.y = b.y = 0;
            Vector3 delta = b - a;
            return footprint.Contains(a) || footprint.Contains(b) ||
                (delta.sqrMagnitude > .0001f && footprint.IntersectRay(new Ray(a, delta.normalized), out float distance) && distance <= delta.magnitude);
        }

        private static Vector3 GroundSound(Vector3 position)
        {
            if (Physics.Raycast(position + Vector3.up * 5, Vector3.down, out RaycastHit floor, 30, ~0, QueryTriggerInteraction.Ignore))
                position.y = floor.point.y + .2f;
            return position;
        }

        private bool Visible(Encounter e, bool requireGaze)
        {
            if (VisiblePoint(e, e.lookTarget.position, requireGaze)) return true;
            if (requireGaze || e.visual == null) return false;
            Vector3 feet = e.visual.transform.position;
            float height = Mathf.Max(.2f, Vector3.Dot(e.lookTarget.position - feet, Vector3.up));
            return VisiblePoint(e, feet + Vector3.up * height * .65f, false) ||
                   VisiblePoint(e, feet + Vector3.up * .2f, false);
        }

        private bool VisiblePoint(Encounter e, Vector3 point, bool requireGaze)
        {
            Vector3 origin = playerCamera.transform.position;
            Vector3 delta = point - origin;
            Vector3 screen = playerCamera.WorldToViewportPoint(point);
            if (screen.z <= playerCamera.nearClipPlane || screen.z > playerCamera.farClipPlane || screen.x < 0 || screen.x > 1 || screen.y < 0 || screen.y > 1) return false;
            if (requireGaze && Vector3.Angle(playerCamera.transform.forward, delta) > e.gazeAngle) return false;
            if (e.kind == EncounterKind.Window && e.windowOpening != null &&
                !Contains(e.windowOpening, origin) &&
                !e.windowOpening.Raycast(new Ray(origin, delta.normalized), out _, delta.magnitude)) return false;
            int count = Physics.RaycastNonAlloc(origin, delta.normalized, sightHits, Mathf.Max(0, delta.magnitude - .05f), e.sightLayers, QueryTriggerInteraction.Ignore);
            if (count == sightHits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                Collider hit = sightHits[i].collider;
                if (hit.transform.IsChildOf(player.transform) || hit.transform == player.transform) continue;
                if (e.visual != null && hit.transform.IsChildOf(e.visual.transform)) continue;
                bool transparent = false;
                if (e.transparentColliders != null)
                    foreach (Collider collider in e.transparentColliders) if (collider == hit) { transparent = true; break; }
                if (!transparent) return false;
            }
            return true;
        }

        private void PlaySound(Encounter e)
        {
            int valid = 0;
            foreach (AudioClip clip in e.clips) if (clip != null) valid++;
            if (valid == 0 || e.source == null) { e.soundsPlayed = e.soundCount; e.soundEndsAt = clock; return; }
            int index = UnityEngine.Random.Range(0, e.clips.Length);
            for (int attempt = 0; attempt < e.clips.Length; attempt++, index = (index + 1) % e.clips.Length)
                if (e.clips[index] != null && (valid == 1 || index != e.lastClip)) break;
            e.lastClip = index;
            AudioClip selected = e.clips[index];
            if (IsRunning(e)) e.source.transform.position = GroundSound(e.source.transform.position);
            e.source.pitch = Mathf.Clamp(Delay(e.pitch), .25f, 2);
            e.source.volume = e.volume * GameSettings.AmbientVolume;
            e.source.PlayOneShot(selected);
            e.soundsPlayed++;
            e.soundEndsAt = Mathf.Max(e.soundEndsAt, clock + selected.length / e.source.pitch);
            // Los pasos pueden solapar su cola: esperar a que acabe cada clip convierte la carrera en una caminata.
            e.nextSoundAt = IsRunning(e) ? clock + Mathf.Max(.1f, e.soundSpacing) : Mathf.Max(clock + e.soundSpacing, e.soundEndsAt + .04f);
        }

        private void EndEncounter()
        {
            if (active == null) return;
            Hide(active);
            active.readyAt = clock + Delay(active.repeatDelay);
            active = null;
            nextEncounterAt = clock + Delay(timeBetweenEncounters);
        }

        private void OnPlayerNoise(Vector3 position, float radius, NoiseKind kind)
        {
            if (!IsPlaying || active != null || player == null || kind != NoiseKind.Footstep || StoryBlocked()) return;
            if ((position - player.transform.position).sqrMagnitude > 2.25f) return;
            lastPlayerStep = clock;
            foreach (Encounter e in encounters)
                if (e != null && e.enabled && (e.kind == EncounterKind.TrailingFootsteps || e.kind == EncounterKind.RunningFootsteps) &&
                    LocationMatches(e) && InArea(e, position)) e.steps++;
        }

        private void PauseAudio(bool pause)
        {
            if (audioPaused == pause) return;
            audioPaused = pause;
            foreach (Encounter e in encounters)
            {
                if (e == null || e.source == null) continue;
                if (pause) { e.pausedAudio = e.source.isPlaying; if (e.pausedAudio) e.source.Pause(); }
                else if (e.pausedAudio) { e.source.UnPause(); e.pausedAudio = false; }
            }
        }

        private void OnProgressRestored() { if (initialized) ResetEncounters(); }
        private void ResetEncounters()
        {
            CancelAll(); clock = 0; nextEncounterAt = initialGraceSeconds; lastPlayerStep = 0; audioPaused = false; storySuppressed = false;
            if (player != null) lastPosition = player.transform.position;
            foreach (Encounter e in encounters)
            {
                if (e == null) continue;
                e.inside = false; e.steps = 0; e.plays = 0; e.readyAt = 0; e.pausedAudio = false;
                if (string.IsNullOrWhiteSpace(e.id)) continue;
                for (int i = 1; i <= Mathf.Clamp(e.maximumPlays, 1, 10); i++) if (GameProgress.HasFlag(PlayedFlag(e, i))) e.plays = i;
            }
        }
        private void CancelAll() { active = null; foreach (Encounter e in encounters) if (e != null) Hide(e); }
        private static void Hide(Encounter e)
        {
            if (e.visual != null) { e.visual.SetActive(false); e.visual.transform.localPosition = e.originalLocalPosition; }
            if (e.source != null) e.source.Stop();
            e.pausedAudio = false;
        }
        private bool LocationMatches(Encounter e)
        {
            if (e.location == LocationRule.Anywhere) return true;
            bool inside = Contains(cabinInterior, player.transform.position + Vector3.up * .5f);
            return e.location == LocationRule.InsideCabin ? inside : !inside;
        }
        private static bool Contains(BoxCollider area, Vector3 point)
        {
            if (area == null || !area.enabled || !area.gameObject.activeInHierarchy) return false;
            Vector3 p = area.transform.InverseTransformPoint(point) - area.center;
            Vector3 half = area.size * .5f;
            return Mathf.Abs(p.x) <= half.x && Mathf.Abs(p.y) <= half.y && Mathf.Abs(p.z) <= half.z;
        }
        private static bool IsVisual(Encounter e) => e.kind == EncounterKind.Apparition || e.kind == EncounterKind.Window;
        private static bool IsRunning(Encounter e) => e.kind == EncounterKind.RunningFootsteps || e.kind == EncounterKind.ExteriorRunningFootsteps;
        private static bool InArea(Encounter e, Vector3 point) =>
            (e.kind == EncounterKind.RunningFootsteps && e.area == null) || Contains(e.area, point);
        private static bool HasClip(Encounter e)
        {
            if (e.clips != null) foreach (AudioClip clip in e.clips) if (clip != null) return true;
            return false;
        }
        private static string PlayedFlag(Encounter e, int play) => "horror:" + e.id + ":" + play;
        private static float Delay(Vector2 range) => UnityEngine.Random.Range(Mathf.Min(range.x, range.y), Mathf.Max(range.x, range.y));

        private void OnDrawGizmosSelected()
        {
            if (encounters == null) return;
            foreach (Encounter e in encounters)
            {
                if (e == null || e.area == null) continue;
                Matrix4x4 previous = Gizmos.matrix;
                Gizmos.matrix = e.area.transform.localToWorldMatrix;
                Gizmos.color = IsVisual(e) ? new Color(.35f, .65f, 1, .65f) : new Color(1, .65f, .2f, .65f);
                Gizmos.DrawWireCube(e.area.center, e.area.size);
                Gizmos.matrix = previous;
                if (e.lookTarget != null) Gizmos.DrawWireSphere(e.lookTarget.position, .15f);
            }
        }
    }
}
