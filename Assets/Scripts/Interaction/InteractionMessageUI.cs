
using System.Collections;
using TMPro;
using UnityEngine;

namespace DarkMutant
{
    public class InteractionMessageUI : MonoBehaviour
    {
        [Header("Interface")]
        [SerializeField] private TextMeshProUGUI messageText;

        [Header("Message Settings")]
        [SerializeField] private float messageDuration = 3f;

        private Coroutine messageCoroutine;

        private void Awake()
        {
            if (messageText != null)
                messageText.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.MessageRequested += ShowMessage;
        }

        private void OnDisable()
        {
            GameEvents.MessageRequested -= ShowMessage;

            if (messageCoroutine != null)
            {
                StopCoroutine(messageCoroutine);
                messageCoroutine = null;
            }
        }

        private void ShowMessage(string message)
        {
            if (messageText == null)
                return;

            if (messageCoroutine != null)
                StopCoroutine(messageCoroutine);

            messageText.text = message;
            messageText.gameObject.SetActive(true);

            messageCoroutine = StartCoroutine(HideMessageAfterDelay());
        }

        private IEnumerator HideMessageAfterDelay()
        {
            yield return new WaitForSeconds(messageDuration);

            if (messageText != null)
                messageText.gameObject.SetActive(false);

            messageCoroutine = null;
        }
    }
}
