using UnityEngine;

namespace SunShift
{
    // Presents the mouse rig: reads the movement that SunShiftPrototype already applies to the
    // actor transform and feeds it to the Animator. It never moves, turns or steers anything,
    // so the authoritative controller keeps full ownership of the body.
    //
    // Roll presentation intentionally mirrors MouseAnimTest: the model does not tumble through a
    // full circle. Only the Sprint clip plays at dash speed while SunShiftPrototype performs the
    // displacement, which is what MouseTestController did with its dash.
    [DisallowMultipleComponent]
    public sealed class PlayerAnimatorDriver : MonoBehaviour
    {
        [Header("References")]
        public Animator animator;
        [Tooltip("Leave empty to find the SunShiftPrototype in the scene.")]
        public SunShiftPrototype city;

        [Header("Animator")]
        public string speedParam = "Speed";
        public string dashParam = "Dash";
        public string sprintState = "Sprint";
        public string idleState = "Idle";
        [Tooltip("Speed below this reads as standing still.")]
        [Min(0f)] public float idleThreshold = 0.08f;
        [Tooltip("Matches MouseTestController.dashAnimSpeed, so the roll plays the Sprint clip at the same pace as the test scene.")]
        [Min(0.01f)] public float dashAnimSpeed = 2f;
        [Min(0f)] public float speedSmoothing = 14f;
        [Tooltip("Playback rate of Run at full movement speed. The clip is authored far slower than the rat actually " +
                 "travels, so a value above 1 stops the feet from looking like they are sliding.")]
        [Min(0.01f)] public float locomotionAnimSpeed = 2.5f;

        int speedHash;
        int dashHash;
        Vector3 lastPosition;
        float smoothSpeed;
        bool wasRolling;

        void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (city == null) city = FindObjectOfType<SunShiftPrototype>();
            speedHash = Animator.StringToHash(speedParam);
            dashHash = Animator.StringToHash(dashParam);
            lastPosition = transform.position;
        }

        void OnEnable()
        {
            lastPosition = transform.position;
            smoothSpeed = 0f;
            wasRolling = false;
            if (animator != null) animator.speed = 1f;
        }

        void Update()
        {
            if (animator == null) return;
            if (city == null) city = FindObjectOfType<SunShiftPrototype>();

            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 delta = transform.position - lastPosition;
            delta.y = 0f;
            lastPosition = transform.position;
            float measured = delta.magnitude / dt;
            if (measured < idleThreshold) measured = 0f;

            bool rolling = city != null && city.IsRolling;
            if (rolling && !wasRolling)
            {
                animator.speed = Mathf.Max(0.01f, dashAnimSpeed);
                animator.ResetTrigger(dashHash);
                animator.SetTrigger(dashHash);
            }

            if (!rolling && wasRolling)
            {
                animator.speed = 1f;
                // Sprint has no "speed dropped" exit in MouseTest.controller. Without this the
                // rig would freeze on the last Sprint frame after a roll. Idle then hands over
                // to Run on its own once Speed rises again.
                if (animator.GetCurrentAnimatorStateInfo(0).IsName(sprintState))
                    animator.CrossFadeInFixedTime(idleState, 0.15f);
            }
            wasRolling = rolling;

            // MouseTestController reported Speed = 0 during its dash. Reporting the roll's
            // travel speed here would satisfy the Sprint -> Run exit and cut the clip short.
            float target = rolling ? 0f : measured;
            smoothSpeed = Mathf.Lerp(smoothSpeed, target, 1f - Mathf.Exp(-speedSmoothing * dt));
            if (smoothSpeed < idleThreshold) smoothSpeed = 0f;
            animator.SetFloat(speedHash, smoothSpeed);

            // Run is authored around a 0.667 s cycle with a 0.15 m foot stride, which reads as a
            // slow walk at 5 m/s. Scaling playback with the actual speed keeps the feet roughly
            // in step without touching the gameplay speed.
            if (!rolling)
            {
                float full = city != null ? Mathf.Max(0.01f, city.speed) : 5f;
                float t = Mathf.Clamp01(smoothSpeed / full);
                animator.speed = Mathf.Lerp(1f, Mathf.Max(0.01f, locomotionAnimSpeed), t);
            }
        }

        void OnDisable()
        {
            if (animator == null) return;
            animator.speed = 1f;
            animator.SetFloat(speedHash, 0f);
        }
    }
}
