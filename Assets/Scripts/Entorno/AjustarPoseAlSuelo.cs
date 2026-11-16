using System.Collections.Generic;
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
        private Mesh baked;
        private readonly List<Vector3> vertices = new List<Vector3>();
        private SkinnedMeshRenderer[] renderers;
        private Mesh[] sourceMeshes;
        private bool[] activeRenderers;
        private float[][] blendWeights;
        private Transform[] poseTransforms;
        private Matrix4x4[] poseMatrices;
        private float lastGround;
        private float lastMargin;
        private bool cacheDirty = true;

        private void Awake() => posicionInicial = transform.localPosition;

        private void LateUpdate()
        {
            if (!continuo && hecho) return;
            if (++cuadros < cuadrosDeEspera) return;
            if (hecho && Time.time < siguiente) return;
            siguiente = Time.time + 0.1f;
            float suelo = float.IsNaN(alturaSuelo) ? (transform.parent != null ? transform.parent.position.y : 0f) : alturaSuelo;
            AdjustToGround(suelo);
        }

        private void AdjustToGround(float suelo)
        {
            EnsureCache();
            if (hecho && !PoseChanged(suelo)) return;
            float minY = float.MaxValue;
            foreach (SkinnedMeshRenderer smr in renderers)
            {
                if (smr == null || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                smr.BakeMesh(baked, true);
                baked.GetVertices(vertices);
                // BakeMesh(..., true) ya incluye la escala: solo falta posición y rotación
                Vector3 p = smr.transform.position; Quaternion r = smr.transform.rotation;
                for (int i = 0; i < vertices.Count; i++) minY = Mathf.Min(minY, (p + r * vertices[i]).y);
            }
            if (minY < float.MaxValue)
                transform.position += Vector3.up * (suelo - minY + margen);
            hecho = true;
            lastGround = suelo;
            lastMargin = margen;
            CapturePose();
        }

        private void EnsureCache()
        {
            if (!cacheDirty && renderers != null)
                for (int i = 0; i < renderers.Length; i++)
                    if (renderers[i] == null || renderers[i].sharedMesh != sourceMeshes[i]) { cacheDirty = true; break; }
            if (!cacheDirty) return;
            cacheDirty = false;
            hecho = false;
            renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            sourceMeshes = new Mesh[renderers.Length];
            activeRenderers = new bool[renderers.Length];
            blendWeights = new float[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                Mesh source = sourceMeshes[i] = renderers[i].sharedMesh;
                blendWeights[i] = new float[source != null ? source.blendShapeCount : 0];
                if (source != null && vertices.Capacity < source.vertexCount) vertices.Capacity = source.vertexCount;
            }
            poseTransforms = GetComponentsInChildren<Transform>(true);
            poseMatrices = new Matrix4x4[poseTransforms.Length];
            if (baked == null) baked = new Mesh { name = "Ground pose cache", hideFlags = HideFlags.DontSave };
        }

        private bool PoseChanged(float suelo)
        {
            if (suelo != lastGround || margen != lastMargin) return true;
            for (int i = 0; i < poseTransforms.Length; i++)
                if (poseTransforms[i] == null || poseTransforms[i].localToWorldMatrix != poseMatrices[i]) return true;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].gameObject.activeInHierarchy != activeRenderers[i]) return true;
                for (int j = 0; j < blendWeights[i].Length; j++)
                    if (renderers[i].GetBlendShapeWeight(j) != blendWeights[i][j]) return true;
            }
            return false;
        }

        private void CapturePose()
        {
            // Registrar después del ajuste evita que nuestra propia traslación provoque otro BakeMesh.
            for (int i = 0; i < poseTransforms.Length; i++)
                if (poseTransforms[i] != null) poseMatrices[i] = poseTransforms[i].localToWorldMatrix;
            for (int i = 0; i < renderers.Length; i++)
            {
                activeRenderers[i] = renderers[i].gameObject.activeInHierarchy;
                for (int j = 0; j < blendWeights[i].Length; j++)
                    blendWeights[i][j] = renderers[i].GetBlendShapeWeight(j);
            }
        }

        private void OnTransformChildrenChanged() => cacheDirty = true;

        private void OnDestroy()
        {
            if (baked != null) Destroy(baked);
        }

        private void OnDisable()
        {
            // Permite volver a ajustar al reactivarse (por ejemplo, tras cargar un punto de control)
            hecho = false; cuadros = 0;
            cacheDirty = true;
            transform.localPosition = posicionInicial;
        }
    }
}
