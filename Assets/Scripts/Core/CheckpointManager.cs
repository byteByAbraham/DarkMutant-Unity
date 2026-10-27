
using UnityEngine;

namespace DarkMutant
{
    public class CheckpointManager : MonoBehaviour
    {
        public static CheckpointManager Instance { get; private set; }

        private Vector3 checkpointPosition;
        private float checkpointYaw;
        private bool hasCheckpoint;
        private GameProgress.Snapshot checkpointProgress;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            PlayerRig rig = PlayerRig.Instance;
            if (rig != null && !hasCheckpoint)
                SetCheckpoint(rig.transform.position, rig.transform.eulerAngles.y);
        }

        public void SetCheckpoint(Vector3 position, float yaw)
        {
            checkpointPosition = position;
            checkpointYaw = yaw;
            checkpointProgress = GameProgress.TakeSnapshot();
            hasCheckpoint = true;
        }

        public void Retry()
        {
            PlayerRig rig = PlayerRig.Instance;
            GameStateManager gameState = GameStateManager.Instance;
            CreatureAI creature = FindAnyObjectByType<CreatureAI>();

            if (rig == null || gameState == null || !hasCheckpoint) return;
            if (gameState.State != GameState.Captured) return;

            if (rig.Hiding != null && rig.Hiding.IsHidden) rig.Hiding.Exit();
            
            GameProgress.Restore(checkpointProgress);

            rig.Motor.ResetForRespawn();
            rig.Motor.TeleportTo(checkpointPosition, checkpointYaw);

            if (rig.Flashlight != null)
            {
                rig.Flashlight.ForceOff();
                rig.Flashlight.EnsureRespawnMinimum();
            }

            if (creature != null) creature.ResetToStart();

            gameState.Restart();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }
    }
}