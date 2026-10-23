
using UnityEngine;

namespace DarkMutant
{
    public class PlayerRig : MonoBehaviour
    {
        public static PlayerRig Instance { get; private set; }

        private PlayerInputController input;
        private PlayerMotor motor;
        private PlayerHiding hiding;
        private Flashlight flashlight;

        public PlayerInputController Input => input ? input : (input = GetComponent<PlayerInputController>());
        public PlayerMotor Motor => motor ? motor : (motor = GetComponent<PlayerMotor>());
        public PlayerHiding Hiding => hiding ? hiding : (hiding = GetComponent<PlayerHiding>());
        public Flashlight Flashlight => flashlight ? flashlight : (flashlight = GetComponent<Flashlight>());
        
        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }
    }
}
