using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkMutant
{
    public class Flashlight : MonoBehaviour
    {
        [Header("Lights")]
        [SerializeField] private Light beam;
        [SerializeField] private Light ambientFallback;
        [Header("Iluminación del modelo en la mano")]
        [Tooltip("Luz_Mano: se enciende junto con la linterna. Ajusta intensidad, color y alcance en su componente Light, y posición en su Transform. Sus Rendering Layers aíslan la luz del escenario.")]
        [SerializeField] private Light modelFill;

        [Header("Batery")]
        [SerializeField] private float drainPercentPerSecond = 0.3f;
        [SerializeField] private float respawnMinimumPercent = 30f;

        [Header("Controls")]
        [SerializeField] private InputActionReference flashlightAction;

        [Header("Sonidos de linterna")]
        [SerializeField] private AudioClip turnOnClip;
        [SerializeField] private AudioClip turnOffClip;
        [SerializeField, Range(0f, 1f)] private float toggleVolume = 0.85f;

        [Header("Detección de la criatura")]
        [Tooltip("Distancia máxima en metros a la que la criatura detecta el haz de la linterna. No modifica el alcance visual de la luz.")]
        [SerializeField, Min(0f)] private float detectionRange = 8f;

        public float DetectionRange => Mathf.Max(0f, detectionRange);

        private BatteryModel battery;
        private PlayerHiding hiding;
        private bool isOn;

        public bool IsOn => isOn;
        public float BatteryPercent => battery != null ? battery.Percent : 100f;
        public bool IsEmpty => battery.IsEmpty;

        public Transform BeamTransform => beam != null ? beam.transform : transform;

        public float BeamAngle => beam != null ? beam.spotAngle : 45f;

        public event Action<bool> Toggled;
        public event Action<float> BatteryChanged;

        private void Awake()
        {
            battery = new BatteryModel(BatteryModel.Max);
            hiding = GetComponent<PlayerHiding>();

            ApplyLights();
        }

        private void OnEnable()
        {
            if (hiding != null) hiding.HiddenChanged += OnHiddenChanged;
            ApplyLights();
            if (flashlightAction != null && flashlightAction.action != null)
            {
                flashlightAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (hiding != null) hiding.HiddenChanged -= OnHiddenChanged;
            if (modelFill != null) modelFill.enabled = false;
            if (flashlightAction != null && flashlightAction.action != null)
            {
                flashlightAction.action.Disable();
            }
        }

        private void Update()
        {
            GameStateManager gameState = GameStateManager.Instance;

            if (gameState != null && gameState.State != GameState.Playing)
            {
                return;
            }

            bool hidden = hiding != null && hiding.IsHidden;

            if (!hidden && flashlightAction != null && flashlightAction.action != null && flashlightAction.action.WasPressedThisFrame())
            {
                TryToggle();
            }

            if (isOn)
            {
                battery.Drain(drainPercentPerSecond * Time.deltaTime);

                BatteryChanged?.Invoke(battery.Percent);

                if (battery.IsEmpty)
                {
                    SetOn(false);
                    GameEvents.ShowMessage("La batería se agotó.");
                }
            }

            ApplyLights();
        }

        public void TryToggle()
        {
            if (hiding != null && hiding.IsHidden)
                return;

            if (!isOn && battery.IsEmpty)
            {
                GameEvents.ShowMessage("Sin batería.");
                return;
            }

            SetOn(!isOn, playToggleSound: true);
        }

        public void AddCharge(float percent)
        {
            battery.Add(percent);
            BatteryChanged?.Invoke(battery.Percent);
            ApplyLights();
        }

        public void SetCharge(float percent)
        {
            battery.Set(percent);
            BatteryChanged?.Invoke(battery.Percent);
            ApplyLights();
        }

        public void EnsureRespawnMinimum()
        {
            battery.EnsureMinimum(respawnMinimumPercent);
            BatteryChanged?.Invoke(battery.Percent);
            ApplyLights();
        }

        public void ForceOff()
        {
            SetOn(false);
            ApplyLights();
        }

        private void SetOn(bool value, bool playToggleSound = false)
        {
            if (isOn == value) return;

            isOn = value;

            ApplyLights();
            Toggled?.Invoke(isOn);

            // Reproducir solo cambios provocados por el jugador, no por
            // quedarse sin bateria o esconderse (ForceOff).
            if (playToggleSound)
            {
                AudioClip clip = isOn ? turnOnClip : turnOffClip;
                if (clip != null)
                    AudioSource.PlayClipAtPoint(clip, transform.position, toggleVolume);
            }
        }

        private void ApplyLights()
        {
            bool hidden = hiding != null && hiding.IsHidden;
            bool lightEnabled = isActiveAndEnabled && isOn && !hidden;
            if (modelFill != null) modelFill.enabled = lightEnabled;
            if (beam != null) beam.enabled = lightEnabled;

            if (ambientFallback != null)
            {
                ambientFallback.enabled = battery != null && battery.IsEmpty && !hidden;
            }
        }

        private void OnHiddenChanged(bool hidden, HidingSpot spot)
        {
            ApplyLights();
        }

        public void Configure(
            Light beamLight,
            Light ambientLight)
        {
            beam = beamLight;
            ambientFallback = ambientLight;
            ApplyLights();
        }
    }
}
