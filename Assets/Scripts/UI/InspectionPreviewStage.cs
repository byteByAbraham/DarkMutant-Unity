using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DarkMutant
{
    /// <summary>Escenario persistente. Copia exclusivamente geometría y materiales del objeto seleccionado.</summary>
    public sealed class InspectionPreviewStage : MonoBehaviour
    {
        [SerializeField] private Camera previewCamera;
        [SerializeField] private Transform modelPivot;
        [SerializeField] private Light[] previewLights;
        [SerializeField, Range(1.1f, 2.5f)] private float framingPadding = 1.45f;
        [SerializeField, Range(.2f, 1f)] private float minimumZoom = .45f;
        [SerializeField, Range(1f, 4f)] private float maximumZoom = 2f;
        [SerializeField] private float rotationSensitivity = .35f;
        [SerializeField] private float zoomSensitivity = .12f;
        [Header("Retorno al soltar el objeto")]
        [SerializeField, Min(0)] private float returnDuration = .45f;
        [Header("Altura de cámara con clic derecho")]
        [SerializeField, Min(0)] private float cameraPanSensitivity = 1f;
        [SerializeField, Min(0)] private float maximumCameraHeight = .75f;
        [SerializeField] private bool faceFlatObjects = true;
        [SerializeField] private Vector3 flatHorizontalRotation = new Vector3(-90, 0, 0);
        private Object owner;
        private GameObject visual;
        private readonly List<Mesh> bakedMeshes = new List<Mesh>();
        private float distance;
        private float zoom = 1f;
        private Quaternion initialRotation;
        private Quaternion returnFrom;
        private float returnElapsed;
        private bool returning;
        private float cameraHeight;
        public Camera PreviewCamera => previewCamera;
        public float RotationSensitivity => rotationSensitivity;

        public bool Show(Object requester, GameObject source, Vector3 rotation)
        {
            Clear();
            if (source == null || previewCamera == null || modelPivot == null) return false;
            owner = requester;
            modelPivot.localRotation = Quaternion.identity;
            visual = new GameObject("ExaminedVisual (geometry only)");
            visual.transform.SetParent(modelPivot, false);
            visual.transform.localScale = source.transform.localScale;
            // Preserve the source hierarchy's transforms, including rotated/scaled ancestors.
            var copies = new Dictionary<Transform, Transform> { [source.transform] = visual.transform };
            Transform CopyTransform(Transform sourceTransform)
            {
                if (copies.TryGetValue(sourceTransform, out Transform existing)) return existing;
                Transform parent = CopyTransform(sourceTransform.parent);
                var copy = new GameObject(sourceTransform.name).transform;
                copy.SetParent(parent, false);
                copy.localPosition = sourceTransform.localPosition;
                copy.localRotation = sourceTransform.localRotation;
                copy.localScale = sourceTransform.localScale;
                copies.Add(sourceTransform, copy);
                return copy;
            }
            foreach (Renderer renderer in source.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.enabled || (!renderer.gameObject.activeSelf && renderer.gameObject != source)) continue;
                Mesh mesh = null;
                if (renderer is SkinnedMeshRenderer skin)
                {
                    mesh = new Mesh();
                    skin.BakeMesh(mesh);
                    bakedMeshes.Add(mesh);
                }
                else if (renderer is MeshRenderer)
                {
                    MeshFilter filter = renderer.GetComponent<MeshFilter>();
                    if (filter != null) mesh = filter.sharedMesh;
                }
                if (mesh == null) continue;
                Transform copy = CopyTransform(renderer.transform);
                copy.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mr = copy.gameObject.AddComponent<MeshRenderer>();
                mr.sharedMaterials = renderer.sharedMaterials;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            Renderer[] meshes = visual.GetComponentsInChildren<Renderer>();
            if (meshes.Length == 0) { Clear(); return false; }
            Bounds bounds = meshes[0].bounds;
            foreach (Renderer r in meshes) bounds.Encapsulate(r.bounds);
            visual.transform.position += modelPivot.position - bounds.center;
            float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            visual.transform.localScale /= Mathf.Max(size, .00001f);
            // Scale around the centered pivot, not the source origin.
            visual.transform.localPosition /= Mathf.Max(size, .00001f);
            if (faceFlatObjects)
            {
                Vector3 s = bounds.size;
                if (s.y < Mathf.Max(s.x, s.z) * .15f) modelPivot.localRotation = Quaternion.Euler(flatHorizontalRotation);
                else if (s.x < Mathf.Max(s.y, s.z) * .15f) modelPivot.localRotation = Quaternion.Euler(0, 90, 0);
            }
            modelPivot.localRotation *= Quaternion.Euler(rotation);
            // Recenter after orientation and fit both dimensions of the actual preview viewport.
            bounds = meshes[0].bounds;
            foreach (Renderer r in meshes) bounds.Encapsulate(r.bounds);
            visual.transform.position += modelPivot.position - bounds.center;
            initialRotation = modelPivot.localRotation;
            foreach (Transform t in visual.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = previewCamera.gameObject.layer;
            float verticalTangent = Mathf.Tan(previewCamera.fieldOfView * .5f * Mathf.Deg2Rad);
            float horizontalTangent = verticalTangent * Mathf.Max(.01f, previewCamera.aspect);
            Quaternion cameraSpace = Quaternion.Inverse(transform.rotation);
            distance = .1f;
            foreach (Renderer r in meshes)
            {
                Bounds b = r.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = b.center + Vector3.Scale(b.extents, new Vector3(
                        (corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                    Vector3 p = cameraSpace * (point - modelPivot.position);
                    distance = Mathf.Max(distance, framingPadding * Mathf.Max(
                        Mathf.Abs(p.x) / horizontalTangent, Mathf.Abs(p.y) / verticalTangent) - p.z, .02f - p.z);
                }
            }
            zoom = 1;
            cameraHeight = 0;
            PositionCamera();
            previewCamera.enabled = true;
            foreach (Light light in previewLights) if (light != null) light.enabled = true;
            return true;
        }

        public void Rotate(Vector2 delta)
        {
            if (visual == null || delta.sqrMagnitude == 0) return;
            returning = false;
            modelPivot.Rotate(previewCamera.transform.up, -delta.x * rotationSensitivity, Space.World);
            modelPivot.Rotate(previewCamera.transform.right, delta.y * rotationSensitivity, Space.World);
        }
        public void BeginRotation() => returning = false;
        public void EndRotation()
        {
            if (visual == null || returning) return;
            returnFrom = modelPivot.localRotation;
            returnElapsed = 0;
            returning = true;
        }
        private void LateUpdate()
        {
            if (!returning || visual == null) return;
            returnElapsed += Time.unscaledDeltaTime;
            float t = returnDuration <= 0 ? 1 : Mathf.Clamp01(returnElapsed / returnDuration);
            modelPivot.localRotation = Quaternion.Slerp(returnFrom, initialRotation, Mathf.SmoothStep(0, 1, t));
            if (t >= 1) returning = false;
        }
        public void PanVertical(float viewportDelta)
        {
            if (visual == null) return;
            float visibleHeight = 2 * distance * zoom * Mathf.Tan(previewCamera.fieldOfView * .5f * Mathf.Deg2Rad);
            cameraHeight = Mathf.Clamp(cameraHeight + viewportDelta * visibleHeight * cameraPanSensitivity,
                -maximumCameraHeight, maximumCameraHeight);
            PositionCamera();
        }
        public void Zoom(float steps)
        {
            if (visual == null) return;
            zoom = Mathf.Clamp(zoom * Mathf.Exp(-steps * zoomSensitivity), minimumZoom, maximumZoom);
            PositionCamera();
        }
        private void PositionCamera()
        {
            previewCamera.transform.position = modelPivot.position - transform.forward * distance * zoom + transform.up * cameraHeight;
            previewCamera.transform.rotation = transform.rotation;
            previewCamera.nearClipPlane = .01f;
            previewCamera.farClipPlane = Mathf.Max(10f, distance * maximumZoom + 2f);
        }
        public void Release(Object requester) { if (owner == requester) Clear(); }
        private void Clear()
        {
            if (visual != null) { visual.SetActive(false); Destroy(visual); }
            foreach (Mesh mesh in bakedMeshes) Destroy(mesh);
            bakedMeshes.Clear();
            visual = null;
            owner = null;
            returning = false;
            cameraHeight = 0;
            if (previewCamera != null) previewCamera.enabled = false;
            foreach (Light light in previewLights) if (light != null) light.enabled = false;
        }
        private void Awake() => Clear();
        private void OnDisable() => Clear();
    }
}
