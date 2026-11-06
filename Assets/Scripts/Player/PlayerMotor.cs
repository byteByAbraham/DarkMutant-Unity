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

        [Header("Headroom Clearance")]
        [SerializeField, Min(0f)] private float standClearanceMargin = 0.02f;
        [SerializeField] private LayerMask standObstructionLayers = ~0;

        [Header("Camera")]
        [SerializeField] private Transform cameraRoot;
        [SerializeField, Range(0.01f, 1f)]
        private float lookSensitivity = 0.1f;
        [SerializeField] private float maxPitch = 85f;

        [Header("Physics")]
        [SerializeField] private float gravity = -20f;

        [Header("Footsteps")]
        [SerializeField, Min(0.1f)]
        private float walkStepInterval = 0.5f;
        [SerializeField, Min(0.1f)]
        private float runStepInterval = 0.3f;
        [SerializeField, Min(0.1f)]
        private float crouchStepInterval = 0.75f;

        [Header("Noise Debug")]
        [SerializeField] private bool showNoiseDebug = true;

        private float lastNoiseRadius;

        private CharacterController controller;
        private PlayerInputController input;

        private float pitch;
        private float verticalVelocity;
        private float currentHeight;
        private float currentEyeHeight;
        private float footstepTimer;

        private bool crouched;
        private bool running;
        private bool isHidden;

        // Reutilizado para evitar asignaciones cada frame al comprobar espacio.
        private readonly Collider[] standHits = new Collider[32];

        public Transform CameraRoot => cameraRoot;

        private float hiddenBaseYaw;
        private float hiddenYawLimit;
        private float hiddenPitchLimit;

        public bool IsCrouched => crouched;
        public bool IsRunning => running;
        public bool IsHidden => isHidden;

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
                        cameraRoot = cam.transform.parent != transform ? cam.transform.parent : cam.transform;
                    }
                }
            }

            currentHeight = standingHeight;
            currentEyeHeight = standingEyeHeight;

            controller.height = standingHeight;
            controller.center = new Vector3(0f, standingHeight / 2f, 0f);

            if (cameraRoot != null)
            {
                cameraRoot.localPosition = new Vector3(0f, standingEyeHeight, 0f);
            }
        }

        private void Update()
        {
            if (GameStateManager.Instance != null &&
                GameStateManager.Instance.State != GameState.Playing)
            {
                footstepTimer = 0f;
                return;
            }

            HandleLook();

            if (!isHidden)
            {
                HandleCrouch();
                HandleMovement();
            }
            else
            {
                footstepTimer = 0f;
                running = false;
            }

            UpdatePosture();
        }

        private void HandleLook()
        {
            Vector2 look = input.Look * lookSensitivity * GameSettings.SensitivityMultiplier;

            if (GameSettings.InvertY) look.y = -look.y;

            if (isHidden)
            {
                float currentYawOffset = Mathf.DeltaAngle(
                    hiddenBaseYaw,
                    transform.eulerAngles.y
                );

                float targetYawOffset = Mathf.Clamp(
                    currentYawOffset + look.x,
                    -hiddenYawLimit,
                    hiddenYawLimit
                );

                transform.rotation = Quaternion.Euler(
                    0f,
                    hiddenBaseYaw + targetYawOffset,
                    0f
                );
            }
            else
            {
                transform.Rotate(0f, look.x, 0f);
            }

            float pitchLimit = isHidden ? hiddenPitchLimit : maxPitch;

            pitch = Mathf.Clamp(
                pitch - look.y,
                -pitchLimit,
                pitchLimit
            );

            if (cameraRoot != null)
            {
                cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
        }

        private void HandleCrouch()
        {
            if (!input.CrouchPressed) return;

            if (crouched)
            {
                if (!CanStand())
                {
                    // Se mantiene agachado y no se cambia la altura de la cápsula.
                    GameEvents.ShowMessage("No hay espacio para levantarse.");
                    return;
                }
                crouched = false;
            }
            else crouched = true;
        }

        /// <summary>
        /// Comprueba el volumen de la cápsula en postura de pie.
        /// Excluye los colliders propios y los triggers, pero respeta paredes y techos.
        /// </summary>
        public bool CanStand()
        {
            if (controller == null) return false;

            float scaleY = Mathf.Abs(transform.lossyScale.y);
            float scaleXZ = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
            float radius = Mathf.Max(0.01f, controller.radius * scaleXZ - controller.skinWidth);
            float desiredHeight = Mathf.Max(standingHeight * scaleY, radius * 2f);
            float margin = Mathf.Max(0f, standClearanceMargin);

            // Mantiene la base de la cápsula sobre el suelo. Un pequeño margen
            // superior detecta también techos que quedarían demasiado ajustados.
            Vector3 basePoint = transform.TransformPoint(new Vector3(0f, 0f, 0f));
            Vector3 bottom = basePoint + Vector3.up * (radius + 0.025f);
            Vector3 top = basePoint + Vector3.up * (desiredHeight - radius + margin);
            if (top.y < bottom.y) top = bottom;

            int count = Physics.OverlapCapsuleNonAlloc(
                bottom, top, radius, standHits, standObstructionLayers,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider candidate = standHits[i];
                if (candidate == null) continue;
                if (candidate.transform == transform || candidate.transform.IsChildOf(transform)) continue;
                if (transform.IsChildOf(candidate.transform)) continue;
                return false;
            }

            // Un buffer lleno puede haber truncado la lista: preferir no levantarse.
            return count < standHits.Length;
        }

        private void HandleMovement()
        {
            Vector2 move = input.Move;

            Vector3 direction = transform.right * move.x + transform.forward * move.y;

            direction = Vector3.ClampMagnitude(direction, 1f);

            bool moving = direction.sqrMagnitude > 0.001f;

            running = moving && !crouched && input.RunHeld;

            float speed = crouched ? crouchSpeed : running ? runSpeed : walkSpeed;

            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = direction * speed + Vector3.up * verticalVelocity;

            controller.Move(velocity * Time.deltaTime);

            HandleFootsteps(moving);
        }

        private void HandleFootsteps(bool moving)
        {
            if (!moving || !controller.isGrounded || isHidden)
            {
                footstepTimer = 0f;
                lastNoiseRadius = 0f;
                return;
            }

            float interval = crouched ? crouchStepInterval : running ? runStepInterval : walkStepInterval;

            footstepTimer += Time.deltaTime;

            if (footstepTimer >= interval)
            {
                float radius = NoiseEmitter.FootstepRadius(crouched, running, WeatherState.IsRainingAt(transform.position));
                lastNoiseRadius = radius;

                NoiseEmitter.Emit(transform.position, radius, NoiseKind.Footstep);

                footstepTimer = 0f;
            }
        }

        private void UpdatePosture()
        {
            // También protege cuando un techo se introduce durante la transición.
            if (!crouched && currentHeight < standingHeight - 0.01f && !CanStand())
                crouched = true;

            float targetHeight = crouched ? crouchHeight : standingHeight;

            float targetEyeHeight = crouched ? crouchEyeHeight : standingEyeHeight;

            float t = 1f - Mathf.Exp(-postureLerpSpeed * Time.deltaTime);

            currentHeight = Mathf.Lerp(currentHeight, targetHeight, t);
            currentEyeHeight = Mathf.Lerp(currentEyeHeight, targetEyeHeight, t);

            controller.height = currentHeight;
            controller.center = new Vector3(0f, currentHeight / 2f, 0f);

            if (cameraRoot != null)
            {
                cameraRoot.localPosition = new Vector3(0f, currentEyeHeight, 0f);
            }
        }

        public void TeleportTo(Vector3 position, float yaw)
        {
            bool wasEnabled = controller.enabled;

            controller.enabled = false;

            transform.SetPositionAndRotation(
                position,
                Quaternion.Euler(0f, yaw, 0f)
            );

            controller.enabled = wasEnabled;

            verticalVelocity = 0f;

            footstepTimer = 0f;
        }

        public void EnterHidden(
            float yaw,
            float yawLimit,
            float pitchLimit)
        {
            isHidden = true;

            hiddenBaseYaw = yaw;
            hiddenYawLimit = Mathf.Max(0f, yawLimit);
            hiddenPitchLimit = Mathf.Clamp(pitchLimit, 0f, maxPitch);

            pitch = Mathf.Clamp(
                pitch,
                -hiddenPitchLimit,
                hiddenPitchLimit
            );

            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            if (cameraRoot != null)
            {
                cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            verticalVelocity = 0f;
            running = false;

            footstepTimer = 0f;
        }

        public void ExitHidden(bool restoreCrouch)
        {
            isHidden = false;
            crouched = restoreCrouch;

            pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);

            verticalVelocity = 0f;

            if (cameraRoot != null)
            {
                cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            footstepTimer = 0f;
        }

        public void ResetForRespawn()
        {
            isHidden = false;
            crouched = false;
            running = false;
            pitch = 0f;
            verticalVelocity = 0f;
            currentHeight = standingHeight;
            currentEyeHeight = standingEyeHeight;
            footstepTimer = 0f;

            controller.height = standingHeight;
            controller.center = new Vector3(0f, standingHeight / 2f, 0f);

            if (cameraRoot != null)
            {
                cameraRoot.localPosition = new Vector3(0f, standingEyeHeight, 0f);
                cameraRoot.localRotation = Quaternion.identity;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!showNoiseDebug || !Application.isPlaying)
                return;

            if (lastNoiseRadius <= 0f)
                return;

            Gizmos.color = new Color(1f, 0.55f, 0f, 1f);

            Gizmos.DrawWireSphere(
                transform.position,
                lastNoiseRadius
            );
        }

    }
}