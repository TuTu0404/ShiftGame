using UnityEngine;

namespace SunShift
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SunShiftUnreadBadge : MonoBehaviour
    {
        [SerializeField, Min(.1f)] private float period = 1.8f;
        [SerializeField, Range(1f, 3f)] private float maximumScale = 1.8f;

        private RectTransform badge;
        private Vector3 originalScale;
        private float startedAt;

        private void OnEnable()
        {
            badge = GetComponent<RectTransform>();
            originalScale = badge.localScale;
            startedAt = Time.unscaledTime;
        }

        private void LateUpdate()
        {
            float phase = Mathf.Repeat((Time.unscaledTime - startedAt) / Mathf.Max(.1f, period), 1f);
            float breath = .5f - .5f * Mathf.Cos(phase * Mathf.PI * 2f);
            badge.localScale = originalScale * Mathf.Lerp(1f, maximumScale, breath);
        }

        private void OnDisable()
        {
            if (badge) badge.localScale = originalScale;
        }
    }
}
