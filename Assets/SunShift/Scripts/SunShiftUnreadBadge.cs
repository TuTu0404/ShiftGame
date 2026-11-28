using UnityEngine;

namespace SunShift
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SunShiftUnreadBadge : MonoBehaviour
    {
        [SerializeField, Min(.1f)] private float period = 1.8f;
        [SerializeField, Range(0f, 10f)] private float shakeAngle = 2.5f;

        private RectTransform badge;
        private Transform icon;
        private Vector3 originalScale;
        private Quaternion originalRotation;
        private float startedAt;

        private void OnEnable()
        {
            badge = GetComponent<RectTransform>();
            icon = transform.parent;
            originalScale = badge.localScale;
            if (icon) originalRotation = icon.localRotation;
            startedAt = Time.unscaledTime;
        }

        private void LateUpdate()
        {
            float phase = Mathf.Repeat((Time.unscaledTime - startedAt) / Mathf.Max(.1f, period), 1f);
            float breath = .5f - .5f * Mathf.Cos(phase * Mathf.PI * 2f);
            badge.localScale = originalScale * Mathf.Lerp(1f, 1.25f, breath);

            // A soft burst of shaking followed by a rest keeps unread apps from vibrating constantly.
            float burst = Mathf.Clamp01(phase / .6f);
            float envelope = Mathf.Sin(burst * Mathf.PI);
            float angle = Mathf.Sin(burst * Mathf.PI * 6f) * envelope * envelope * shakeAngle;
            if (icon) icon.localRotation = originalRotation * Quaternion.Euler(0f, 0f, angle);
        }

        private void OnDisable()
        {
            if (badge) badge.localScale = originalScale;
            if (icon) icon.localRotation = originalRotation;
        }
    }
}
