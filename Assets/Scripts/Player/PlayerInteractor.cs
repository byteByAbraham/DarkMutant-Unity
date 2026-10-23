
using UnityEngine;
using TMPro;

namespace DarkMutant
{
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField] private float maxDistance = 2f;
        [SerializeField] private Transform cameraTransform;

        [Header("Interface")]
        [SerializeField] private GameObject interactionPrompt;

        private Interactable currentInteractable;
        private Interactable previousInteractable;
        private PlayerInputActions inputActions;
        private TextMeshProUGUI promptText;

        private void Awake()
        {
            inputActions = new PlayerInputActions();

            if (cameraTransform == null)
            {
                Camera playerCamera = GetComponentInChildren<Camera>();

                if (playerCamera != null)
                    cameraTransform = playerCamera.transform;
            }

            if (interactionPrompt != null)
            {
                promptText =
                    interactionPrompt.GetComponent<TextMeshProUGUI>();

                interactionPrompt.SetActive(false);
            }
        }

        private void OnEnable()
        {
            inputActions?.Movement.Enable();
        }

        private void OnDisable()
        {
            inputActions?.Movement.Disable();
            currentInteractable = null;
            UpdatePrompt();
        }

        private void OnDestroy()
        {
            inputActions?.Dispose();
        }

        private void Update()
        {
            if (GameStateManager.Instance != null && GameStateManager.Instance.State != GameState.Playing)
            {
                currentInteractable = null;
                UpdatePrompt();
                return;
            }

            PlayerRig player = PlayerRig.Instance;

            if (player != null &&
                player.Hiding != null &&
                player.Hiding.IsHidden)
            {
                currentInteractable = null;
                UpdatePrompt();
                return;
            }

            if (GameStateManager.Instance != null &&
                GameStateManager.Instance.State != GameState.Playing)
            {
                currentInteractable = null;
                UpdatePrompt();
                return;
            }

            DetectObject();
            UpdatePrompt();
            HandleInteraction();
        }

        private void DetectObject()
        {
            currentInteractable = null;

            if (cameraTransform == null)
                return;

            Ray ray = new Ray(
                cameraTransform.position,
                cameraTransform.forward
            );

            if (Physics.Raycast(
                ray,
                out RaycastHit hit,
                maxDistance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
            {
                Debug.DrawRay(
                    ray.origin,
                    ray.direction * hit.distance,
                    Color.green
                );

                currentInteractable = hit.collider.GetComponentInParent<Interactable>();
            }
            else
            {
                Debug.DrawRay(
                    ray.origin,
                    ray.direction * maxDistance,
                    Color.red
                );
            }

            if (currentInteractable != previousInteractable)
            {
                if (currentInteractable != null)
                {
                    Debug.Log("Object detected: " + currentInteractable.ObjectName);
                }
                else if (previousInteractable != null)
                {
                    Debug.Log("You aren't watching an interactive object.");
                }

                previousInteractable = currentInteractable;
            }
        }

        private void UpdatePrompt()
        {
            if (interactionPrompt == null) return;

            bool canShowPrompt = currentInteractable != null && !string.IsNullOrWhiteSpace(currentInteractable.Prompt);

            interactionPrompt.SetActive(canShowPrompt);

            if (canShowPrompt && promptText != null)
            {
                promptText.text = currentInteractable.Prompt + " - [E]";
            }
        }

        private void HandleInteraction()
        {
            if (inputActions == null || !inputActions.Movement.Interact.WasPressedThisFrame()) return;

            if (currentInteractable == null) return;

            PlayerRig player = PlayerRig.Instance;

            if (player == null) return;

            if (!currentInteractable.CanInteract(player,out string failMessage))
            {
                if (!string.IsNullOrWhiteSpace(failMessage)) GameEvents.ShowMessage(failMessage);
                return;
            }

            currentInteractable.Interact(player);
        }
    }
}
