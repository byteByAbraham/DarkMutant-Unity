using UnityEngine;
using System;
using TMPro;

namespace DarkMutant
{
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField] private float maxDistance = 2f;
        [SerializeField] private Transform cameraTransform;
        [SerializeField, Min(0f)] private float aimAssistRadius = 0.11f;
        [SerializeField] private LayerMask interactionLayers = ~0;
        [SerializeField] private bool showDebugRay = true;

        private readonly RaycastHit[] directHits = new RaycastHit[48];
        private readonly RaycastHit[] assistedHits = new RaycastHit[48];

        [Header("Interface")]
        [SerializeField] private GameObject interactionPrompt;

        private Interactable currentInteractable;
        private Interactable displayedPromptSource;
        private string displayedPromptText;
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

            DetectObject();
            UpdatePrompt();
            HandleInteraction();
        }

        private void DetectObject()
        {
            currentInteractable = null;
            if (cameraTransform == null) return;

            Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
            int directCount = Physics.RaycastNonAlloc(
                ray, directHits, maxDistance, interactionLayers,
                QueryTriggerInteraction.Ignore);
            Array.Sort(directHits, 0, directCount, RaycastDistanceComparer.Instance);

            float firstBlockerDistance = maxDistance;
            for (int i = 0; i < directCount; i++)
            {
                Collider collider = directHits[i].collider;
                if (IsOwnCollider(collider)) continue;

                firstBlockerDistance = directHits[i].distance;
                currentInteractable = collider.GetComponentInParent<Interactable>();
                break;
            }

            // Pequeña asistencia para llaves, documentos y objetos que quedan
            // ligeramente fuera del centro de la pantalla, sobre todo al agacharse.
            // Nunca permite interactuar a través de un muro frente al rayo central.
            if (currentInteractable == null && aimAssistRadius > 0f)
            {
                int assistedCount = Physics.SphereCastNonAlloc(
                    ray, aimAssistRadius, assistedHits, maxDistance,
                    interactionLayers, QueryTriggerInteraction.Ignore);
                Array.Sort(assistedHits, 0, assistedCount, RaycastDistanceComparer.Instance);

                for (int i = 0; i < assistedCount; i++)
                {
                    Collider collider = assistedHits[i].collider;
                    if (IsOwnCollider(collider)) continue;

                    // Se permite una pequeña diferencia debido al radio de la esfera;
                    // no se ignoran paredes para alcanzar objetos detrás de ellas.
                    if (assistedHits[i].distance > firstBlockerDistance + 0.02f) break;

                    Interactable interactable = collider.GetComponentInParent<Interactable>();
                    if (interactable != null)
                    {
                        currentInteractable = interactable;
                        break;
                    }
                }
            }

            if (showDebugRay)
                Debug.DrawRay(ray.origin, ray.direction * maxDistance,
                    currentInteractable != null ? Color.green : Color.red);

        }

        private bool IsOwnCollider(Collider collider)
        {
            if (collider == null) return true;
            Transform t = collider.transform;
            return t == transform || t.IsChildOf(transform) || transform.IsChildOf(t);
        }

        private sealed class RaycastDistanceComparer : System.Collections.Generic.IComparer<RaycastHit>
        {
            public static readonly RaycastDistanceComparer Instance = new RaycastDistanceComparer();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        private void UpdatePrompt()
        {
            if (interactionPrompt == null) return;

            // Sólo modifica el Canvas cuando el objetivo o su mensaje cambian.
            string prompt = currentInteractable != null ? currentInteractable.Prompt : null;
            bool canShowPrompt = !string.IsNullOrWhiteSpace(prompt);

            if (interactionPrompt.activeSelf != canShowPrompt)
                interactionPrompt.SetActive(canShowPrompt);

            if (!canShowPrompt)
            {
                displayedPromptSource = null;
                displayedPromptText = null;
                return;
            }

            if (promptText != null &&
                (displayedPromptSource != currentInteractable ||
                 !string.Equals(displayedPromptText, prompt, StringComparison.Ordinal)))
            {
                promptText.text = prompt + " - [E]";
                displayedPromptSource = currentInteractable;
                displayedPromptText = prompt;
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
