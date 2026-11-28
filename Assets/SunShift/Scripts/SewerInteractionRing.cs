using UnityEngine;

namespace SunShift
{
    [RequireComponent(typeof(LineRenderer))]
    public sealed class SewerInteractionRing : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float breathPeriod = 1.6f;
        [SerializeField, Range(0f, 1f)] private float minimumBrightness = 0.35f;

        private LineRenderer ring;
        private void OnEnable()
        {
            ring = GetComponent<LineRenderer>();
            LateUpdate();
        }

        private void LateUpdate()
        {
            float breath = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * Mathf.PI * 2f /
                Mathf.Max(0.1f, breathPeriod));
            SetVisibility(Mathf.Lerp(minimumBrightness, 1f, breath));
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
            if (ring)
                SetVisibility(0f);
        }
    }
}
