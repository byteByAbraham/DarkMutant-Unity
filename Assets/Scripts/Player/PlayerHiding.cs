
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkMutant
{
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerHiding : MonoBehaviour
    {
        private PlayerMotor motor;
        private PlayerInputActions inputActions;
        private HidingSpot current;
        private bool wasCrouched;

        private bool canExit;

        public bool IsHidden => current != null;
        public HidingSpot CurrentSpot => current;

        public event Action<bool, HidingSpot> HiddenChanged;

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            inputActions = new PlayerInputActions();
        }

        private void OnEnable()
        {
            inputActions?.Movement.Enable();
        }

        private void OnDisable()
        {
            inputActions?.Movement.Disable();
        }

        private void OnDestroy()
        {
            inputActions?.Dispose();
        }


        private void Update()
        {
            if (!IsHidden)
                return;

            if (GameStateManager.Instance != null &&
                GameStateManager.Instance.State != GameState.Playing)
                return;


            if (!canExit)
            {
                if (!inputActions.Movement.Interact.IsPressed())
                    canExit = true;

                return;
            }

            if (inputActions.Movement.Interact.WasPressedThisFrame())
                Exit();
        }


        public bool TryEnter(HidingSpot spot)
        {
            if (spot == null || IsHidden)
                return false;

            if (GameStateManager.Instance != null &&
                GameStateManager.Instance.State != GameState.Playing)
                return false;

            if (spot.Occupied)
            {
                GameEvents.ShowMessage("No puedes esconderte aquí.");
                return false;
            }

            if (spot.ExitPoint == null)
            {
                GameEvents.ShowMessage("Este escondite no tiene punto de salida.");
                return false;
            }

            wasCrouched = motor.IsCrouched;

            motor.TeleportTo(
                spot.HidePoint.position,
                spot.HidePoint.eulerAngles.y
            );

            motor.EnterHidden(
                spot.HidePoint.eulerAngles.y,
                spot.YawLimit,
                spot.PitchLimit
            );

            spot.Occupied = true;
            current = spot;
            canExit = false;

            HiddenChanged?.Invoke(true, spot);
            GameEvents.ShowMessage("Te has escondido.");

            return true;
        }

        public void Exit()
        {
            if (!IsHidden)
                return;

            HidingSpot spot = current;

            current = null;
            spot.Occupied = false;

            motor.TeleportTo(
                spot.ExitPoint.position,
                spot.ExitPoint.eulerAngles.y
            );

            motor.ExitHidden(wasCrouched);

            HiddenChanged?.Invoke(false, spot);
            GameEvents.ShowMessage("Has salido del escondite.");
        }
    }
}
