using UnityEngine;

namespace SunShift
{
    public sealed class SunShiftPickupMarker : MonoBehaviour
    {
        public Transform floatingBag;
        Vector3 restPosition;

        void OnEnable()
        {
            if (floatingBag != null) restPosition = floatingBag.localPosition;
        }

        void Update()
        {
            if (floatingBag == null) return;
            floatingBag.localPosition = restPosition + Vector3.up * (Mathf.Sin(Time.time * 2.4f) * .045f);
            floatingBag.localRotation = Quaternion.Euler(0, Time.time * 22, 0);
        }

        void OnDisable()
        {
            if (floatingBag != null) floatingBag.localPosition = restPosition;
        }
    }
}
