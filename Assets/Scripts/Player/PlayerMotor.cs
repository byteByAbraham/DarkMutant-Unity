
using UnityEngine;

namespace DarkMutant
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputController))]
    public class PlayerMotor : MonoBehaviour
    {
        [Header("Velocities")]
        [SerializeField] private float walkSpeed = 2.5f;
        [SerializeField] private float runSpeed = 4.5f;
        [SerializeField] private float crouchSpeed = 1.2f;

        [Header("Postures")]
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchHeight = 1.1f;
        [SerializeField] private float standingEyeHeight = 1.6f;
        [SerializeField] private float crouchEyeHeight = 1f;
        [SerializeField] private float postureLerpSpeed = 10f;

        [Header("Camera")]
        [SerializeField] private Transform cameraRoot;
        [SerializeField, Range(0.01f, 1f)]
        private float lookSensitivity = 0.1f;
        [SerializeField] private float maxPitch = 85f;

        [Header("Physics")]
        [SerializeField] private float gravity = -20f;

        private CharacterController controller;
        private PlayerInputController input;

        private float pitch;
        private float verticalVelocity;
        private float currentHeight;
        private float currentEyeHeight;
        private bool crouched;
        private bool running;

        public bool IsCrouched => crouched;
        public bool IsRunning => running;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputController>();

            if (cameraRoot == null)
            {
                Transform found = transform.Find("CameraRoot");

                if (found != null)
                {
                    cameraRoot = found;
                }
                else
                {
                    Camera cam = GetComponentInChildren<Camera>();

                    if (cam != null)
                    {
                        cameraRoot = cam.transform.parent != transform
                            ? cam.transform.parent
                            : cam.transform;
                    }
                }
            }

            currentHeight = standingHeight;
            currentEyeHeight = standingEyeHeight;

            controller.height = standingHeight;
            controller.center = new Vector3(
                0f, standingHeight / 2f, 0f
            );

            if (cameraRoot != null)
            {
                cameraRoot.localPosition =
                    new Vector3(0f, standingEyeHeight, 0f);
            }
        }

        private void Update()
        {
            if (GameStateManager.Instance != null &&
                GameStateManager.Instance.State != GameState.Playing)
            {
                return;
            }

            HandleLook();
            HandleCrouch();
            HandleMovement();
            UpdatePosture();
        }

        private void HandleLook()
        {
            Vector2 look = input.Look * lookSensitivity;

            transform.Rotate(0f, look.x, 0f);

            pitch = Mathf.Clamp(
                pitch - look.y,
                -maxPitch,
                maxPitch
            );

            if (cameraRoot != null)
            {
                cameraRoot.localRotation =
                    Quaternion.Euler(pitch, 0f, 0f);
            }
        }

        private void HandleCrouch()
        {
            if (input.CrouchPressed)
            {
                crouched = !crouched;
            }
        }

        private void HandleMovement()
        {
            Vector2 move = input.Move;

            Vector3 direction =
                transform.right * move.x +
                transform.forward * move.y;

            direction = Vector3.ClampMagnitude(direction, 1f);

            bool moving = direction.sqrMagnitude > 0.001f;

            running = moving && !crouched && input.RunHeld;

            float speed = crouched
                ? crouchSpeed
                : running ? runSpeed : walkSpeed;

            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity =
                direction * speed +
                Vector3.up * verticalVelocity;

            controller.Move(velocity * Time.deltaTime);
        }

        private void UpdatePosture()
        {
            float targetHeight = crouched
                ? crouchHeight
                : standingHeight;

            float targetEyeHeight = crouched
                ? crouchEyeHeight
                : standingEyeHeight;

            float t = 1f - Mathf.Exp(
                -postureLerpSpeed * Time.deltaTime
            );

            currentHeight = Mathf.Lerp(
                currentHeight, targetHeight, t
            );

            currentEyeHeight = Mathf.Lerp(
                currentEyeHeight, targetEyeHeight, t
            );

            controller.height = currentHeight;
            controller.center = new Vector3(
                0f, currentHeight / 2f, 0f
            );

            if (cameraRoot != null)
            {
                cameraRoot.localPosition = new Vector3(
                    0f, currentEyeHeight, 0f
                );
            }
        }
    }
}
