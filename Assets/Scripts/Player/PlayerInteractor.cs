
using UnityEngine;

namespace DarkMutant
{
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField] private float maxDistance = 2f;
        [SerializeField] private Transform cameraTransform;

        private void Awake()
        {
            // Si no asignamos la cámara manualmente,
            // intentamos encontrarla entre los hijos del jugador.
            if (cameraTransform == null)
            {
                Camera playerCamera = GetComponentInChildren<Camera>();

                if (playerCamera != null)
                {
                    cameraTransform = playerCamera.transform;
                }
            }
        }

        private void Update()
        {
            // No detectar objetos mientras el juego esté pausado.
            if (GameStateManager.Instance != null &&
                GameStateManager.Instance.State != GameState.Playing)
            {
                return;
            }

            DetectObject();
        }

        private void DetectObject()
        {
            if (cameraTransform == null)
            {
                return;
            }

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

                return;
            }

            Debug.DrawRay(
                ray.origin,
                ray.direction * maxDistance,
                Color.red
            );
        }
    }
}
