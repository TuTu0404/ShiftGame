using UnityEngine;

namespace SunShift
{
    [RequireComponent(typeof(LineRenderer))]
    public sealed class SewerInteractionRing : MonoBehaviour
    {
        [SerializeField] private SunShiftSewer sewer;
        [SerializeField, Min(0.01f)] private float fadeDuration = 0.18f;

        private LineRenderer ring;
        private float visibility;

        private void Awake()
        {
            ring = GetComponent<LineRenderer>();
            SetVisibility(0f);
        }

        private void LateUpdate()
        {
            float target = sewer && sewer.CanInteract ? 1f : 0f;
            visibility = Mathf.MoveTowards(visibility, target,
                Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeDuration));
            SetVisibility(visibility);
        }

        private void SetVisibility(float amount)
        {
            ring.enabled = amount > 0f;
            Color color = new Color(1f, 1f, 1f, amount);
            ring.startColor = color;
            ring.endColor = color;
        }

        private void OnDisable()
        {
            visibility = 0f;
            if (ring)
                SetVisibility(0f);
        }
    }
}
