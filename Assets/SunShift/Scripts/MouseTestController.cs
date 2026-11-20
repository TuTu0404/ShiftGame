using UnityEngine;

namespace SunShift
{
    // Test-scene driver for the mouse rig. Movement is code driven (same idea as
    // SunShiftPrototype.StepMovement: camera relative WASD, no CharacterController),
    // animation is driven purely through Animator parameters.
    [RequireComponent(typeof(Animator))]
    public sealed class MouseTestController : MonoBehaviour
    {
        [Header("Movement")]
        public float runSpeed = 4f;
        public float acceleration = 30f;
        public float turnSpeed = 900f;
        [Tooltip("The FBX model's head points down -X (Head/Toe bones sit at negative X, tail at positive X), so the visual yaw is offset by +90 degrees.")]
        public float modelYawOffset = 90f;

        [Header("Dash")]
        public float dashDuration = 1.5f;
        public float dashCooldown = 0.3f;
        [Tooltip("Playback rate of the Sprint clip while dashing.")]
        public float dashAnimSpeed = 2f;
        [Tooltip("Root Z curve of the Sprint clip, sampled on normalised time (0..1). The clip is authored in place - the root returns to 0 every cycle - so the mouse is advanced only while this curve rises. Pushing at a constant speed is exactly what reads as sliding.")]
        public AnimationCurve dashTravelCurve = AnimationCurve.Linear(0f, 0f, 1f, 0f);
        [Tooltip("World metres travelled per unit of root-curve rise.")]
        public float dashTravelScale = 2.5f;

        [Header("Camera")]
        public Camera view;
        [Tooltip("World-space offset from the mouse to the camera. Defaults match SunShiftCityWhitebox 1 / CM_PlayerFollow.")]
        public Vector3 cameraOffset = new Vector3(16f, 38f, -22f);
        [Tooltip("Fixed camera pitch (x) and yaw (y) in degrees. Defaults match CM_PlayerFollow.")]
        public Vector2 cameraAngles = new Vector2(54.4f, 323.97f);
        public float cameraDamping = 8f;
        public bool orthographic = true;
        public float orthographicSize = 15f;

        [Header("Animator")]
        public string speedParam = "Speed";
        public string dashParam = "Dash";

        Animator anim;
        int speedHash;
        int dashHash;
        Vector3 velocity;
        Vector3 dashDir;
        // Last direction the model actually faced. transform.forward is NOT the head
        // direction (the model's head points down local -X), so it cannot be used here.
        Vector3 facing = Vector3.forward;
        float dashTimer;
        float cooldownTimer;
        // Root-curve value sampled on the previous frame, so the dash can advance by
        // the curve's rise only (never by its return).
        float dashRootPrev;
        bool dashing;

        void Awake()
        {
            anim = GetComponent<Animator>();
            speedHash = Animator.StringToHash(speedParam);
            dashHash = Animator.StringToHash(dashParam);
            // Derive the initial facing from the authored rotation so a dash with no
            // input still goes where the mouse is looking.
            facing = transform.rotation * Quaternion.Euler(0f, -modelYawOffset, 0f) * Vector3.forward;
            facing.y = 0f;
            facing = facing.sqrMagnitude < 0.0001f ? Vector3.forward : facing.normalized;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 1f) input.Normalize();

            Vector3 forward = view != null
                ? Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized
                : Vector3.forward;
            Vector3 right = view != null
                ? Vector3.ProjectOnPlane(view.transform.right, Vector3.up).normalized
                : Vector3.right;
            Vector3 wish = right * input.x + forward * input.y;
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            cooldownTimer = Mathf.Max(0f, cooldownTimer - dt);

            if (!dashing && cooldownTimer <= 0f && Input.GetKeyDown(KeyCode.Space))
            {
                dashDir = wish.sqrMagnitude > 0.0001f ? wish.normalized : facing;
                dashing = true;
                dashTimer = dashDuration;
                dashRootPrev = dashTravelCurve.Evaluate(0f);
                if (anim != null) anim.SetTrigger(dashHash);
            }

            Vector3 targetVelocity;
            if (dashing)
            {
                dashTimer -= dt;
                if (dashTimer <= 0f)
                {
                    dashing = false;
                    cooldownTimer = dashCooldown;
                    // Stop dead on the last frame. Carrying any residual speed into
                    // the next state is exactly what reads as "sliding" after a sprint.
                    velocity = Vector3.zero;
                    targetVelocity = Vector3.zero;
                }
                else
                {
                    // Follow the clip's root curve instead of pushing at a constant
                    // speed. The Sprint clip is an in-place cycle (root rises on each
                    // push-off, then returns to 0), so the mouse advances only while
                    // the curve rises and holds still while it returns - which is what
                    // keeps the feet planted and the belly-flop landing in place.
                    float p = 1f - dashTimer / dashDuration;
                    float root = dashTravelCurve.Evaluate(p);
                    float rise = root - dashRootPrev;
                    dashRootPrev = root;
                    if (rise > 0f) transform.position += dashDir * (rise * dashTravelScale);
                    velocity = Vector3.zero;
                    targetVelocity = Vector3.zero;
                }
            }
            else
            {
                targetVelocity = wish * runSpeed;
            }

            velocity = Vector3.MoveTowards(velocity, targetVelocity, acceleration * dt);
            transform.position += velocity * dt;

            Vector3 faceDir = dashing ? dashDir : wish;
            if (faceDir.sqrMagnitude > 0.0001f)
            {
                facing = faceDir.normalized;
                Quaternion target = Quaternion.LookRotation(facing) * Quaternion.Euler(0f, modelYawOffset, 0f);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * dt);
            }

            if (anim != null)
            {
                anim.speed = dashing ? dashAnimSpeed : 1f;
                anim.SetFloat(speedHash, velocity.magnitude);
            }
        }

        void LateUpdate()
        {
            if (view == null) return;
            Vector3 desired = transform.position + cameraOffset;
            float t = 1f - Mathf.Exp(-cameraDamping * Time.deltaTime);
            view.transform.position = Vector3.Lerp(view.transform.position, desired, t);
            // Fixed top-down angle, same as the whitebox CM_PlayerFollow rig.
            view.transform.rotation = Quaternion.Euler(cameraAngles.x, cameraAngles.y, 0f);
            view.orthographic = orthographic;
            if (orthographic) view.orthographicSize = orthographicSize;
        }
    }
}