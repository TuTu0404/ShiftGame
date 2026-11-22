using UnityEngine;

namespace SunShift
{
    // Street manhole the character can duck into. While hidden the city controller stops moving the
    // player and the capsule drops out of sight under the cover. Climbing out is driven by WASD,
    // but only while the cover itself sits in shade - the sewer is a shelter, not a free escape.
    public sealed class SunShiftSewer : MonoBehaviour
    {
        [Header("References")]
        public SunShiftPrototype city;
        public Transform hinge;
        [Header("Tuning")]
        public KeyCode enterKey = KeyCode.F;
        public float enterRadius = 1.35f;
        public float lidAngle = 108f;
        public float sinkDistance = 1.15f;
        public float duration = .5f;

        enum Phase { Closed, Opening, Inside, Closing }

        Phase phase;
        float t;
        Vector3 lidClosedEuler;
        Transform visual;
        Vector3 visualHome;
        Vector3 visualScale;
        bool blockedHint;

        void Start()
        {
            if (city == null) city = FindObjectOfType<SunShiftPrototype>();
            if (hinge != null) lidClosedEuler = hinge.localEulerAngles;
            ResolveVisual();
        }

        // The capsule may not exist yet when the component is added from an editor script.
        void ResolveVisual()
        {
            if (visual != null || city == null || city.actor == null) return;
            // The player visual is a skinned mesh now, which MeshRenderer does not match.
            var renderer = city.actor.GetComponentInChildren<Renderer>();
            visual = renderer != null ? renderer.transform : city.actor;
            visualHome = visual.localPosition;
            visualScale = visual.localScale;
        }

        bool PlayerNear()
        {
            if (city == null) return false;
            Vector3 delta = city.playerPosition - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= enterRadius * enterRadius;
        }

        public bool PlayerInside { get { return phase == Phase.Opening || phase == Phase.Inside || phase == Phase.Closing; } }

        void Update()
        {
            switch (phase)
            {
                case Phase.Closed: TickClosed(); break;
                case Phase.Opening: TickOpening(); break;
                case Phase.Inside: TickInside(); break;
                case Phase.Closing: TickClosing(); break;
            }
        }

        void TickClosed()
        {
            blockedHint = false;
            if (!PlayerNear()) return;
            if (Input.GetKeyDown(enterKey)) BeginEnter();
        }

        void BeginEnter()
        {
            ResolveVisual();
            phase = Phase.Opening;
            t = 0f;
            if (city != null) city.movementLocked = true;
        }

        // The cover swings clear, the character drops under the street, then the cover falls shut
        // again: a hidden player is never left standing in an open hole. Climbing out replays the
        // same three beats mirrored.
        void TickOpening()
        {
            t += Time.deltaTime / Mathf.Max(duration, .01f);
            Pose(Mathf.Clamp01(t), true);
            if (t >= 1f)
            {
                phase = Phase.Inside;
                Pose(1f, true);
            }
        }

        void TickInside()
        {
            // The cover is shut over the player, so it stays put while they wait below.
            Pose(1f, true);
            if (city == null) return;
            // Sheltered, the sun may be steered anywhere, so the whole cover has to end up in shade
            // before the player can climb back onto the street.
            bool shaded = city.IsSupported(transform.position);
            bool wantsOut = Mathf.Abs(Input.GetAxisRaw("Horizontal")) > .01f ||
                            Mathf.Abs(Input.GetAxisRaw("Vertical")) > .01f;
            blockedHint = !shaded && wantsOut;
            if (shaded && wantsOut) { phase = Phase.Closing; t = 0f; }
        }

        void TickClosing()
        {
            t += Time.deltaTime / Mathf.Max(duration, .01f);
            Pose(Mathf.Clamp01(t), false);
            if (t >= 1f)
            {
                phase = Phase.Closed;
                blockedHint = false;
                if (city != null) city.movementLocked = false;
            }
        }

        // Eased 0..1 stage ramp so the cover and the body never snap between beats.
        static float Ramp(float u, float from, float to)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - from) / Mathf.Max(to - from, .001f)));
        }

        // u runs the sequence forward for entering and the same way for leaving. `open` drives the
        // hinge (0 shut, 1 wide clear), `body` drives the character (0 on the cover, 1 under the street).
        void Pose(float u, bool entering)
        {
            float open = Ramp(u, 0f, .28f) * (1f - Ramp(u, .70f, 1f));
            float body = entering ? Ramp(u, .28f, .70f) : 1f - Ramp(u, .28f, .70f);
            if (hinge != null)
                hinge.localEulerAngles = lidClosedEuler + new Vector3(0f, 0f, -lidAngle * open);
            if (visual == null) return;
            visual.localPosition = visualHome + Vector3.down * (sinkDistance * body);
            visual.localScale = visualScale * Mathf.Lerp(1f, .35f, body);
        }

        void OnGUI()
        {
            if (!Application.isPlaying) return;
            string hint = null;
            if (phase == Phase.Closed && PlayerNear())
                hint = "F  Enter the sewer";
            else if (phase == Phase.Inside)
                hint = blockedHint
                    ? "The cover must sit in shade  ·  Q / E to turn the sun"
                    : "WASD  Climb out";
            if (hint == null) return;

            var style = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
            var rect = new Rect(0, Screen.height - 64, Screen.width, 24);
            style.normal.textColor = new Color(0, 0, 0, .7f);
            GUI.Label(new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height), hint, style);
            style.normal.textColor = blockedHint ? new Color(1f, .82f, .45f, .95f) : new Color(1f, 1f, 1f, .9f);
            GUI.Label(rect, hint, style);
        }
    }
}
