using UnityEngine;
using UnityEngine.Rendering;

namespace SunShift
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class PlayerReveal : MonoBehaviour
    {
        private static readonly int RevealTargetId = Shader.PropertyToID("_PlayerRevealTarget");

        [SerializeField] private Renderer playerRenderer;
        [SerializeField, Min(0f)] private float radius = 1.05f;
        [SerializeField, Min(0f)] private float revealDistance = 5f;

        private MeshRenderer occluder;
        private Collider occluderCollider;
        private MaterialPropertyBlock properties;

        private void OnEnable()
        {
            occluder = GetComponent<MeshRenderer>();
            occluderCollider = GetComponent<Collider>();
            properties = new MaterialPropertyBlock();
            RenderPipelineManager.beginCameraRendering += UpdateForCamera;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= UpdateForCamera;
            SetTarget(Vector4.zero);
        }

        private void UpdateForCamera(ScriptableRenderContext context, Camera camera)
        {
            if (radius <= 0f || revealDistance <= 0f || !occluderCollider || !occluderCollider.enabled ||
                !playerRenderer || !playerRenderer.gameObject.activeInHierarchy ||
                !playerRenderer.enabled || playerRenderer.forceRenderingOff ||
                (camera.cullingMask & (1 << playerRenderer.gameObject.layer)) == 0)
            {
                SetTarget(Vector4.zero);
                return;
            }

            Vector3 center = playerRenderer.bounds.center;
            Vector3 fromSurface = center - occluderCollider.ClosestPoint(center);
            float distance = fromSurface.magnitude;
            if (distance <= 0.0001f || distance >= revealDistance)
            {
                SetTarget(Vector4.zero);
                return;
            }

            // The nearest face is on the rear side when its outward direction points away from the camera.
            Vector3 viewDirection = camera.orthographic
                ? camera.transform.forward
                : (center - camera.transform.position).normalized;
            float rearFacing = Vector3.Dot(fromSurface / distance, viewDirection);
            float rearBlend = Mathf.SmoothStep(0f, 1f, rearFacing / 0.2f);
            float distanceBlend = Mathf.SmoothStep(0f, 1f, (1f - distance / revealDistance) / 0.6f);
            float visibleRadius = radius * rearBlend * distanceBlend;
            SetTarget(new Vector4(center.x, center.y, center.z, visibleRadius));
        }

        private void SetTarget(Vector4 target)
        {
            if (!occluder || properties == null)
                return;

            occluder.GetPropertyBlock(properties);
            if (properties.GetVector(RevealTargetId) == target)
                return;

            properties.SetVector(RevealTargetId, target);
            occluder.SetPropertyBlock(properties);
        }
    }
}
