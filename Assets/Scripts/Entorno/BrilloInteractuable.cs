using UnityEngine;

namespace DarkMutant
{
    /// Entorno: pequeña luz que late sobre un objeto interactuable (llaves, notas, expedientes,
    /// fusibles, baterías) para que el jugador lo distinga en la oscuridad.
    /// Se apaga sola cuando el objeto se recoge (sus renderers se ocultan) o cuando el jugador está lejos.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Light))]
    public sealed class BrilloInteractuable : MonoBehaviour
    {
        [Tooltip("Objeto al que pertenece el brillo. Si está vacío se usa el padre.")]
        [SerializeField] private Transform objetivo;
        [SerializeField, Min(0f)] private float intensidad = 0.09f;
        [SerializeField, Range(0f, 0.9f)] private float pulso = 0.3f;
        [SerializeField, Min(0.1f)] private float velocidadPulso = 2.2f;
        [Tooltip("Distancia al jugador a partir de la cual la luz se apaga (rendimiento).")]
        [SerializeField, Min(2f)] private float distanciaMaxima = 28f;

        private Light luz;
        private Renderer[] renderers;
        private float fase;
        private float siguienteRevision;
        private bool visible;

        private void Awake()
        {
            luz = GetComponent<Light>();
            if (objetivo == null) objetivo = transform.parent;
            renderers = objetivo != null ? objetivo.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            fase = Random.value * 10f;
        }

        private void Update()
        {
            if (Time.unscaledTime >= siguienteRevision)
            {
                siguienteRevision = Time.unscaledTime + 0.25f;
                visible = ObjetoVisible() && JugadorCerca();
                luz.enabled = visible;
            }
            if (visible)
                luz.intensity = intensidad * (1f + pulso * Mathf.Sin(Time.time * velocidadPulso + fase));
        }

        private bool ObjetoVisible()
        {
            if (objetivo == null || !objetivo.gameObject.activeInHierarchy) return false;
            if (renderers.Length == 0) return true;
            foreach (Renderer r in renderers)
                if (r != null && r.enabled && r.gameObject.activeInHierarchy) return true;
            return false;
        }

        private bool JugadorCerca()
        {
            Transform jugador = PlayerRig.Instance != null ? PlayerRig.Instance.transform
                : (Camera.main != null ? Camera.main.transform : null);
            if (jugador == null) return true;
            return (jugador.position - transform.position).sqrMagnitude <= distanciaMaxima * distanciaMaxima;
        }
    }
}
