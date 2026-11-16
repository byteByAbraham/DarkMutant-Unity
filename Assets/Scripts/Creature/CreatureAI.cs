using UnityEngine;
using UnityEngine.AI;

namespace DarkMutant
{
    public enum CreatureState
    {
        Patrol,
        Investigate,
        Chase,
        Search,
        Captured
    }

    [RequireComponent(typeof(NavMeshAgent))]
    public class CreatureAI : MonoBehaviour
    {
        [Header("Patrol")]
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField] private float patrolWait = 2f;
        [SerializeField] private float patrolPointTolerance = 0.5f;

        [Header("Perception")]
        [SerializeField] private float visionAngle = 70f;
        [SerializeField] private float dryVisionRange = 10f;
        [SerializeField] private float rainVisionRange = 7f;
        [SerializeField] private float standingConfirmTime = 0.8f;
        [SerializeField] private float crouchedConfirmTime = 1.2f;
        [SerializeField] private float loseSightTime = 3f;
        [SerializeField] private LayerMask obstacleMask = ~0;
        [SerializeField] private float closeDetectionDistance = 2.5f;

        [Header("Visual Debug")]
        [SerializeField] private bool showVisionDebug = true;
        [SerializeField] private bool showDestinationDebug = true;
        [SerializeField] private bool showStateDebug = true;
        private bool debugCanSeePlayer;

        [Header("Noise Debug")]
        [SerializeField] private bool showNoiseDebug = true;
        [SerializeField, Min(1f)] private float noiseDebugDuration = 5f;

        private Vector3 lastNoiseDebugPosition;
        private float lastNoiseDebugRadius;
        private NoiseKind lastNoiseDebugKind;
        private float lastNoiseDebugTime;
        private bool hasNoiseDebug;

        [Header("Investigation")]
        [SerializeField] private float investigateWait = 4f;
        [SerializeField, Min(1f)] private float investigateTravelTimeout = 12f;
        [SerializeField] private float searchRadius = 3f;
        [SerializeField] private float searchDuration = 6f;

        [Header("Chase and Capture")]
        [SerializeField] private float captureDistance = 3f;
        [SerializeField] private float captureTime = 0.6f;

        public CreatureState State { get; private set; } = CreatureState.Patrol;

        private NavMeshAgent agent;
        private PlayerRig player;
        private PlayerMotor motor;
        private PlayerHiding hiding;

        private Vector3 startPosition;
        private Quaternion startRotation;
        private Vector3 lastKnownPosition;
        private Vector3 investigationPosition;

        private int patrolIndex;
        private float waitTimer;
        private float sightTimer;
        private float lostSightTimer;
        private float stateTimer;
        private float investigationTravelTimer;
        private float captureTimer;
        private float nextSearchMoveTime;
        private bool hasTarget;
        private bool subscribedToHiding;
        private RaycastHit[] sightHits = new RaycastHit[16];

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            startPosition = transform.position;
            startRotation = transform.rotation;
        }

        private void OnEnable()
        {
            NoiseEmitter.NoiseEmitted += OnNoise;
        }

        private void Start()
        {
            ResolvePlayer();

            if (agent.isOnNavMesh)
                EnterPatrol();
            else
                Debug.LogWarning("CreatureAI: la criatura no está sobre un NavMesh.", this);
        }

        private void Update()
        {
            GameStateManager gameState = GameStateManager.Instance;

            if (gameState != null && gameState.State != GameState.Playing)
                return;

            if (!agent.isOnNavMesh)
                return;

            ResolvePlayer();

            if (player == null || motor == null)
                return;

            bool hidden = hiding != null && hiding.IsHidden;
            bool visible = !hidden && CanSeePlayer();
            debugCanSeePlayer = visible;

            if (visible)
            {
                lastKnownPosition = GetPlayerPosition();
                hasTarget = true;
                lostSightTimer = 0f;

                sightTimer += Time.deltaTime;
                float confirmTime = motor.IsCrouched
                    ? crouchedConfirmTime
                    : standingConfirmTime;

                if (sightTimer >= confirmTime && State != CreatureState.Chase)
                    EnterChase();
            }
            else
            {
                sightTimer = 0f;

                if (State == CreatureState.Chase)
                {
                    lostSightTimer += Time.deltaTime;

                    if (lostSightTimer >= loseSightTime)
                        EnterSearch();
                }
            }

            switch (State)
            {
                case CreatureState.Patrol:
                    UpdatePatrol();
                    break;

                case CreatureState.Investigate:
                    UpdateInvestigate();
                    break;

                case CreatureState.Chase:
                    UpdateChase(visible);
                    break;

                case CreatureState.Search:
                    UpdateSearch();
                    break;

                case CreatureState.Captured:
                    agent.isStopped = true;
                    break;
            }
        }

        private void ResolvePlayer()
        {
            PlayerRig resolvedPlayer = PlayerRig.Instance;
            PlayerHiding resolvedHiding = resolvedPlayer != null ? resolvedPlayer.Hiding : null;

            // Evita mantener el evento del jugador anterior tras un reintento o recarga.
            if (subscribedToHiding && hiding != resolvedHiding)
            {
                if (hiding != null) hiding.HiddenChanged -= OnHiddenChanged;
                subscribedToHiding = false;
            }

            player = resolvedPlayer;
            motor = player != null ? player.Motor : null;
            hiding = resolvedHiding;

            if (hiding != null && !subscribedToHiding)
            {
                hiding.HiddenChanged += OnHiddenChanged;
                subscribedToHiding = true;
            }
        }

        private Vector3 GetPlayerPosition()
        {
            return motor != null ? motor.transform.position : player.transform.position;
        }


        private bool CanSeePlayer()
        {
            if (player == null || motor == null)
                return false;

            Vector3 playerPosition = GetPlayerPosition();
            if (ProtectedZone.IsProtected(playerPosition)) return false;

            Vector3 origin = transform.position + Vector3.up * 1.5f;
            Vector3 target = motor.CameraRoot != null
                ? motor.CameraRoot.position
                : playerPosition + Vector3.up;

            Vector3 direction = target - origin;
            float distance = direction.magnitude;
            float playerDistance = Vector3.Distance(transform.position, playerPosition);

            bool rainingBetween = WeatherState.IsRainingBetween(transform.position, playerPosition);
            float range = rainingBetween ? rainVisionRange : dryVisionRange;

            if (distance > 0.01f && distance <= range)
            {
                bool closeEnough = playerDistance <= closeDetectionDistance;
                bool insideVisionAngle = Vector3.Angle(transform.forward, direction) <= visionAngle * 0.5f;

                if ((closeEnough || insideVisionAngle) &&
                    HasClearLine(origin, target, player.transform, transform))
                    return true;
            }

            return CanDetectByFlashlight();
        }

        private bool CanDetectByFlashlight()
        {
            // La luz no anula las zonas seguras: se ignora al jugador protegido.
            if (ProtectedZone.IsProtected(GetPlayerPosition())) return false;

            Flashlight flashlight = player.Flashlight;

            if (flashlight == null || !flashlight.IsOn)
                return false;

            Transform beam = flashlight.BeamTransform;

            if (beam == null)
                return false;

            Vector3 target = transform.position + Vector3.up;
            Vector3 direction = target - beam.position;
            float distance = direction.magnitude;

            if (distance > flashlight.DetectionRange || distance <= 0.01f)
                return false;

            if (Vector3.Angle(beam.forward, direction) > flashlight.BeamAngle * 0.5f)
                return false;

            return HasClearLine(beam.position, target, transform, player.transform);
        }

        private bool HasClearLine(
            Vector3 origin,
            Vector3 target,
            Transform targetRoot,
            Transform ignoredRoot)
        {
            Vector3 direction = target - origin;
            float distance = direction.magnitude;

            if (distance <= 0.01f)
                return true;

            int hitCount;
            // Un buffer lleno puede omitir el obstáculo más cercano. Ampliar y repetir
            // conserva la detección incluso en zonas con muchos colliders.
            while (true)
            {
                hitCount = Physics.RaycastNonAlloc(origin, direction.normalized, sightHits,
                    distance, obstacleMask, QueryTriggerInteraction.Ignore);
                if (hitCount < sightHits.Length) break;
                System.Array.Resize(ref sightHits, sightHits.Length * 2);
            }

            RaycastHit closestHit = default;
            bool foundHit = false;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = sightHits[i];
                Transform hitTransform = hit.transform;

                if (hitTransform == ignoredRoot || hitTransform.IsChildOf(ignoredRoot))
                    continue;

                if (!foundHit || hit.distance < closestHit.distance)
                {
                    closestHit = hit;
                    foundHit = true;
                }
            }

            if (!foundHit)
                return true;

            return closestHit.transform == targetRoot ||
                   closestHit.transform.IsChildOf(targetRoot);
        }

        private void UpdatePatrol()
        {
            if (patrolPoints == null || patrolPoints.Length == 0)
                return;

            if (agent.pathPending)
                return;

            if (agent.remainingDistance <= patrolPointTolerance)
            {
                waitTimer += Time.deltaTime;

                if (waitTimer >= patrolWait)
                {
                    waitTimer = 0f;
                    patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
                    if (patrolPoints[patrolIndex] != null)
                        MoveTo(patrolPoints[patrolIndex].position);
                }
            }
        }

        private void UpdateInvestigate()
        {
            investigationTravelTimer += Time.deltaTime;

            // Si el NavMesh no permite llegar al origen del sonido, no se bloquea la IA.
            if (!agent.pathPending &&
                (agent.pathStatus == NavMeshPathStatus.PathInvalid ||
                 (agent.hasPath && agent.pathStatus == NavMeshPathStatus.PathPartial)))
            {
                EnterSearch();
                return;
            }

            if (!agent.pathPending && agent.remainingDistance <= patrolPointTolerance)
            {
                stateTimer += Time.deltaTime;
                if (stateTimer >= investigateWait) EnterSearch();
            }
            else if (investigationTravelTimer >= investigateTravelTimeout)
            {
                EnterSearch();
            }
        }

        private void UpdateChase(bool visible)
        {
            if (hiding != null && hiding.IsHidden)
            {
                EnterSearch();
                return;
            }

            if (visible)
                MoveTo(GetPlayerPosition());

            float distance = Vector3.Distance(transform.position, GetPlayerPosition());

            if (visible && distance <= captureDistance)
            {
                captureTimer += Time.deltaTime;

                if (captureTimer >= captureTime)
                {
                    CapturePlayer();
                    return;
                }
            }
            else
            {
                captureTimer = 0f;
            }
        }

        private void UpdateSearch()
        {
            stateTimer += Time.deltaTime;

            if (Time.time >= nextSearchMoveTime && !agent.pathPending &&
                agent.remainingDistance <= patrolPointTolerance)
            {
                // Prueba varios destinos; evita seleccionar zonas protegidas.
                for (int attempt = 0; attempt < 6; attempt++)
                {
                    Vector2 offset = Random.insideUnitCircle * searchRadius;
                    Vector3 randomPoint = lastKnownPosition + new Vector3(offset.x, 0f, offset.y);

                    if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, searchRadius, NavMesh.AllAreas) &&
                        !ProtectedZone.IsProtected(hit.position))
                    {
                        MoveTo(hit.position);
                        break;
                    }
                }

                nextSearchMoveTime = Time.time + 1.5f;
            }

            if (stateTimer >= searchDuration)
                EnterPatrol();
        }

        private void OnNoise(Vector3 position, float radius, NoiseKind kind)
        {
            if (GameStateManager.Instance != null &&
                GameStateManager.Instance.State != GameState.Playing) return;

            if (State == CreatureState.Captured || agent == null || !agent.isOnNavMesh)
                return;

            if (ProtectedZone.IsProtected(position) || ProtectedZone.IsProtected(transform.position))
                return;

            if (Vector3.Distance(transform.position, position) > radius)
                return;

            if (State == CreatureState.Chase)
                return;

            // Guardar informacion para debug visual
            lastNoiseDebugPosition = position;
            lastNoiseDebugRadius = radius;
            lastNoiseDebugKind = kind;
            lastNoiseDebugTime = Time.time;
            hasNoiseDebug = true;

            investigationPosition = position;
            lastKnownPosition = position;
            stateTimer = 0f;
            investigationTravelTimer = 0f;
            State = CreatureState.Investigate;
            agent.isStopped = false;
            MoveTo(investigationPosition);
        }

        private void OnHiddenChanged(bool isHidden, HidingSpot spot)
        {
            if (!isHidden) return;

            // Cambiar a escondite cancela la confirmación visual y la captura en curso.
            sightTimer = 0f;
            captureTimer = 0f;
            if (State == CreatureState.Chase) EnterSearch();
        }

        private void EnterPatrol()
        {
            State = CreatureState.Patrol;
            stateTimer = 0f;
            captureTimer = 0f;
            agent.isStopped = false;

            if (patrolPoints != null && patrolPoints.Length > 0)
            {
                patrolIndex %= patrolPoints.Length;

                if (patrolPoints[patrolIndex] != null)
                    MoveTo(patrolPoints[patrolIndex].position);
            }
        }

        private void EnterChase()
        {
            State = CreatureState.Chase;
            captureTimer = 0f;
            lostSightTimer = 0f;
            agent.isStopped = false;
            MoveTo(lastKnownPosition);
        }

        private void EnterSearch()
        {
            State = CreatureState.Search;
            stateTimer = 0f;
            captureTimer = 0f;
            nextSearchMoveTime = Time.time + 0.5f;
            agent.isStopped = false;
            MoveTo(lastKnownPosition);
        }

        private void MoveTo(Vector3 position)
        {
            if (agent.isOnNavMesh)
                agent.SetDestination(position);
        }

        private void CapturePlayer()
        {
            if (State == CreatureState.Captured)
                return;

            State = CreatureState.Captured;
            agent.isStopped = true;

            CreatureCaptureJumpscare jumpscare = GetComponent<CreatureCaptureJumpscare>();
            if (jumpscare == null || !jumpscare.BeginCapture())
            {
                // Compatible con escenas de prueba sin jumpscare configurado.
                if (GameStateManager.Instance != null)
                    GameStateManager.Instance.SetCaptured();
            }
        }

        public void Configure(Transform[] points)
        {
            SetPatrolPoints(points);
        }

        // Cambia solo el circuito de patrullaje. Si Jereth está investigando,
        // buscando o persiguiendo, no interrumpimos su comportamiento actual.
        public void SetPatrolPoints(Transform[] points)
        {
            if (points == null || points.Length == 0) return;
            patrolPoints = points;
            Debug.Log(
                $"Jereth: nueva patrulla con {points.Length} puntos.",
                this
            );

            foreach (Transform point in points)
            {
                if (point != null)
                    Debug.Log($"Punto activo: {point.name}", point);
            }
            patrolIndex = 0;
            waitTimer = 0f;
            if (agent != null && agent.isOnNavMesh && State == CreatureState.Patrol)
                EnterPatrol();
        }

        // Usar al cargar partida o reintentar: colocar al enemigo en su nueva
        // zona, en vez de regresarlo siempre al inicio original del nivel.
        public void ResetToPatrolZone(Transform[] points)
        {
            if (points == null || points.Length == 0) return;
            SetPatrolPoints(points);
            Transform arrival = null;
            foreach (Transform p in points)
            {
                if (p != null) { arrival = p; break; }
            }
            if (arrival == null) return;
            ResetToStart();
            if (agent == null || !agent.isOnNavMesh) return;
            // SamplePosition permite un pequeño margen si el waypoint no queda
            // exactamente sobre el NavMesh, sin mover al agente arbitrariamente.
            if (NavMesh.SamplePosition(arrival.position, out NavMeshHit hit, 2f, agent.areaMask))
            {
                agent.Warp(hit.position);
                transform.rotation = arrival.rotation;
                EnterPatrol();
            }
            else
                Debug.LogWarning("CreatureAI: el primer punto de patrulla de la zona no está sobre el NavMesh.", arrival);
        }

        public void ResetToStart()
        {
            // Liberar primero la camara, la animacion y el estado del agente del jumpscare.
            // ResetToPatrolZone tambien pasa por aqui al reintentar desde un checkpoint.
            CreatureCaptureJumpscare jumpscare = GetComponent<CreatureCaptureJumpscare>();
            if (jumpscare != null) jumpscare.RestoreBeforeRespawn();

            sightTimer = 0f;
            lostSightTimer = 0f;
            captureTimer = 0f;
            stateTimer = 0f;
            investigationTravelTimer = 0f;
            waitTimer = 0f;
            hasTarget = false;
            hasNoiseDebug = false;

            if (agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.Warp(startPosition);
                agent.ResetPath();
                transform.rotation = startRotation;
                EnterPatrol();
            }
        }

        private void OnDisable()
        {
            NoiseEmitter.NoiseEmitted -= OnNoise;

            if (hiding != null && subscribedToHiding) hiding.HiddenChanged -= OnHiddenChanged;

            subscribedToHiding = false;
        }

        private void OnDrawGizmosSelected()
        {
            float range = WeatherState.IsRaining ? rainVisionRange : dryVisionRange;

            Vector3 origin = transform.position + Vector3.up * 1.5f;

            if (showVisionDebug)
            {
                // Alcanec maximo de la vision
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(origin, range);

                // Limites del cono de vision
                Vector3 leftDirection = Quaternion.Euler(0f, -visionAngle * 0.5f, 0f) * transform.forward;

                Vector3 rightDirection = Quaternion.Euler(0f, visionAngle * 0.5f, 0f) * transform.forward;

                Gizmos.color = Color.cyan;

                Gizmos.DrawLine(origin, origin + leftDirection * range);

                Gizmos.DrawLine(origin, origin + rightDirection * range);

                // Rayos interiores 
                for (int i = 1; i < 8; i++)
                {
                    float angle = Mathf.Lerp(
                        -visionAngle * 0.5f,
                        visionAngle * 0.5f,
                        i / 8f
                    );

                    Vector3 direction = Quaternion.Euler(0f, angle, 0f) * transform.forward;

                    Gizmos.DrawLine(origin, origin + direction * range);
                }

                // Linea hacia el jugador
                if (Application.isPlaying && PlayerRig.Instance != null)
                {
                    PlayerMotor motor = PlayerRig.Instance.Motor;

                    if (motor != null)
                    {
                        Vector3 target = motor.CameraRoot != null ? motor.CameraRoot.position : motor.transform.position + Vector3.up;

                        Gizmos.color = debugCanSeePlayer ? Color.green : Color.red;

                        Gizmos.DrawLine(origin, target);
                    }
                }
            }

            // Distancia de captura
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, captureDistance);

            // Destino actual del NavMeshAgent
            if (showDestinationDebug &&
                Application.isPlaying)
            {
                NavMeshAgent navAgent = GetComponent<NavMeshAgent>();

                if (navAgent != null &&
                    navAgent.isOnNavMesh &&
                    navAgent.hasPath)
                {
                    Gizmos.color = Color.magenta;
                    Gizmos.DrawLine(transform.position, navAgent.destination);

                    Gizmos.DrawSphere(navAgent.destination, 0.15f);
                }
            }

            if (showNoiseDebug &&
                Application.isPlaying &&
                hasNoiseDebug &&
                Time.time - lastNoiseDebugTime <= noiseDebugDuration)
            {
                // Esfera que representa el alcance del ultimo ruido
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(
                    lastNoiseDebugPosition,
                    lastNoiseDebugRadius
                );

                // Punto donde se origino el ruido
                Gizmos.color = Color.white;
                Gizmos.DrawSphere(
                    lastNoiseDebugPosition,
                    0.15f
                );

                // Linea entre la criatura y el origen del ruido
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(
                    transform.position,
                    lastNoiseDebugPosition
                );
            }

        }

#if UNITY_EDITOR
        private void OnGUI()
        {
            if (!showStateDebug || !Application.isPlaying)
                return;

            Camera cam = Camera.main;

            if (cam == null) return;

            Vector3 worldPosition = transform.position + Vector3.up * 2.2f;

            Vector3 screenPosition = cam.WorldToScreenPoint(worldPosition);

            if (screenPosition.z <= 0f) return;

            float screenY = Screen.height - screenPosition.y;

            string stateText = State.ToString();

            if (hasNoiseDebug && Time.time - lastNoiseDebugTime <= noiseDebugDuration)
            {
                stateText += "\nRuido: " + lastNoiseDebugKind;
            }

            if (debugCanSeePlayer) stateText += "\nVIENDO JUGADOR";

            Color previousColor = GUI.color;

            switch (State)
            {
                case CreatureState.Patrol:
                    GUI.color = Color.cyan;
                    break;

                case CreatureState.Investigate:
                    GUI.color = Color.yellow;
                    break;

                case CreatureState.Chase:
                    GUI.color = Color.red;
                    break;

                case CreatureState.Search:
                    GUI.color = new Color(1f, 0.5f, 0f);
                    break;

                case CreatureState.Captured:
                    GUI.color = Color.gray;
                    break;
            }

            GUIStyle style = new GUIStyle(GUI.skin.box);
            style.alignment = TextAnchor.MiddleCenter;
            style.fontSize = 14;
            style.fontStyle = FontStyle.Bold;
            style.normal.textColor = GUI.color;

            GUI.Box(
                new Rect(
                    screenPosition.x - 65f,
                    screenY - 20f,
                    160f,
                    52f
                ),
                stateText,
                style
            );

            GUI.color = previousColor;
        }
#endif
    }
}
