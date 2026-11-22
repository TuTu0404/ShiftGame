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
        private Renderer resolvedPlayerRenderer;

        // The whitebox capsule is no longer the player's visual, so the serialized renderer
        // reference can be null. Resolve the actor's first live renderer and cache it in a
        // non-serialized field: rebinding 39 occluders would rewrite most of the scene file.
        private Renderer PlayerRenderer()
        {
            if (playerRenderer != null) return playerRenderer;
            if (resolvedPlayerRenderer != null && resolvedPlayerRenderer.gameObject.activeInHierarchy)
                return resolvedPlayerRenderer;

            resolvedPlayerRenderer = null;
            var city = FindObjectOfType<SunShiftPrototype>();
            if (city == null || city.actor == null) return null;

            foreach (var candidate in city.actor.GetComponentsInChildren<Renderer>())
            {
                if (!candidate.enabled || !candidate.gameObject.activeInHierarchy) continue;
                resolvedPlayerRenderer = candidate;
                return candidate;
            }
            return null;
        }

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
            var target = PlayerRenderer();
            if (radius <= 0f || revealDistance <= 0f || !occluderCollider || !occluderCollider.enabled ||
                target == null || !target.gameObject.activeInHierarchy ||
                !target.enabled || target.forceRenderingOff ||
                (camera.cullingMask & (1 << target.gameObject.layer)) == 0)
            {
                SetTarget(Vector4.zero);
                return;
            }

            Vector3 center = target.bounds.center;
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
