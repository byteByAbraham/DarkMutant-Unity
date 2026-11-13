using UnityEngine;

namespace DarkMutant
{
    /// Entorno: al iniciar, mide la pose animada del modelo (por ejemplo, Cooper sentado)
    /// y lo baja o sube para que su punto más bajo toque el suelo. Va en el modelo con Animator.
    [DisallowMultipleComponent]
    public sealed class AjustarPoseAlSuelo : MonoBehaviour
    {
        [Tooltip("Altura del suelo en coordenadas del mundo. Si es NaN se usa la posición del padre.")]
        [SerializeField] private float alturaSuelo = float.NaN;
        [SerializeField, Min(1)] private int cuadrosDeEspera = 5;
        [SerializeField] private float margen = 0.01f;
        [Tooltip("Sigue ajustando cada 0.1 s (útil si la pose cambia, por ejemplo al caer muerto).")]
        [SerializeField] private bool continuo = true;

        private float siguiente;

        private int cuadros;
        private bool hecho;
        private Vector3 posicionInicial;

        private void Awake() => posicionInicial = transform.localPosition;

        private void LateUpdate()
        {
            if (!continuo && hecho) return;
            if (++cuadros < cuadrosDeEspera) return;
            if (hecho && Time.time < siguiente) return;
            hecho = true;
            siguiente = Time.time + 0.1f;
            float suelo = float.IsNaN(alturaSuelo) ? (transform.parent != null ? transform.parent.position.y : 0f) : alturaSuelo;
            float minY = float.MaxValue;
            Mesh baked = new Mesh();
            foreach (SkinnedMeshRenderer smr in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.BakeMesh(baked, true);
                Vector3[] vs = baked.vertices;
                // BakeMesh(..., true) ya incluye la escala: solo falta posición y rotación
                Vector3 p = smr.transform.position; Quaternion r = smr.transform.rotation;
                for (int i = 0; i < vs.Length; i++) minY = Mathf.Min(minY, (p + r * vs[i]).y);
            }
            Destroy(baked);
            if (minY < float.MaxValue)
                transform.position += Vector3.up * (suelo - minY + margen);
        }

        private void OnDisable()
        {
            // Permite volver a ajustar al reactivarse (por ejemplo, tras cargar un punto de control)
            hecho = false; cuadros = 0;
            transform.localPosition = posicionInicial;
        }
    }
}
