using UnityEngine;

namespace SunShift
{
    // City traffic follows a closed circuit. The original blockout vehicle uses waypoints
    // and disappears when it reaches the city boundary.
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
        [Header("城市车辆 · 平滑环线")]
        public bool driveClosedCircuit;
        [Min(0)] public int startWaypointIndex;
        public int[] stopWaypointIndices = System.Array.Empty<int>();
        [Min(0f)] public float stopDuration;
        [Min(0f)] public float cornerHandleLength = 2.5f;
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
        const int SamplesPerSegment = 32;
        Vector3[] sampledRoute;
        float[] distances;
        int[] sampledStops;
        float[] stopDistances = System.Array.Empty<float>();
        float sampledHandleLength, circuitDistance, stationWait;
        int sampledStart;
        Rigidbody physicsBody;

        void Awake()
        {
            physicsBody = GetComponent<Rigidbody>();
            if (body != null) bodyRest = body.localPosition;
            vanishStart = transform.position;
            // A single-waypoint route is valid: the car just drives there and parks.
            currentIndex = ClampIndex(currentIndex);
            if (driveClosedCircuit) BuildCircuit();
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
            if (driveClosedCircuit) return;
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

        // The original blockout follows a polyline in Update. City traffic moves in
        // physics time so solid colliders, their shadows and visual poses stay together.
        void FixedUpdate()
        {
            if (!driveClosedCircuit)
            {
                sampledRoute = null;
                return;
            }
            if (CircuitChanged()) BuildCircuit();
            if (distances == null || speed <= 0f) return;
            float length = distances[distances.Length - 1];
            if (length < .001f) return;
            if (StopsChanged())
            {
                BuildStops();
                stationWait = 0f;
            }

            float dt = Time.fixedDeltaTime;
            bool makeStops = stopDuration > 0f && stopDistances.Length > 0;
            if (!makeStops) stationWait = 0f;
            float waiting = Mathf.Min(dt, stationWait);
            stationWait -= waiting;
            dt -= waiting;
            if (dt <= 0f) return;

            float travel;
            if (makeStops) travel = AdvanceWithStops(dt, length);
            else
            {
                travel = speed * dt;
                circuitDistance = Mathf.Repeat(circuitDistance + travel, length);
            }
            SetCircuitPose(false);
            SpinWheels(travel);
        }

        float AdvanceWithStops(float dt, float length)
        {
            float lapTime = length / speed + stopDuration * stopDistances.Length;
            float wholeLaps = Mathf.Floor(dt / lapTime);
            float travel = wholeLaps * length;
            dt -= wholeLaps * lapTime;

            // Starting exactly at a station means its dwell has already been served.
            int next = System.Array.BinarySearch(stopDistances, circuitDistance);
            next = next >= 0 ? next + 1 : ~next;
            while (dt > 0f)
            {
                if (next >= stopDistances.Length) next = 0;
                float station = stopDistances[next++];
                float toStation = station - circuitDistance;
                if (toStation <= 0f) toStation += length;
                float driveTime = toStation / speed;
                if (dt < driveTime)
                {
                    float step = speed * dt;
                    circuitDistance = Mathf.Repeat(circuitDistance + step, length);
                    travel += step;
                    if (circuitDistance == station) stationWait = stopDuration;
                    break;
                }
                circuitDistance = station;
                travel += toStation;
                dt -= driveTime;
                float dwell = Mathf.Min(dt, stopDuration);
                stationWait = stopDuration - dwell;
                dt -= dwell;
            }
            return travel;
        }

        public bool IsStopWaypoint(int index)
        {
            return route != null && index >= 0 && index < route.Length &&
                stopWaypointIndices != null && System.Array.IndexOf(stopWaypointIndices, index) >= 0;
        }

        bool StopsChanged()
        {
            int count = stopWaypointIndices == null ? 0 : stopWaypointIndices.Length;
            if (sampledStops == null || sampledStops.Length != count) return true;
            for (int i = 0; i < count; i++)
                if (sampledStops[i] != stopWaypointIndices[i]) return true;
            return false;
        }

        void BuildStops()
        {
            sampledStops = stopWaypointIndices == null ? System.Array.Empty<int>() : (int[])stopWaypointIndices.Clone();
            var stops = new System.Collections.Generic.List<float>();
            float length = distances[distances.Length - 1];
            for (int i = 0; i < route.Length; i++)
            {
                if (!IsStopWaypoint(i)) continue;
                float location = distances[i * SamplesPerSegment];
                if (location == length) location = 0f;
                if (!stops.Contains(location)) stops.Add(location);
            }
            stops.Sort();
            stopDistances = stops.ToArray();
        }

        bool CircuitChanged()
        {
            int count = route == null ? 0 : route.Length;
            if (sampledRoute == null || sampledRoute.Length != count ||
                sampledStart != startWaypointIndex || sampledHandleLength != cornerHandleLength) return true;
            for (int i = 0; i < count; i++)
                if (sampledRoute[i] != route[i]) return true;
            return false;
        }

        void BuildCircuit()
        {
            sampledRoute = route == null ? System.Array.Empty<Vector3>() : (Vector3[])route.Clone();
            sampledStart = startWaypointIndex;
            sampledHandleLength = cornerHandleLength;
            distances = null;
            stationWait = 0f;
            if (sampledRoute.Length == 0) return;

            int start = Mathf.Clamp(startWaypointIndex, 0, route.Length - 1);
            distances = new float[route.Length * SamplesPerSegment + 1];
            for (int segment = 0; segment < route.Length; segment++)
            {
                Vector3 previous = route[segment];
                for (int step = 1; step <= SamplesPerSegment; step++)
                {
                    int index = segment * SamplesPerSegment + step;
                    Vector3 next = CircuitPoint(segment, step / (float)SamplesPerSegment);
                    distances[index] = distances[index - 1] + Vector3.Distance(previous, next);
                    previous = next;
                }
            }
            circuitDistance = distances[start * SamplesPerSegment];
            BuildStops();
            if (IsStopWaypoint(start)) stationWait = Mathf.Max(0f, stopDuration);
            SetCircuitPose(true);
        }

        // A tangent shared by the incoming and outgoing Bezier segments gives a
        // smooth join, with short handles around tightly spaced corners.
        Vector3 CircuitHandle(int i)
        {
            int count = route.Length;
            Vector3 before = route[i] - route[(i + count - 1) % count];
            Vector3 after = route[(i + 1) % count] - route[i];
            float limit = Mathf.Min(before.magnitude, after.magnitude) / 3f;
            return (before.normalized + after.normalized).normalized * Mathf.Clamp(cornerHandleLength, 0f, limit);
        }

        public Vector3 CircuitPoint(int segment, float t)
        {
            if (route == null || route.Length == 0) return transform.position;
            return EvaluateSegment(Mathf.Clamp(segment, 0, route.Length - 1), Mathf.Clamp01(t), out _);
        }

        Vector3 EvaluateSegment(int segment, float t, out Vector3 tangent)
        {
            int next = (segment + 1) % route.Length;
            Vector3 origin = route[segment], end = route[next] - origin;
            Vector3 first = CircuitHandle(segment), second = end - CircuitHandle(next);
            float u = 1f - t;
            tangent = 3f * (u * u * first + 2f * u * t * (second - first) + t * t * (end - second));
            if (tangent.sqrMagnitude < 1e-10f) tangent = end;
            return origin + 3f * u * u * t * first + 3f * u * t * t * second + t * t * t * end;
        }

        void SetCircuitPose(bool teleport)
        {
            // Find the first sampled distance strictly beyond the current position.
            // This also skips zero-length segments and duplicate waypoints.
            int lo = 1, hi = distances.Length - 1;
            while (lo < hi)
            {
                int mid = lo + (hi - lo) / 2;
                if (distances[mid] <= circuitDistance) lo = mid + 1;
                else hi = mid;
            }
            int sample = lo - 1;
            int segment = sample / SamplesPerSegment;
            float fraction = Mathf.InverseLerp(distances[sample], distances[lo], circuitDistance);
            float t = (sample % SamplesPerSegment + fraction) / SamplesPerSegment;
            Vector3 position = EvaluateSegment(segment, t, out var heading);
            heading.y = 0f;
            Quaternion rotation = heading.sqrMagnitude > 1e-10f ? Quaternion.LookRotation(heading) : transform.rotation;
            if (physicsBody != null && physicsBody.isKinematic && !teleport)
            {
                physicsBody.MovePosition(position);
                physicsBody.MoveRotation(rotation);
            }
            else
            {
                transform.SetPositionAndRotation(position, rotation);
            }
        }

        // Trigger callbacks cover the normal case; the overlap keeps the boundary reliable when
        // both the wall and the car are trigger-only colliders.
        static readonly Collider[] boundaryHits = new Collider[8];
        void CheckBoundary()
        {
            int count = Physics.OverlapBoxNonAlloc(
                transform.position + Vector3.up * .9f, new Vector3(1.2f, .9f, 2.3f),
                boundaryHits, transform.rotation, ~SunShiftPrototype.TreeShadowMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
                if (boundaryHits[i] != null && boundaryHits[i].GetComponentInParent<SunShiftBoundary>() != null)
                { BeginVanish(); return; }
        }

        // The city ground is plain box colliders, so a downward ray keeps the cube planted.
        void SnapToGround()
        {
            RaycastHit hit;
            Vector3 origin = transform.position + Vector3.up * 15f;
            if (!Physics.Raycast(origin, Vector3.down, out hit, 40f, ~SunShiftPrototype.TreeShadowMask, QueryTriggerInteraction.Ignore)) return;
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
            if (driveClosedCircuit || vanishing || other == null) return;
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
