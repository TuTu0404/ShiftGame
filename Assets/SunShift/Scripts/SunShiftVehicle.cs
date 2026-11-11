using UnityEngine;

namespace SunShift
{
    // Blockout car built from primitives. Transform driven on purpose: this project never uses
    // physics for player movement, so the car only needs a kinematic trigger volume to notice
    // the invisible city boundary and vanish.
    public sealed class SunShiftVehicle : MonoBehaviour
    {
        [Header("Route (world positions)")]
        public Vector3[] route = new Vector3[]
        {
            new Vector3(-36f, 0f, 2f),
            new Vector3(48f, 0f, 2f)
        };
        public bool loopRoute;
        public float speed = 9f;
        public float turnSpeed = 200f;
        public float arriveDistance = 1.5f;
        [Header("Visuals")]
        public Transform body;
        public Transform[] wheels = new Transform[0];
        public float wheelRadius = .35f;
        public float groundHover = .05f;
        public float bobAmount = .035f;
        public float bobSpeed = 7f;
        public float rollAmount = 5f;
        [Header("Vanish")]
        public float vanishDuration = .5f;
        public float vanishLift = 2.5f;

        int currentIndex = 1;
        bool vanishing;
        float vanishElapsed;
        Vector3 vanishStart;
        Vector3 bodyRest;
        float roll;

        void Awake()
        {
            if (body != null) bodyRest = body.localPosition;
            vanishStart = transform.position;
            // A single-waypoint route is valid: the car just drives there and parks.
            currentIndex = ClampIndex(currentIndex);
        }

        // Keeps the waypoint index legal even when the route array is edited at runtime.
        int ClampIndex(int index)
        {
            int count = route == null ? 0 : route.Length;
            if (count <= 0) return 0;
            return Mathf.Clamp(index, 0, count - 1);
        }

        void Update()
        {
            if (vanishing) { UpdateVanish(); return; }
            if (route == null || route.Length == 0) return;
            currentIndex = ClampIndex(currentIndex);

            Vector3 flat = route[currentIndex] - transform.position;
            flat.y = 0f;

            if (flat.sqrMagnitude <= arriveDistance * arriveDistance)
            {
                currentIndex++;
                if (currentIndex >= route.Length) currentIndex = loopRoute ? 0 : route.Length - 1;
                return;
            }

            float before = transform.eulerAngles.y;
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, Quaternion.LookRotation(flat.normalized, Vector3.up), turnSpeed * Time.deltaTime);
            float turnDelta = Mathf.DeltaAngle(before, transform.eulerAngles.y);

            float step = speed * Time.deltaTime;
            transform.position += flat.normalized * step;

            SnapToGround();
            CheckBoundary();
            SpinWheels(step);
            Animate(turnDelta);
        }

        // Trigger callbacks cover the normal case; the overlap keeps the boundary reliable when
        // both the wall and the car are trigger-only colliders.
        static readonly Collider[] boundaryHits = new Collider[8];
        void CheckBoundary()
        {
            int count = Physics.OverlapBoxNonAlloc(
                transform.position + Vector3.up * .9f, new Vector3(1.2f, .9f, 2.3f),
                boundaryHits, transform.rotation, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
                if (boundaryHits[i] != null && boundaryHits[i].GetComponentInParent<SunShiftBoundary>() != null)
                { BeginVanish(); return; }
        }

        // The city ground is plain box colliders, so a downward ray keeps the cube planted.
        void SnapToGround()
        {
            RaycastHit hit;
            Vector3 origin = transform.position + Vector3.up * 15f;
            if (!Physics.Raycast(origin, Vector3.down, out hit, 40f, ~0, QueryTriggerInteraction.Ignore)) return;
            if (hit.collider.transform.IsChildOf(transform)) return;
            transform.position = new Vector3(transform.position.x, hit.point.y + groundHover, transform.position.z);
        }

        void SpinWheels(float step)
        {
            if (wheels == null) return;
            float degrees = (step / Mathf.Max(wheelRadius, .01f)) * Mathf.Rad2Deg;
            for (int i = 0; i < wheels.Length; i++)
                if (wheels[i] != null) wheels[i].Rotate(Vector3.right, degrees, Space.Self);
        }

        // Weight transfer: the body leans out of the turn and idles on its suspension.
        void Animate(float turnDelta)
        {
            float targetRoll = Mathf.Clamp(-turnDelta * rollAmount, -rollAmount, rollAmount) * 2f;
            roll = Mathf.Lerp(roll, targetRoll, Time.deltaTime * 6f);
            if (body == null) return;
            float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmount;
            body.localPosition = bodyRest + Vector3.up * bob;
            body.localRotation = Quaternion.Euler(0f, 0f, roll);
        }

        void OnTriggerEnter(Collider other)
        {
            if (vanishing || other == null) return;
            if (other.GetComponentInParent<SunShiftBoundary>() == null) return;
            BeginVanish();
        }

        public void BeginVanish()
        {
            if (vanishing) return;
            vanishing = true;
            vanishElapsed = 0f;
            vanishStart = transform.position;
            Collider own = GetComponent<Collider>();
            if (own != null) own.enabled = false;
            Debug.Log("Sun Shift: vehicle reached the city boundary and vanished.", this);
        }

        void UpdateVanish()
        {
            vanishElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(vanishElapsed / Mathf.Max(vanishDuration, .01f));
            float scale = Mathf.Lerp(1f, 0f, t);
            transform.localScale = new Vector3(scale, scale, scale);
            transform.position = vanishStart + Vector3.up * (vanishLift * t);
            transform.Rotate(Vector3.up, 720f * Time.deltaTime, Space.World);
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
