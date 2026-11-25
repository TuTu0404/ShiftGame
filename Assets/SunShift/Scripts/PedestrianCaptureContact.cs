using UnityEngine;
using UnityEngine.AI;

namespace SunShift
{
    [DisallowMultipleComponent]
    public sealed class PedestrianCaptureContact : MonoBehaviour
    {
        void Awake()
        {
            var agent = GetComponent<NavMeshAgent>();
            var sensor = new GameObject("CaptureContact");
            sensor.transform.SetParent(transform, false);
            var capsule = sensor.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.radius = agent.radius;
            capsule.height = agent.height;
            capsule.center = Vector3.up * (agent.height * .5f);
            var body = GetComponent<Rigidbody>();
            if (body == null) body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
        }

        void OnTriggerEnter(Collider other) { Capture(other); }
        void OnTriggerStay(Collider other) { Capture(other); }

        void Capture(Collider other)
        {
            if (!GetComponent<PedestrianController>().isActiveAndEnabled) return;
            var player = other.GetComponentInParent<RatThreatTarget>();
            if (player != null) player.ReceiveAttack();
        }
    }
}
