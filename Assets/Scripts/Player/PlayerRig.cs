using UnityEngine;

namespace DarkMutant
{
    public class PlayerRig : MonoBehaviour
    {
        public static PlayerRig Instance { get; private set; }

        private PlayerInputController input;
        private PlayerMotor motor;


        public PlayerInputController Input => input ? input : (input = GetComponent<PlayerInputController>());
        public PlayerMotor Motor => motor ? motor : (motor = GetComponent<PlayerMotor>());
        private void Awake()
        {
            Instance = this;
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
