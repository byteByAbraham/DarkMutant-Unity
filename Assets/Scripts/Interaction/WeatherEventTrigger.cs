using UnityEngine;

namespace DarkMutant
{
    public enum WeatherEventAction
    {
        StartRain,
        StopRain
    }

    /// <summary>
    /// Activa o detiene lluvia al cruzar un volumen de progresion.
    /// No requiere un segundo WeatherController y usa el flag persistente de GameProgress.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class WeatherEventTrigger : MonoBehaviour
    {
        [SerializeField] private WeatherEventAction action = WeatherEventAction.StartRain;
        [SerializeField] private string requiredProgressFlag;
        [SerializeField] private bool onlyOnce = true;
        [SerializeField] private string eventId = "rain.begin";

        private string DoneFlag => "weather.event:" + eventId;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerRig player = other.GetComponentInParent<PlayerRig>();
            if (player == null) return;
            if (onlyOnce && GameProgress.HasFlag(DoneFlag)) return;
            if (!string.IsNullOrWhiteSpace(requiredProgressFlag) &&
                !GameProgress.HasFlag(requiredProgressFlag)) return;

            WeatherController controller = FindAnyObjectByType<WeatherController>();
            if (controller == null)
            {
                Debug.LogWarning("WeatherEventTrigger: No hay WeatherController en esta escena.", this);
                return;
            }

            if (action == WeatherEventAction.StartRain) controller.StartRain();
            else controller.StopRain();

            if (onlyOnce && !string.IsNullOrWhiteSpace(eventId))
                GameProgress.SetFlag(DoneFlag);
        }
    }
}
