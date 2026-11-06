using TMPro;
using UnityEngine;

namespace DarkMutant
{
    public class BatteryUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI batteryText;

        private Flashlight flashlight;

        private void Start()
        {
            PlayerRig player = PlayerRig.Instance;
            if (player == null || player.Flashlight == null)
            {
                Debug.LogWarning("BatteryUI: no se encontró la linterna del jugador.");
                return;
            }

            flashlight = player.Flashlight;
            flashlight.BatteryChanged += UpdateBattery;
            UpdateBattery(flashlight.BatteryPercent);
        }

        private void OnDestroy()
        {
            if (flashlight != null) flashlight.BatteryChanged -= UpdateBattery;
        }

        private void UpdateBattery(float percent)
        {
            if (batteryText != null) batteryText.text = $"Bateria: {Mathf.CeilToInt(percent)}%";
        }
    }
}
