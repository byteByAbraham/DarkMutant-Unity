
using UnityEngine;

namespace DarkMutant
{
    public class PlayerInputController : MonoBehaviour
    {
        private PlayerInputActions inputActions;
        private PlayerInputActions.MovementActions movement;

        public Vector2 Look =>
            movement.Look.ReadValue<Vector2>();
            
        public Vector2 Move =>
            movement.WASD.ReadValue<Vector2>();

        public bool RunHeld =>
            movement.Run.IsPressed();

        public bool CrouchPressed =>
            movement.Crouch.WasPressedThisFrame();

        private void Awake()
        {
            inputActions = new PlayerInputActions();
            movement = inputActions.Movement;
        }

        private void OnEnable()
        {
            movement.Enable();
        }

        private void OnDisable()
        {
            movement.Disable();
        }

        private void OnDestroy()
        {
            inputActions?.Dispose();
        }
    }
}
