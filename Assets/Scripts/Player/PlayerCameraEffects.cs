using UnityEngine;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(1000)]
    public sealed class PlayerCameraEffects : MonoBehaviour
    {
        [Header("Referencias (autodeteccion si estan vacias)")]
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerInputController input;
        [SerializeField] private CharacterController characterController;

        [Header("Movimiento al mirar - Sway")]
        [SerializeField] private bool enableSway = true;
        [SerializeField, Range(0f, 3f)] private float swayRollDegrees = 0.55f;
        [SerializeField, Range(0f, 3f)] private float swayPitchDegrees = 0.25f;
        [SerializeField, Range(0f, 0.03f)] private float swayPosition = 0.004f;
        [SerializeField, Min(1f)] private float swaySmoothing = 11f;
        [SerializeField, Min(0.01f)] private float inputForFullSway = 9f;

        [Header("Movimiento de pasos - Head Bob")]
        [SerializeField] private bool enableHeadBob = true;
        [SerializeField, Range(0f, 0.08f)] private float walkBobAmplitude = 0.014f;
        [SerializeField, Range(0f, 0.08f)] private float runBobAmplitude = 0.025f;
        [SerializeField, Range(0f, 0.08f)] private float crouchBobAmplitude = 0.007f;
        [SerializeField, Range(0.1f, 20f)] private float walkBobFrequency = 8f;
        [SerializeField, Range(0.1f, 20f)] private float runBobFrequency = 12f;
        [SerializeField, Range(0.1f, 20f)] private float crouchBobFrequency = 5f;
        [SerializeField, Min(1f)] private float bobSmoothing = 10f;
        [SerializeField, Min(0.01f)] private float minimumMotionSpeed = 0.12f;

        [Header("Comodidad")]
        [SerializeField, Range(0f, 1f)] private float motionIntensity = 1f;
        [SerializeField] private bool suppressEffectsWhenHidden = true;

        [Header("Feedback de peligro (gestionado por PlayerFearFeedback)")]
        [SerializeField, Range(0f, 0.04f)] private float chaseShakePosition = 0.006f;
        [SerializeField, Range(0f, 2f)] private float chaseShakeDegrees = 0.42f;
        [SerializeField, Range(0.1f, 20f)] private float shakeFrequency = 10f;
        private float fearDanger;
        private float fearChase;

        /// <summary>Actualiza la intensidad del miedo sin interferir con la rotacion del jugador.</summary>
        public void SetFearFeedback(float danger, float chase)
        {
            fearDanger = Mathf.Clamp01(danger);
            fearChase = Mathf.Clamp01(chase);
        }

        private Vector2 smoothedLook;
        private Vector3 swayOffset;
        private Vector3 bobOffset;
        private float bobPhase;
        private Vector3 lastAppliedPosition;
        private Quaternion lastAppliedRotation = Quaternion.identity;
        private bool applied;

        private void Awake()
        {
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
            if (input == null) input = GetComponentInParent<PlayerInputController>();
            if (characterController == null) characterController = GetComponentInParent<CharacterController>();
        }

        private void LateUpdate()
        {
            // Retira primero solo el offset que este componente aplico el frame anterior.
            // Asi se respetan los cambios de postura / giro hechos por PlayerMotor.
            RemovePreviousEffect();

            if (motor == null || input == null || characterController == null)
                return;

            bool playing = GameStateManager.Instance == null ||
                           GameStateManager.Instance.State == GameState.Playing;
            if (!playing)
            {
                ResetMotion();
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool hidden = suppressEffectsWhenHidden && motor.IsHidden;
            float intensity = hidden ? 0f : motionIntensity;
            Vector2 look = enableSway && intensity > 0f ? input.Look : Vector2.zero;
            look = Vector2.ClampMagnitude(look / Mathf.Max(0.01f, inputForFullSway), 1f);
            float lookBlend = 1f - Mathf.Exp(-swaySmoothing * dt);
            smoothedLook = Vector2.Lerp(smoothedLook, look, lookBlend);

            Vector3 targetSway = new Vector3(-smoothedLook.x * swayPosition, -smoothedLook.y * swayPosition, 0f) * intensity;
            swayOffset = Vector3.Lerp(swayOffset, targetSway, lookBlend);

            Vector3 velocity = characterController.velocity;
            float planarSpeed = new Vector2(velocity.x, velocity.z).magnitude;
            bool walking = !hidden && enableHeadBob && characterController.isGrounded &&
                           planarSpeed > minimumMotionSpeed;

            float amplitude = motor.IsCrouched ? crouchBobAmplitude : motor.IsRunning ? runBobAmplitude : walkBobAmplitude;
            float frequency = motor.IsCrouched ? crouchBobFrequency : motor.IsRunning ? runBobFrequency : walkBobFrequency;
            Vector3 targetBob = Vector3.zero;
            if (walking && intensity > 0f)
            {
                bobPhase += dt * frequency;
                targetBob = new Vector3(Mathf.Cos(bobPhase * 0.5f) * amplitude * 0.45f,
                                        Mathf.Sin(bobPhase) * amplitude, 0f) * intensity;
            }
            float bobBlend = 1f - Mathf.Exp(-bobSmoothing * dt);
            bobOffset = Vector3.Lerp(bobOffset, targetBob, bobBlend);

            float chaseStrength = fearChase * intensity;
            float dangerStrength = fearDanger * intensity;
            float shakeStrength = Mathf.Clamp01(chaseStrength + dangerStrength * 0.08f);
            float t = Time.time * shakeFrequency;
            Vector3 fearOffset = new Vector3(
                (Mathf.PerlinNoise(t, 1.31f) - 0.5f) * 2f,
                (Mathf.PerlinNoise(3.75f, t) - 0.5f) * 2f,
                0f) * chaseShakePosition * shakeStrength;
            float fearPitch = (Mathf.PerlinNoise(t, 7.5f) - 0.5f) * 2f * chaseShakeDegrees * shakeStrength;
            float fearRoll = (Mathf.PerlinNoise(9.5f, t) - 0.5f) * 2f * chaseShakeDegrees * shakeStrength;

            lastAppliedPosition = swayOffset + bobOffset + fearOffset;
            lastAppliedRotation = Quaternion.Euler(-smoothedLook.y * swayPitchDegrees * intensity + fearPitch,
                                                    0f,
                                                   -smoothedLook.x * swayRollDegrees * intensity + fearRoll);
            transform.localPosition += lastAppliedPosition;
            transform.localRotation *= lastAppliedRotation;
            applied = true;
        }

        private void RemovePreviousEffect()
        {
            if (!applied) return;
            transform.localPosition -= lastAppliedPosition;
            transform.localRotation *= Quaternion.Inverse(lastAppliedRotation);
            applied = false;
            lastAppliedPosition = Vector3.zero;
            lastAppliedRotation = Quaternion.identity;
        }

        private void ResetMotion()
        {
            smoothedLook = Vector2.zero;
            swayOffset = Vector3.zero;
            bobOffset = Vector3.zero;
            bobPhase = 0f;
        }

        private void OnDisable()
        {
            fearDanger = 0f;
            fearChase = 0f;
            RemovePreviousEffect();
            ResetMotion();
        }

        private void OnDestroy()
        {
            RemovePreviousEffect();
        }

        private void OnValidate()
        {
            inputForFullSway = Mathf.Max(0.01f, inputForFullSway);
            minimumMotionSpeed = Mathf.Max(0.01f, minimumMotionSpeed);
        }
    }
}
