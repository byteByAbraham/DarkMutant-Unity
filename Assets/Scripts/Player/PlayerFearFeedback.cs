using UnityEngine;

namespace DarkMutant
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerCameraEffects))]
    public sealed class PlayerFearFeedback : MonoBehaviour
    {
        [Header("Referencias (opcionales; se buscan al iniciar)")]
        [SerializeField] private CreatureAI creature;
        [SerializeField] private PlayerMotor playerMotor;
        [SerializeField] private PlayerCameraEffects cameraEffects;
        [SerializeField] private FearScreenOverlay overlay;

        [Header("Distancia a Jereth")]
        [SerializeField, Min(0.5f)] private float maximumProximityDistance = 19f;
        [SerializeField, Min(0.1f)] private float minimumProximityDistance = 4f;
        [SerializeField, Range(0f, 1f)] private float investigationBonus = 0.12f;
        [SerializeField, Range(0f, 1f)] private float searchResidual = 0.15f;
        [SerializeField, Range(0f, 1f)] private float hiddenMultiplier = 0.2f;

        [Header("Transiciones")]
        [SerializeField, Min(0.1f)] private float dangerRiseSpeed = 3f;
        [SerializeField, Min(0.1f)] private float dangerFallSpeed = 1.2f;
        [SerializeField, Min(0.1f)] private float chaseRiseSpeed = 5f;
        [SerializeField, Min(0.1f)] private float chaseFallSpeed = 1.4f;

        private float danger;
        private float chase;
        private float nextResolveTime;

        private void Awake()
        {
            if (cameraEffects == null) cameraEffects = GetComponent<PlayerCameraEffects>();
            if (playerMotor == null) playerMotor = GetComponentInParent<PlayerMotor>();
            ResolveReferences();
        }

        private void Update()
        {
            if (GameStateManager.Instance != null && GameStateManager.Instance.State != GameState.Playing)
                return; // Congela los valores durante pausa, lectura, captura y victoria.

            if ((creature == null || overlay == null || playerMotor == null) && Time.unscaledTime >= nextResolveTime)
            {
                ResolveReferences();
                nextResolveTime = Time.unscaledTime + 1f;
            }

            float proximity = 0f;
            float targetChase = 0f;
            if (creature != null && playerMotor != null && creature.State != CreatureState.Captured)
            {
                float distance = Vector3.Distance(playerMotor.transform.position, creature.transform.position);
                float range = Mathf.Max(0.01f, maximumProximityDistance - minimumProximityDistance);
                proximity = Mathf.Clamp01((maximumProximityDistance - distance) / range);
                // Rampa suavizada, evita cambios repentinos cerca de los umbrales.
                proximity = proximity * proximity * (3f - 2f * proximity);

                switch (creature.State)
                {
                    case CreatureState.Chase:
                        targetChase = 1f;
                        proximity = Mathf.Max(proximity, 0.9f);
                        break;
                    case CreatureState.Investigate:
                        proximity = Mathf.Clamp01(proximity + investigationBonus);
                        break;
                    case CreatureState.Search:
                        proximity = Mathf.Max(proximity, searchResidual);
                        break;
                }

                if (playerMotor.IsHidden)
                {
                    proximity *= hiddenMultiplier;
                    targetChase *= hiddenMultiplier;
                }
            }

            float dt = Time.deltaTime;
            danger = Mathf.MoveTowards(danger, proximity, dt * (proximity > danger ? dangerRiseSpeed : dangerFallSpeed));
            chase = Mathf.MoveTowards(chase, targetChase, dt * (targetChase > chase ? chaseRiseSpeed : chaseFallSpeed));
            ApplyFeedback();
        }

        private void ResolveReferences()
        {
            if (creature == null) creature = FindAnyObjectByType<CreatureAI>();
            if (overlay == null) overlay = FindAnyObjectByType<FearScreenOverlay>();
            if (playerMotor == null) playerMotor = GetComponentInParent<PlayerMotor>();
        }

        private void ApplyFeedback()
        {
            if (cameraEffects != null) cameraEffects.SetFearFeedback(danger, chase);
            if (overlay != null) overlay.SetFear(danger, chase);
        }

        /// <summary>
        /// Borra inmediatamente los efectos residuales de persecución tras
        /// cargar una partida o reaparecer en un checkpoint.
        /// </summary>
        public void ResetFeedback()
        {
            danger = 0f;
            chase = 0f;
            ApplyFeedback();
        }

        private void OnDisable()
        {
            ResetFeedback();
        }

        private void OnValidate()
        {
            maximumProximityDistance = Mathf.Max(minimumProximityDistance + 0.1f, maximumProximityDistance);
        }
    }
}
