using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering.Universal;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CreatureAI))]
    public sealed class CreatureCaptureJumpscare : MonoBehaviour
    {
        [Header("Animacion de Jereth")]
        [SerializeField] private AnimationClip jumpscareClip;
        [SerializeField, Min(0.2f)] private float maximumDuration = 2.2f;

        [Header("Camara del jumpscare")]
        [Tooltip("Opcional: punto de la cara. Si falta, se busca el hueso Head del modelo.")]
        [SerializeField] private Transform focusPoint;
        [SerializeField, Min(0.35f)] private float cameraDistance = 0.65f;
        [SerializeField] private float cameraHeight = 1.55f;
        [SerializeField] private float targetHeight = 1.5f;
        [SerializeField, Range(35f, 100f)] private float fieldOfView = 48f;

        [Header("Visibilidad")]
        [Tooltip("Luz lateral tenue que revela el rostro solo durante la animacion del jumpscare.")]
        [SerializeField] private bool addTemporaryLight = true;
        [SerializeField, Min(0f)] private float lightIntensity = 0.15f;
        [SerializeField, Min(0.5f)] private float lightRange = 2f;
        [SerializeField] private Color lightColor = new Color(0.82f, 0.9f, 1f);
        [Tooltip("Posicion de la luz respecto a la camara: lateral, elevada y fuera del eje frontal.")]
        [SerializeField] private Vector3 lightOffset = new Vector3(0.45f, 0.25f, 0f);

        [Header("Audio")]
        [SerializeField] private AudioClip jumpscareSound;
        [SerializeField, Range(0f, 1f)] private float soundVolume = 0.9f;

        private Animator animator;
        private NavMeshAgent agent;
        private Camera playerCamera;
        private Camera jumpCamera;
        private GameObject jumpCameraObject;
        private Light fillLight;
        private PlayerMotor playerMotor;
        private PlayerInputController playerInput;
        private PlayerCameraEffects cameraEffects;
        private bool playerCameraWasEnabled;
        private bool motorWasEnabled;
        private bool inputWasEnabled;
        private bool effectsWereEnabled;
        private bool agentWasStopped;
        private bool animatorAppliedRootMotion;
        private AnimatorCullingMode animatorCullingMode;
        private Transform head;
        private Vector3 cameraDirection;
        private PlayableGraph graph;
        private Coroutine sequence;
        private bool active;

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            agent = GetComponent<NavMeshAgent>();
        }

        private void OnEnable()
        {
            GameStateManager.StateChanged += OnGameStateChanged;
        }

        private void OnDisable()
        {
            GameStateManager.StateChanged -= OnGameStateChanged;
            Restore();
        }

        public bool BeginCapture()
        {
            if (active) return true;
            if (jumpscareClip == null || animator == null)
            {
                Debug.LogWarning("[Jereth Jumpscare] Asigna Jumpscare Clip y comprueba el Animator de Jereth.", this);
                return false;
            }

            PlayerRig rig = PlayerRig.Instance;
            if (rig == null || rig.Motor == null) return false;
            playerMotor = rig.Motor;
            playerInput = rig.Input;
            playerCamera = playerMotor.GetComponentInChildren<Camera>(true);
            if (playerCamera == null) playerCamera = Camera.main;
            if (playerCamera == null)
            {
                Debug.LogWarning("[Jereth Jumpscare] No se encontro una camara del jugador.", this);
                return false;
            }

            active = true;
            cameraEffects = playerCamera.GetComponent<PlayerCameraEffects>();
            motorWasEnabled = playerMotor.enabled;
            inputWasEnabled = playerInput != null && playerInput.enabled;
            effectsWereEnabled = cameraEffects != null && cameraEffects.enabled;
            playerCameraWasEnabled = playerCamera.enabled;
            agentWasStopped = agent != null && agent.isOnNavMesh && agent.isStopped;
            animatorAppliedRootMotion = animator.applyRootMotion;
            animatorCullingMode = animator.cullingMode;
            head = ResolveHead();
            // El frente del modelo da un encuadre frontal incluso al capturar desde un lateral.
            cameraDirection = Vector3.ProjectOnPlane(animator.transform.forward, Vector3.up).normalized;
            if (cameraDirection.sqrMagnitude < 0.001f) cameraDirection = transform.forward;

            if (playerInput != null) playerInput.enabled = false;
            playerMotor.enabled = false;
            if (cameraEffects != null) cameraEffects.enabled = false;
            if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            jumpCameraObject = new GameObject("Jereth_JumpscareCamera_Temporary");
            jumpCamera = jumpCameraObject.AddComponent<Camera>();
            jumpCamera.CopyFrom(playerCamera);
            // CopyFrom solo copia Camera; URP guarda el posprocesado en otro componente.
            // Mantener los mismos volumenes y tonemapping al cambiar de camara.
            if (playerCamera.TryGetComponent<UniversalAdditionalCameraData>(out var sourceCameraData))
            {
                var cameraData = jumpCameraObject.AddComponent<UniversalAdditionalCameraData>();
                cameraData.renderPostProcessing = sourceCameraData.renderPostProcessing;
                cameraData.volumeLayerMask = sourceCameraData.volumeLayerMask;
                cameraData.volumeTrigger = sourceCameraData.volumeTrigger != null
                    ? sourceCameraData.volumeTrigger : playerCamera.transform;
                cameraData.renderShadows = sourceCameraData.renderShadows;
                cameraData.antialiasing = sourceCameraData.antialiasing;
                cameraData.antialiasingQuality = sourceCameraData.antialiasingQuality;
            }
            jumpCamera.fieldOfView = fieldOfView;
            jumpCamera.nearClipPlane = 0.03f;
            jumpCamera.depth = playerCamera.depth + 1f;
            // La camara de jumpscare sustituye a la camara de gameplay; no duplica AudioListener.
            PositionCamera();
            playerCamera.enabled = false;

            if (addTemporaryLight)
            {
                var lightObject = new GameObject("Jereth_LateralFill_Temporary");
                lightObject.transform.SetParent(jumpCameraObject.transform, false);
                lightObject.transform.localPosition = lightOffset;
                fillLight = lightObject.AddComponent<Light>();
                fillLight.type = LightType.Spot;
                fillLight.intensity = lightIntensity;
                fillLight.range = lightRange;
                fillLight.color = lightColor;
                fillLight.spotAngle = 70f;
                fillLight.innerSpotAngle = 35f;
                fillLight.shadows = LightShadows.Soft;
                fillLight.shadowBias = 0.01f;
                fillLight.shadowNormalBias = 0.1f;
            }

            graph = PlayableGraph.Create("JerethCaptureJumpscare");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var clip = AnimationClipPlayable.Create(graph, jumpscareClip);
            var output = AnimationPlayableOutput.Create(graph, "Jereth", animator);
            output.SetSourcePlayable(clip);
            graph.Play();
            graph.Evaluate(0f);
            PositionCamera();

            if (jumpscareSound != null)
                AudioSource.PlayClipAtPoint(jumpscareSound, playerCamera.transform.position, soundVolume);

            Debug.Log("[Jereth Jumpscare] Camara temporal activa y animacion iniciada: " + jumpscareClip.name, this);
            sequence = StartCoroutine(PlaySequence());
            return true;
        }

        private IEnumerator PlaySequence()
        {
            float duration = Mathf.Min(jumpscareClip.length > 0 ? jumpscareClip.length : maximumDuration, maximumDuration);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            sequence = null;
            if (GameStateManager.Instance != null)
                GameStateManager.Instance.SetCaptured();
        }

        private void LateUpdate()
        {
            if (active && jumpCamera != null)
                PositionCamera();
        }

        private void PositionCamera()
        {
            if (jumpCamera == null) return;
            Vector3 focus = head != null ? head.position : transform.position + Vector3.up * targetHeight;
            // Seguir la cabeza tambien en posicion mantiene el primer plano al inclinarse Jereth.
            Vector3 pos = focus + cameraDirection * cameraDistance
                + Vector3.up * (cameraHeight - targetHeight);
            Vector3 look = focus - pos;
            if (look.sqrMagnitude < 0.001f) look = -cameraDirection;
            jumpCamera.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look.normalized, Vector3.up));
            if (fillLight != null)
            {
                Vector3 lightDirection = focus - fillLight.transform.position;
                if (lightDirection.sqrMagnitude > 0.001f)
                    fillLight.transform.rotation = Quaternion.LookRotation(lightDirection, Vector3.up);
            }
        }

        private Transform ResolveHead()
        {
            if (focusPoint != null) return focusPoint;
            if (animator.isHuman)
            {
                Transform humanoidHead = animator.GetBoneTransform(HumanBodyBones.Head);
                if (humanoidHead != null) return humanoidHead;
            }
            foreach (Transform bone in animator.GetComponentsInChildren<Transform>(true))
            {
                string boneName = bone.name;
                int separator = boneName.LastIndexOf(':');
                if (separator >= 0) boneName = boneName.Substring(separator + 1);
                if (string.Equals(boneName, "Head", System.StringComparison.OrdinalIgnoreCase))
                    return bone;
            }
            return null;
        }

        private void OnGameStateChanged(GameState state)
        {
            if (active && state == GameState.Captured && fillLight != null)
                fillLight.enabled = false;
            if (active && state == GameState.Playing) Restore();
        }

        /// <summary>
        /// Cierra la captura antes de que la IA restablezca la posicion y la patrulla.
        /// Asi el evento Playing no vuelve a aplicar el isStopped de la captura.
        /// </summary>
        public void RestoreBeforeRespawn()
        {
            Restore();
        }

        private void Restore()
        {
            if (!active) return;
            active = false;
            if (sequence != null) { StopCoroutine(sequence); sequence = null; }
            if (graph.IsValid()) graph.Destroy();
            if (animator != null)
            {
                animator.applyRootMotion = animatorAppliedRootMotion;
                animator.cullingMode = animatorCullingMode;
                if (animator.isActiveAndEnabled) animator.Rebind();
            }
            if (agent != null && agent.isOnNavMesh) agent.isStopped = agentWasStopped;
            if (jumpCameraObject != null)
            {
                if (fillLight != null) fillLight.enabled = false;
                jumpCamera.enabled = false;
                Destroy(jumpCameraObject);
                jumpCameraObject = null;
                jumpCamera = null;
                fillLight = null;
            }
            if (playerCamera != null) playerCamera.enabled = playerCameraWasEnabled;
            if (cameraEffects != null) cameraEffects.enabled = effectsWereEnabled;
            if (playerMotor != null) playerMotor.enabled = motorWasEnabled;
            if (playerInput != null) playerInput.enabled = inputWasEnabled;
        }
    }
}
