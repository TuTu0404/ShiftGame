using UnityEngine;

namespace SunShift
{
    // Street manhole shelter. Movement input starts climbing out.
    public sealed class SunShiftSewer : MonoBehaviour
    {
        [Header("References")]
        public SunShiftPrototype city;
        public Transform hinge;
        [HideInInspector] public string checkpointId;
        [Header("Tuning")]
        [HideInInspector] public KeyCode enterKey = KeyCode.F;
        public float enterRadius = 1.35f;
        public float lidAngle = 108f;
        public float sinkDistance = 1.15f;
        public float duration = .5f;
        [Min(.01f), Tooltip("出井时，角色完全出来后盖子缓慢合上的时间（秒）。")]
        public float exitCloseDuration = .65f;
        [Range(0f, 180f)] public float proximityOpenAngle = 90f;
        [UnityEngine.Serialization.FormerlySerializedAs("proximityLiftDuration")]
        [Min(.01f)] public float proximityOpenDuration = .2f;

        enum Phase { Closed, Opening, Inside, Closing }

        Phase phase;
        float t;
        Vector3 lidClosedEuler;
        Vector3 lidClosedPosition;
        bool lidInitialized;
        float proximityOpen;
        float entryStartAngle;
        bool waitForPlayerToLeave;
        bool exitMovementReleased;
        Transform[] visuals;
        Vector3[] visualHomes;
        Vector3[] visualScales;
        Renderer[] playerRenderers;
        bool[] rendererStates;

        void Awake()
        {
            InitializeLid();
        }

        void InitializeLid()
        {
            if (lidInitialized || hinge == null) return;
            lidClosedEuler = hinge.localEulerAngles;
            lidClosedPosition = hinge.localPosition;
            lidInitialized = true;
        }

        void Start()
        {
            if (city == null) city = FindObjectOfType<SunShiftPrototype>();
        }

        void ResolveVisual()
        {
            var roots = new System.Collections.Generic.List<Transform>();
            foreach (Transform child in city.actor)
                if (child.GetComponentsInChildren<Renderer>(true).Length > 0)
                    roots.Add(child);
            visuals = roots.ToArray();
            visualHomes = new Vector3[visuals.Length];
            visualScales = new Vector3[visuals.Length];
            for (int i = 0; i < visuals.Length; i++)
            {
                visualHomes[i] = visuals[i].localPosition;
                visualScales[i] = visuals[i].localScale;
            }
        }

        bool PlayerNear()
        {
            if (city == null) return false;
            Vector3 delta = city.playerPosition - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= enterRadius * enterRadius;
        }

        public bool PlayerInside { get { return phase == Phase.Opening || phase == Phase.Inside ||
                                               (phase == Phase.Closing && !exitMovementReleased); } }
        public bool CanInteract => isActiveAndEnabled && phase == Phase.Closed &&
                                   city != null && city.actor != null && PlayerNear() &&
                                   !SunShiftControls.GameplayBlocked;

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
            InitializeLid();
            if (!PlayerNear()) waitForPlayerToLeave = false;
            proximityOpen = Mathf.MoveTowards(proximityOpen, CanInteract && !waitForPlayerToLeave ? 1f : 0f,
                Time.deltaTime / Mathf.Max(.01f, proximityOpenDuration));
            if (hinge != null)
                hinge.localEulerAngles = lidClosedEuler + new Vector3(0f, 0f,
                    -proximityOpenAngle * Mathf.SmoothStep(0f, 1f, proximityOpen));
            if (CanInteract && SunShiftControls.Down(SunShiftAction.Interact)) BeginEnter();
        }

        void BeginEnter()
        {
            if (city == null || city.actor == null) return;
            InitializeLid();
            exitMovementReleased = false;
            entryStartAngle = proximityOpenAngle * Mathf.SmoothStep(0f, 1f, proximityOpen);
            ResolveVisual();
            playerRenderers = city.actor.GetComponentsInChildren<Renderer>(true);
            rendererStates = new bool[playerRenderers.Length];
            for (int i = 0; i < playerRenderers.Length; i++)
                rendererStates[i] = playerRenderers[i].forceRenderingOff;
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
                proximityOpen = 0f;
                var phone = FindObjectOfType<SunShiftPhoneApps>();
                if (phone != null) phone.SaveCheckpoint(this);
            }
        }

        void TickInside()
        {
            // The cover is shut over the player, so it stays put while they wait below.
            Pose(1f, true);
            if (city == null) return;
            if (SunShiftControls.Movement.sqrMagnitude > .0001f)
            {
                phase = Phase.Closing;
                t = 0f;
                waitForPlayerToLeave = true;
            }
        }

        void TickClosing()
        {
            float exitDuration = Mathf.Max(duration, .01f) * .70f + Mathf.Max(exitCloseDuration, .01f);
            t += Time.deltaTime / exitDuration;
            Pose(Mathf.Clamp01(t), false);
            float bodyEnd = Mathf.Max(duration, .01f) * .70f / exitDuration;
            if (!exitMovementReleased && t >= bodyEnd)
            {
                exitMovementReleased = true;
                if (city != null) city.movementLocked = false;
            }
            if (t >= 1f)
            {
                phase = Phase.Closed;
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
            float exitDuration = Mathf.Max(duration, .01f) * .70f + Mathf.Max(exitCloseDuration, .01f);
            float openEnd = entering ? .28f : Mathf.Max(duration, .01f) * .28f / exitDuration;
            float bodyEnd = entering ? .70f : Mathf.Max(duration, .01f) * .70f / exitDuration;
            float open = Ramp(u, 0f, openEnd) * (1f - Ramp(u, bodyEnd, 1f));
            float angle = entering
                ? Mathf.Lerp(entryStartAngle, lidAngle, Ramp(u, 0f, .28f)) *
                  (1f - Ramp(u, .70f, 1f))
                : lidAngle * open;
            float body = entering ? Ramp(u, .28f, .70f) : 1f - Ramp(u, openEnd, bodyEnd);
            if (hinge != null)
            {
                hinge.localEulerAngles = lidClosedEuler + new Vector3(0f, 0f, -angle);
                hinge.localPosition = lidClosedPosition;
            }
            // After climbing out, movement and rolling own the player's visual pose again.
            if (!entering && exitMovementReleased) return;
            if (playerRenderers != null)
                for (int i = 0; i < playerRenderers.Length; i++)
                    if (playerRenderers[i] != null)
                        playerRenderers[i].forceRenderingOff = rendererStates[i] || body >= 1f;
            if (visuals == null) return;
            for (int i = 0; i < visuals.Length; i++)
            {
                if (visuals[i] == null) continue;
                visuals[i].localPosition = visualHomes[i] + Vector3.down * (sinkDistance * body);
                visuals[i].localScale = visualScales[i] * (1f - body);
            }
        }

        void OnDisable()
        {
            ResetAfterCheckpoint();
        }

        public void ResetAfterCheckpoint()
        {
            InitializeLid();
            proximityOpen = 0f;
            waitForPlayerToLeave = false;
            if (hinge != null)
            {
                hinge.localPosition = lidClosedPosition;
                hinge.localEulerAngles = lidClosedEuler;
            }
            if (phase == Phase.Closed) return;
            Pose(1f, false);
            if (city != null && !exitMovementReleased) city.movementLocked = false;
            phase = Phase.Closed;
            t = 0;
        }

        public void RestoreInside()
        {
            if (city == null) city = FindObjectOfType<SunShiftPrototype>();
            if (city == null || city.actor == null) return;
            ResetAfterCheckpoint();
            BeginEnter();
            phase = Phase.Inside;
            t = 1f;
            Pose(1f, true);
        }

        void OnGUI()
        {
            if (SunShiftSceneTransition.IsRunning || SunShiftPauseMenu.IsPaused || SunShiftCaughtUI.IsCaught) return;
            if (!Application.isPlaying) return;
            string hint = null;
            if (phase == Phase.Closed && PlayerNear())
                hint = "F  Enter the sewer";
            else if (phase == Phase.Inside)
                hint = "WASD  Climb out";
            if (hint == null) return;

            var style = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
            var rect = new Rect(0, Screen.height - 64, Screen.width, 24);
            style.normal.textColor = new Color(0, 0, 0, .7f);
            GUI.Label(new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height), hint, style);
            style.normal.textColor = new Color(1f, 1f, 1f, .9f);
            GUI.Label(rect, hint, style);
        }
    }
}
