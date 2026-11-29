using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SunShift
{
    // Controls authored scene objects only. Never creates or rebuilds level geometry.
    public sealed class SunShiftPrototype : MonoBehaviour
    {
        [Header("Scene references")]
        public Transform spawnPoint;
        [Header("检测层")]
        [Tooltip("可行走地面所在层。新地面设置相同 Layer 即可参与检测。")]
        public LayerMask groundMask;
        [Tooltip("遮挡太阳的物体所在层。需有 Collider，渲染器需开启投影。")]
        public LayerMask shadowMask;
        public const string TreeShadowLayer = "SunShiftTreeShadow";
        static int? treeShadowMask;
        // Leaf cutouts take part in sunlight queries only. The non-convex mesh cannot be a trigger.
        public static int TreeShadowMask => treeShadowMask ??= LayerMask.GetMask(TreeShadowLayer);
        public Transform actor;
        public Light sunlight;
        public Camera view;
        public UniversalRenderPipelineAsset shadowPipeline;
        [Header("Gameplay")]
        [Range(0,360)] public float sunAngle=0;
        [Range(10,80)] public float sunElevation=35;
        public float speed=3.4f;
        [Header("活动范围")]
        [Tooltip("限制老鼠的活动范围。取景范围约 46x43 米，让边界离模型边缘留出半个取景宽度，镜头就不会拍到没放模型的空地。")]
        public bool limitPlayArea = true;
        [Tooltip("活动区域中心（世界坐标 XZ）。Scene 视图里的绿色线框就是它。")]
        public Vector2 playAreaCenter = new Vector2(-5.75f, 3.75f);
        [Tooltip("活动区域尺寸（米）：X 向宽、Z 向深。")]
        public Vector2 playAreaSize = new Vector2(108.5f, 122.5f);
        [Header("翻滚")]
        [Min(.1f)] public float rollDistance = 3f;
        [Min(.05f)] public float rollDuration = .35f;
        [Min(0f)] public float rollCooldown = .8f;
        public Transform rollVisual;
        [Tooltip("Optional roll pacing curve, x = progress 0..1. Empty keeps the original constant-speed roll. " +
                 "The curve only shapes when the roll advances; total displacement still equals rollDistance.")]
        public AnimationCurve rollTravelCurve;
        float rollRemaining;
        float rollTravelRise = 1f;
        float rollTravelled;
        float nextRollTime;
        Vector3 rollDirection;
        Quaternion rollRestRotation;

        public bool TryRoll()
        {
            if (movementLocked || actor == null || rollRemaining > 0 || Time.time < nextRollTime) return false;
            rollDirection = Vector3.ProjectOnPlane(actor.forward, Vector3.up).normalized;
            rollRemaining = Mathf.Max(.05f, rollDuration);
            nextRollTime = Time.time + rollRemaining + rollCooldown;
            if (rollVisual != null) rollRestRotation = rollVisual.localRotation;
            rollTravelRise = RollCurveRise();
            rollTravelled = 0f;
            return true;
        }

        public void ResetAfterCheckpoint()
        {
            if (rollRemaining > 0 && rollVisual != null) rollVisual.localRotation = rollRestRotation;
            rollRemaining = 0;
            rollTravelled = 0;
            nextRollTime = Time.time;
            movementLocked = false;
            sunAtLimit = sunBlocked = false;
        }

        // The curve guides pacing, not distance: normalise by its total rise so the roll still
        // covers rollDistance. Returns 1 when no curve is authored.
        float RollCurveRise()
        {
            if (rollTravelCurve == null || rollTravelCurve.length < 2) return 1f;
            const int samples = 128;
            float total = 0f;
            float previous = rollTravelCurve.Evaluate(0f);
            for (int i = 1; i <= samples; i++)
            {
                float value = rollTravelCurve.Evaluate(i / (float)samples);
                total += Mathf.Max(0f, value - previous);
                previous = value;
            }
            return Mathf.Max(total, .0001f);
        }
        [Tooltip("玩家跟随实际移动方向转身的速度，单位为度/秒。")]
        [Min(0f)] public float turnSpeed = 720f;
        public Vector3 playerPosition;
        RenderPipelineAsset previousPipeline;
        bool pipelineOverridden;
        GUIStyle hintStyle;
        public float shadowEdgeInset = .12f;
        public bool sunBlocked;
        [Header("Sun limit")]
        [Tooltip("Clamp the sun's heading instead of allowing a full 360 turn.")]
        public bool limitSunAngle;
        [Range(-180,360)] public float sunAngleMin = -90;
        [Range(-180,360)] public float sunAngleMax = 90;
        public bool sunAtLimit;
        [Tooltip("天气应用解锁后，可无限制旋转太阳，默认使用左右方向键。留空会自动寻找手机。")]
        public SunShiftPhoneApps phoneApps;
        [Tooltip("Owned by the sewer: movement is suspended while the player is under a lid.")]
        public bool movementLocked;
        // Read-only roll state for presentation scripts. rollRemaining stays private so the
        // controller keeps sole ownership of the roll itself.
        public bool IsRolling => rollRemaining > 0f;

        void Start()
        {
            if(actor==null||sunlight==null||view==null||spawnPoint==null)
            { Debug.LogError("Sun Shift: scene references are incomplete.",this); enabled=false; return; }
            if(shadowPipeline!=null)
            {previousPipeline=QualitySettings.renderPipeline;QualitySettings.renderPipeline=shadowPipeline;pipelineOverridden=true;}
            Physics.SyncTransforms();SetSun(sunAngle);RotateSunYaw(0);StartAtAuthoredPosition();
            if(!InsidePlayArea(playerPosition))
                Debug.LogWarning("Sun Shift: the player starts outside the play area, so the boundary stays off until it walks back in. Check playAreaCenter/playAreaSize on 00_GAMEPLAY.",this);

        }
        // A saved playerPosition is the authored start point. Without this the scene would snap
        // the actor back to the spawn anchor on every play, discarding the inspector value.
        void StartAtAuthoredPosition()
        {
            if(!TryGround(playerPosition,out var hit)){ResetToSpawn();return;}
            playerPosition=hit.point;
            if(actor!=null)actor.position=playerPosition;
        }
        void OnDestroy()
        {
            if(pipelineOverridden&&QualitySettings.renderPipeline==shadowPipeline)QualitySettings.renderPipeline=previousPipeline;
        }
        public void SetSun(float degrees)
        {
            // A limited sun never wraps, so the clamp reads as a hard stop at each edge.
            sunAngle=limitSunAngle?Mathf.Clamp(degrees,sunAngleMin,sunAngleMax):Mathf.Repeat(degrees,360f);
            float a=sunAngle*Mathf.Deg2Rad;
            Vector2 direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            if(sunlight!=null) sunlight.transform.rotation=Quaternion.LookRotation(new Vector3(direction.x,-Mathf.Tan(sunElevation*Mathf.Deg2Rad),direction.y));
        }

        public void RotateSunYaw(float deltaDegrees)
        {
            if (sunlight == null) return;
            if (phoneApps == null) phoneApps = FindObjectOfType<SunShiftPhoneApps>();
            var angles = sunlight.transform.localEulerAngles;
            // Unity wraps -360..-180 to 0..180. Keep the signed interval while clamping
            // so crossing midnight cannot jump from one boundary to the other.
            float normalizedYaw = Mathf.Repeat(angles.y, 360f);
            if (normalizedYaw > 359.999f) normalizedYaw = 0;
            float yaw = normalizedYaw - 360f;
            bool locked = phoneApps == null || !phoneApps.weatherUnlocked;
            if (locked) yaw = Mathf.Clamp(yaw, -360f, -180f);
            float requested = yaw + deltaDegrees;
            float applied = locked ? Mathf.Clamp(requested, -360f, -180f) : requested;
            sunAtLimit = locked && !Mathf.Approximately(requested, applied);
            sunBlocked = false;
            sunlight.transform.localRotation = Quaternion.Euler(angles.x, applied, angles.z);
            Vector3 direction = sunlight.transform.forward;
            sunAngle = Mathf.Repeat(Mathf.Atan2(direction.z, direction.x) * Mathf.Rad2Deg, 360f);
        }
        readonly RaycastHit[] shadowHits=new RaycastHit[64];
        // Editor authoring/navigation utilities only; gameplay queries use the physics layer masks directly.
        public Collider[] GroundColliders() => FindObjectsOfType<Collider>().Where(c=>(groundMask.value & (1<<c.gameObject.layer))!=0).ToArray();
        public Collider[] ShadowColliders() => FindObjectsOfType<Collider>().Where(c=>(shadowMask.value & (1<<c.gameObject.layer))!=0).ToArray();
        public bool TryGround(Vector3 position,out RaycastHit nearest)
        {
            return Physics.Raycast(new Vector3(position.x,40,position.z),Vector3.down,out nearest,80,groundMask,QueryTriggerInteraction.Collide);
        }
        public bool InsidePlayArea(Vector3 position)
        {
            if(!limitPlayArea)return true;
            Vector2 half=playAreaSize*.5f;
            return Mathf.Abs(position.x-playAreaCenter.x)<=half.x && Mathf.Abs(position.z-playAreaCenter.y)<=half.y;
        }
        void OnDrawGizmos()
        {
            if(!limitPlayArea)return;
            Vector3 center=new Vector3(playAreaCenter.x,.05f,playAreaCenter.y);
            Vector3 size=new Vector3(playAreaSize.x,.1f,playAreaSize.y);
            Gizmos.color=new Color(.2f,1f,.55f,.12f);Gizmos.DrawCube(center,size);
            Gizmos.color=new Color(.2f,1f,.55f,.9f);Gizmos.DrawWireCube(center,size);
        }
        public bool IsInSunShadow(Vector3 groundPoint)
        {
            if(sunlight==null)return false;
            Vector3 towardSun=-sunlight.transform.forward;
            var ray=new Ray(groundPoint+towardSun*.003f,towardSun);
            int count=Physics.RaycastNonAlloc(ray,shadowHits,200,shadowMask,QueryTriggerInteraction.Collide);
            var hits=shadowHits;
            if(count==shadowHits.Length){hits=Physics.RaycastAll(ray,200,shadowMask,QueryTriggerInteraction.Collide);count=hits.Length;}
            for(int i=0;i<count;i++)
            {
                var collider = hits[i].collider;
                var r = (TreeShadowMask & (1 << collider.gameObject.layer)) != 0
                    ? collider.GetComponentInParent<Renderer>()
                    : collider.GetComponent<Renderer>();
                if(r!=null && r.enabled && r.shadowCastingMode!=ShadowCastingMode.Off)return true;
            }
            return false;
        }
        public bool HasSolidObstacle(Vector3 bodyCenter,float radius)
            => Physics.CheckSphere(bodyCenter,radius,shadowMask.value & ~TreeShadowMask,QueryTriggerInteraction.Ignore);
        public bool HasSightObstacle(Vector3 start,Vector3 end)
            => HasSightObstacle(start,end,out _);
        public bool HasSightObstacle(Vector3 start,Vector3 end,out RaycastHit hit)
            => Physics.Linecast(start,end,out hit,shadowMask.value & ~TreeShadowMask,QueryTriggerInteraction.Ignore);
        public bool PointInShadow(Vector3 p) => TryGround(p,out var hit) && IsInSunShadow(hit.point);
        public bool IsSupported(Vector3 p)
        {
            return PointInShadow(p) && PointInShadow(p+Vector3.right*shadowEdgeInset) &&
                PointInShadow(p-Vector3.right*shadowEdgeInset) && PointInShadow(p+Vector3.forward*shadowEdgeInset) &&
                PointInShadow(p-Vector3.forward*shadowEdgeInset);
        }
        // Shade is concealment, not a movement or sun-rotation constraint.
        public void TrySetSun(float target)
        {
            sunBlocked=false;
            sunAtLimit=limitSunAngle && (target<sunAngleMin || target>sunAngleMax);
            SetSun(target);
        }
        bool TryMove(Vector3 next)
        {
            // The camera frames about 46x43 m of ground, so the roaming range is what keeps
            // unmodelled ground out of shot. A rat already outside is never trapped inside.
            if(limitPlayArea && InsidePlayArea(playerPosition) && !InsidePlayArea(next))return false;
            if(!TryGround(next,out var ground))return false;
            next.y=ground.point.y;
            // Trigger casters shade the rat without blocking its movement.
            if(HasSolidObstacle(next+Vector3.up*.55f,.23f))return false;
            playerPosition=next;return true;
        }
        public void StepMovement(Vector3 direction,float dt, float movementSpeed = -1f)
        {
            Vector3 previousPosition = playerPosition;
            Vector3 displacement=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(direction,Vector3.up),1)*
                (movementSpeed >= 0 ? movementSpeed : speed)*Mathf.Clamp(dt,0,1);
            int count=Mathf.Max(1,Mathf.CeilToInt(displacement.magnitude/.035f));Vector3 delta=displacement/count;
            for(int i=0;i<count;i++)
            {
                if(!TryMove(playerPosition+delta))
                {
                    // Slide along a boundary instead of sticking on diagonal input.
                    TryMove(playerPosition+new Vector3(delta.x,0,0));
                    TryMove(playerPosition+new Vector3(0,0,delta.z));
                }
            }
            Vector3 movement = Vector3.ProjectOnPlane(playerPosition - previousPosition, Vector3.up);
            if (actor != null && movement.sqrMagnitude > .000001f)
                actor.rotation = Quaternion.RotateTowards(actor.rotation, Quaternion.LookRotation(movement),
                    Mathf.Max(0f, turnSpeed) * Mathf.Clamp(dt, 0, 1));
        }
        public void ResetToSpawn()
        {
            playerPosition=spawnPoint.position;if(TryGround(playerPosition,out var hit))playerPosition=hit.point;
            if(actor!=null)actor.position=playerPosition;
        }
        public void Restart(){sunBlocked=false;SetSun(0);ResetToSpawn();}
        void Update()
        {
            if(actor==null)return;
            // The sun stays steerable even while the player is hiding under a manhole.
            float turn=SunShiftControls.GameplayBlocked ? 0 :
                (SunShiftControls.Held(SunShiftAction.SunRight)?1:0)-(SunShiftControls.Held(SunShiftAction.SunLeft)?1:0);
            if(turn!=0)RotateSunYaw(-turn*30*Time.deltaTime);else{sunBlocked=false;sunAtLimit=false;}
            if (rollRemaining > 0)
            {
                float step = Mathf.Min(Time.deltaTime, rollRemaining);
                if (!movementLocked)
                {
                    if (rollTravelCurve != null && rollTravelCurve.length >= 2)
                    {
                        // Advance only where the curve rises. The flat tail is the landing pose,
                        // which is what stops the mouse from sliding through the last frames.
                        float duration = Mathf.Max(.05f, rollDuration);
                        float from = 1 - rollRemaining / duration;
                        float to = 1 - (rollRemaining - step) / duration;
                        float rise = Mathf.Max(0f, rollTravelCurve.Evaluate(to) - rollTravelCurve.Evaluate(from));
                        float advance = rise / rollTravelRise * rollDistance;
                        // Normalising with a fixed sample count is only approximate, so clamp the
                        // accumulated travel to the authored distance.
                        advance = Mathf.Min(advance, Mathf.Max(0f, rollDistance - rollTravelled));
                        rollTravelled += advance;
                        if (advance > 0f) StepMovement(rollDirection, 1f, advance);
                    }
                    else
                        StepMovement(rollDirection, step, rollDistance / Mathf.Max(.05f, rollDuration));
                }
                rollRemaining = movementLocked ? 0 : Mathf.Max(0, rollRemaining - step);
                if (rollVisual != null)
                    rollVisual.localRotation = rollRemaining > 0
                        ? rollRestRotation * Quaternion.AngleAxis((1 - rollRemaining / Mathf.Max(.05f, rollDuration)) * 360, Vector3.right)
                        : rollRestRotation;
            }
            else if(!movementLocked)
            {
                Vector3 forward=Vector3.ProjectOnPlane(view.transform.forward,Vector3.up).normalized;
                Vector3 right=Vector3.ProjectOnPlane(view.transform.right,Vector3.up).normalized;
                Vector2 movement = SunShiftControls.Movement;
                StepMovement(right*movement.x+forward*movement.y,Time.deltaTime);
            }
            actor.position=playerPosition;
        }
        void OnGUI()
        {
            if (SunShiftSceneTransition.IsRunning || SunShiftPauseMenu.IsPaused || SunShiftCaughtUI.IsCaught) return;
            if(!Application.isPlaying||!enabled)return;
            if(hintStyle==null)hintStyle=new GUIStyle(GUI.skin.label){fontSize=14,alignment=TextAnchor.MiddleCenter};
            string hint=sunBlocked?"Shadow edge  ·  Move with the shadow":
                sunAtLimit?"Sun limit reached  ·  Turn back":
                $"{SunShiftControls.KeyLabel(SunShiftControls.Binding(SunShiftAction.Forward,false))}/"+
                $"{SunShiftControls.KeyLabel(SunShiftControls.Binding(SunShiftAction.Left,false))}/"+
                $"{SunShiftControls.KeyLabel(SunShiftControls.Binding(SunShiftAction.Backward,false))}/"+
                $"{SunShiftControls.KeyLabel(SunShiftControls.Binding(SunShiftAction.Right,false))}  Move    "+
                $"{SunShiftControls.KeyLabel(SunShiftControls.Binding(SunShiftAction.SunLeft,false))} / "+
                $"{SunShiftControls.KeyLabel(SunShiftControls.Binding(SunShiftAction.SunRight,false))}  Sun    "+
                $"{SunShiftControls.KeyLabel(SunShiftControls.Binding(SunShiftAction.Phone,false))}  Phone";
            Rect rect=new Rect(0,Screen.height-38,Screen.width,26);
            hintStyle.normal.textColor=new Color(0,0,0,.7f);GUI.Label(new Rect(rect.x+1,rect.y+1,rect.width,rect.height),hint,hintStyle);
            hintStyle.normal.textColor=new Color(1,1,1,.8f);GUI.Label(rect,hint,hintStyle);
        }

    }
}
