using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkMutant
{
    public class CheckpointManager : MonoBehaviour
    {
        public static CheckpointManager Instance { get; private set; }
        private Vector3 checkpointPosition;
        private float checkpointYaw;
        private bool hasCheckpoint;
        private GameProgress.Snapshot checkpointProgress;
        private float checkpointBattery = 100f;
        private string checkpointPatrolZoneId = "";

        [Header("Audio de progreso")]
        [SerializeField] private AudioClip checkpointSavedClip;
        [SerializeField, Range(0f, 1f)] private float feedbackVolume = 0.8f;
        [SerializeField, Range(0.5f, 2f)] private float checkpointPitch = 1f;
        private AudioSource feedbackSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("CheckpointManager duplicado en " + name + ". Corrige la escena.", this);
                enabled = false;
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (Instance != this) return;
            PlayerRig rig = PlayerRig.Instance;
            SaveData pending = GameFlow.ConsumePendingContinue();
            if (pending != null && rig != null)
            {
                ApplySave(rig, pending);
                GameEvents.ShowMessage("Partida cargada.");
                return;
            }
            if (pending != null) Debug.LogError("No se encontró PlayerRig para aplicar la partida cargada. Comprueba que Player esté activo y que tenga PlayerRig.");
            if (rig != null && !hasCheckpoint) SetCheckpoint(rig.transform, false);
        }

        public bool SetCheckpoint(Transform point, bool persist = true, string patrolZoneId = null)
        {
            if (Instance != this || point == null) return false;
            checkpointPosition = point.position;
            checkpointYaw = point.eulerAngles.y;
            checkpointProgress = GameProgress.TakeSnapshot();
            PlayerRig rig = PlayerRig.Instance;
            checkpointBattery = rig != null && rig.Flashlight != null ? rig.Flashlight.BatteryPercent : 100f;
            hasCheckpoint = true;
            if (patrolZoneId != null)
            {
                checkpointPatrolZoneId = patrolZoneId.Trim();
                ApplyPatrolZone(false);
            }
            if (!persist) return true;
            bool saved = SaveCheckpointToDisk();
            if (saved) PlayFeedback(checkpointSavedClip, checkpointPitch);
            return saved;
        }

        public bool SaveCheckpointToDisk()
        {
            if (!hasCheckpoint || checkpointProgress == null) return false;
            SaveData data = new SaveData
            {
                scene = SceneManager.GetActiveScene().name,
                savedAtUtc = DateTime.UtcNow.ToString("o"),
                px = checkpointPosition.x,
                py = checkpointPosition.y,
                pz = checkpointPosition.z,
                yaw = checkpointYaw,
                battery = checkpointBattery,
                objective = checkpointProgress.Objective,
                patrolZoneId = checkpointPatrolZoneId,
                flags = new List<string>(checkpointProgress.Flags),
                notes = new List<ArchiveEntry>(checkpointProgress.Notes),
                keys = new List<ArchiveEntry>(checkpointProgress.Keys)
            };
            bool ok = SaveSystem.Save(data, out string error);
            if (!ok) Debug.LogWarning("[DarkMutant Save] " + error);
            return ok;
        }

        public bool SaveCurrentPositionToDisk()
        {
            if (Instance != this) return false;
            PlayerRig rig = PlayerRig.Instance;
            if (rig == null || rig.Motor == null)
            {
                Debug.LogWarning("[DarkMutant Save] No se encontró el jugador para guardar su posición.");
                return false;
            }
            GameProgress.Snapshot progress = GameProgress.TakeSnapshot();
            if (progress == null) return false;
            Vector3 position = rig.transform.position;
            SaveData data = new SaveData
            {
                scene = SceneManager.GetActiveScene().name,
                savedAtUtc = DateTime.UtcNow.ToString("o"),
                px = position.x,
                py = position.y,
                pz = position.z,
                yaw = rig.transform.eulerAngles.y,
                battery = rig.Flashlight != null ? rig.Flashlight.BatteryPercent : 100f,
                objective = progress.Objective,
                patrolZoneId = checkpointPatrolZoneId,
                flags = new List<string>(progress.Flags),
                notes = new List<ArchiveEntry>(progress.Notes),
                keys = new List<ArchiveEntry>(progress.Keys)
            };
            bool ok = SaveSystem.Save(data, out string error);
            if (!ok)
            {
                Debug.LogWarning("[DarkMutant Save] " + error);
                return false;
            }

            // El botón Guardar del menú también debe actualizar el checkpoint
            // utilizado por Reintentar. Antes solo se escribía el JSON, lo que
            // podía hacer reaparecer al jugador en un punto anterior.
            checkpointPosition = position;
            checkpointYaw = data.yaw;
            checkpointBattery = data.battery;
            checkpointProgress = progress;
            hasCheckpoint = true;
            return true;
        }

        public void Retry()
        {
            PlayerRig rig = PlayerRig.Instance;
            GameStateManager gameState = GameStateManager.Instance;
            if (rig == null || gameState == null || !hasCheckpoint || checkpointProgress == null) return;
            if (gameState.State != GameState.Captured) return;
            if (rig.Hiding != null && rig.Hiding.IsHidden) rig.Hiding.Exit();
            GameProgress.Restore(checkpointProgress);
            rig.Motor.ResetForRespawn();
            rig.Motor.TeleportTo(checkpointPosition, checkpointYaw);
            if (rig.Flashlight != null)
            {
                rig.Flashlight.ForceOff();
                rig.Flashlight.SetCharge(checkpointBattery);
                rig.Flashlight.EnsureRespawnMinimum();
            }
            CreatureAI creature = FindAnyObjectByType<CreatureAI>();
            if (creature != null)
            {
                if (!ApplyPatrolZone(true)) creature.ResetToStart();
            }
            ResetPlayerFearFeedback(rig);
            gameState.Restart();
        }

        private void ApplySave(PlayerRig rig, SaveData data)
        {
            GameProgress.Restore(new GameProgress.Snapshot(
                new HashSet<string>(data.flags), new List<ArchiveEntry>(data.notes),
                new List<ArchiveEntry>(data.keys), data.objective));
            Vector3 p = new Vector3(data.px, data.py, data.pz);
            if (rig.Hiding != null && rig.Hiding.IsHidden) rig.Hiding.Exit();
            rig.Motor.ResetForRespawn();
            rig.Motor.TeleportTo(p, data.yaw);
            if (rig.Flashlight != null)
            {
                rig.Flashlight.ForceOff();
                rig.Flashlight.SetCharge(data.battery);
                rig.Flashlight.EnsureRespawnMinimum();
            }
            checkpointPosition = p;
            checkpointYaw = data.yaw;
            checkpointBattery = data.battery;
            checkpointProgress = GameProgress.TakeSnapshot();
            hasCheckpoint = true;
            checkpointPatrolZoneId = data.patrolZoneId ?? "";
            // La escena acaba de cargarse; conservamos la zona del guardado.
            ApplyPatrolZone(true);
            ResetPlayerFearFeedback(rig);
        }

        private bool ApplyPatrolZone(bool relocateCreature)
        {
            if (string.IsNullOrWhiteSpace(checkpointPatrolZoneId)) return false;
            CheckpointTrigger selected = null;
            foreach (CheckpointTrigger checkpoint in FindObjectsByType<CheckpointTrigger>(FindObjectsSortMode.None))
            {
                if (checkpoint.PatrolZoneId != checkpointPatrolZoneId) continue;
                if (selected != null)
                {
                    Debug.LogWarning("CheckpointManager: ID de zona duplicado: " + checkpointPatrolZoneId);
                    return false;
                }
                selected = checkpoint;
            }
            if (selected == null || selected.CreaturePatrolPoints == null ||
                selected.CreaturePatrolPoints.Length == 0)
            {
                Debug.LogWarning("CheckpointManager: no hay waypoints para la zona: " + checkpointPatrolZoneId);
                return false;
            }
            CreatureAI creature = FindAnyObjectByType<CreatureAI>();
            if (creature == null) return false;
            if (relocateCreature)
                creature.ResetToPatrolZone(selected.CreaturePatrolPoints);
            else
                creature.SetPatrolPoints(selected.CreaturePatrolPoints);
            return true;
        }

        private static void ResetPlayerFearFeedback(PlayerRig rig)
        {
            if (rig == null) return;
            PlayerFearFeedback feedback = rig.GetComponentInChildren<PlayerFearFeedback>(true);
            if (feedback != null) feedback.ResetFeedback();
        }

        private void PlayFeedback(AudioClip clip, float pitch)
        {
            if (clip == null) return;
            if (feedbackSource == null)
            {
                // Fuente exclusiva de la UI de progreso: no altera audio ambiental ni del jugador.
                GameObject audioObject = new GameObject("CheckpointAudioFeedback");
                audioObject.transform.SetParent(transform, false);
                feedbackSource = audioObject.AddComponent<AudioSource>();
                feedbackSource.playOnAwake = false;
                feedbackSource.loop = false;
                feedbackSource.spatialBlend = 0f; // Feedback 2D, siempre audible.
            }

            feedbackSource.Stop();
            feedbackSource.clip = clip;
            feedbackSource.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            feedbackSource.volume = feedbackVolume;
            feedbackSource.Play();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Instance = null; }
    }
}