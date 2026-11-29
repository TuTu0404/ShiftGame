using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SunShift
{
    [RequireComponent(typeof(NavMeshAgent)), DisallowMultipleComponent, DefaultExecutionOrder(200)]
    public sealed class PedestrianController : MonoBehaviour
    {
        public enum Behaviour { Patrol, Chase, Attack, Return, Alert, Search, Idle }
        public static readonly HashSet<PedestrianController> Active = new HashSet<PedestrianController>();
        [Header("巡逻路线（相对出生位置，单位：米）")]
        public Vector3[] patrolPoints = { Vector3.zero, new Vector3(6,0,0) };
        public bool loopRoute;
        [Tooltip("每个路径点的出切线，入切线镜像联动；留空使用自动切线。")]
        public Vector3[] curveTangents = new Vector3[0];
        [Min(1)] public float patrolTurnSpeed=240;
        public bool CurveBlocked { get; private set; }
        int curveFrom;
        float curveDistance;
        float[] arcLengths=new float[129];
        bool curveActive;
        public Vector3 RouteOrigin => Application.isPlaying ? origin : transform.position;
        public Quaternion RouteRotation => Application.isPlaying ? rotation : transform.rotation;
        public Vector3 Tangent(int i)
        {
            if(curveTangents!=null && curveTangents.Length==patrolPoints.Length) return curveTangents[i];
            int n=patrolPoints.Length;
            if(n<2)return Vector3.zero;
            if(!loopRoute && i==0)return (patrolPoints[1]-patrolPoints[0])/3;
            if(!loopRoute && i==n-1)return (patrolPoints[i]-patrolPoints[i-1])/3;
            return (patrolPoints[(i+1)%n]-patrolPoints[(i-1+n)%n])/6;
        }
        public Vector3 CurvePoint(int from,int to,float t)
        {
            bool reverse= !((to==from+1) || (loopRoute && from==patrolPoints.Length-1 && to==0));
            float sign=reverse?-1:1;
            Vector3 a=Waypoint(from), b=a+RouteRotation*Tangent(from)*sign;
            Vector3 d=Waypoint(to), c=d-RouteRotation*Tangent(to)*sign;
            float u=1-t;return u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;
        }
        public float CurveLength => arcLengths[128];
        public Vector3 CurveAtDistance(float distance)
        {
            int hi=1;while(hi<128 && arcLengths[hi]<distance)hi++;
            float t=(hi-1+Mathf.InverseLerp(arcLengths[hi-1],arcLengths[hi],distance))/128;
            return CurvePoint(curveFrom,waypointIndex,t);
        }

        [Min(0)] public float walkSpeed=1.6f;
        [Min(0)] public float chaseSpeed=3f;
        [Min(0)] public float waypointWait=.6f;
        [Min(.05f)] public float arrivalDistance=.25f;
        [Header("索敌缓冲")]
        [Min(0f)] public float returnDelay = .5f;
        [Header("攻击设置")]
        [Min(.1f)] public float attackRange=1.1f;
        [Min(.05f)] public float attackWindup=.35f;
        [Min(.1f)] public float attackCooldown=1.2f;
        [Min(.05f)] public float repathInterval=.25f;
        public Transform visual;
        [Header("动画")]
        public Animator animator;
        [Min(0f)] public float idleThreshold=.08f;
        [Header("头顶提示")]
        [Min(0f)] public float noticeDuration=2f;
        [Min(0f)] public float noticeHeight=.35f;
        [Min(1f)] public float noticeSize=40f;
        TMPro.TextMeshPro noticeLabel;
        Renderer[] noticeRenderers;
        float noticeUntil;
        static readonly int AnimationSpeed=Animator.StringToHash("Speed");
        Vector3 animationPreviousPosition;
        [SerializeField] Behaviour state;
        public Behaviour State => state;
        public RatThreatTarget Target => target;
        public int WaypointIndex => waypointIndex;
        NavMeshAgent agent;
        RatThreatTarget target;
        Vector3 origin, visualHome;
        Quaternion rotation;
        int waypointIndex, direction=1;
        float waitUntil, nextPath, reactionUntil;
        bool ready;
        bool waitingToReturn;
        Vector3 returnGoal;
        bool returnGoalReady, returningToRoute;
        NavMeshPath returnPath;
        float patrolAcceleration;
        Vector3 previousPosition;
        void OnEnable()
        {
            // NavMeshPath is not retained across a runtime script reload.
            if(returnPath==null) returnPath=new NavMeshPath();
            Active.Add(this);
            animationPreviousPosition=transform.position;
            if(animator==null) animator=GetComponentInChildren<Animator>();
            if(animator!=null) { animator.applyRootMotion=false; animator.SetFloat(AnimationSpeed,0f); }
        }
        void OnDisable() { if(noticeLabel!=null) noticeLabel.gameObject.SetActive(false); if(animator!=null) animator.SetFloat(AnimationSpeed,0f); Active.Remove(this); target=null; if(visual!=null) visual.localPosition=visualHome; }
        void Start()
        {
            origin=transform.position; rotation=transform.rotation;
            previousPosition=transform.position;
            if(visual!=null) visualHome=visual.localPosition;
            agent=GetComponent<NavMeshAgent>();
            patrolAcceleration=agent.acceleration;
            gameObject.AddComponent<PedestrianCaptureContact>();
            if(NavMesh.SamplePosition(origin,out var hit,2,NavMesh.AllAreas)) agent.Warp(hit.position);
            ready=agent.isOnNavMesh;
            if(!ready) { Debug.LogWarning("Pedestrian is outside the baked navigation surface: "+name,this); return; }
            BeginReturn();
        }
        public Vector3 Waypoint(int index) => RouteOrigin+RouteRotation*patrolPoints[index];
        public int NearestWaypoint()
        {
            int nearest=0; float best=float.PositiveInfinity;
            for(int i=0;i<(patrolPoints?.Length??0);i++)
            { float d=(Waypoint(i)-transform.position).sqrMagnitude; if(d<best){best=d;nearest=i;} }
            return nearest;
        }
        [Header("发现玩家音效")]
        public AudioClip discoveryClip;
        [Range(0f,1f)] public float discoveryVolume = 1f;
        double nextDiscoveryAudioTime;
        public void Notice(RatThreatTarget rat)
        {
            if(!ready || target!=null || rat==null || !rat.CanBeSeenBy(transform.position,rat.detectionRadius)) return;
            target=rat;
            if(Time.realtimeSinceStartupAsDouble>=nextDiscoveryAudioTime && discoveryClip!=null)
            {
                nextDiscoveryAudioTime=Time.realtimeSinceStartupAsDouble+30d*60d;
                var source=GetComponent<AudioSource>();
                if(source==null) source=gameObject.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.spatialBlend=1f;
                source.rolloffMode=AudioRolloffMode.Linear;
                source.minDistance=3f; source.maxDistance=30f;
                source.PlayOneShot(discoveryClip,discoveryVolume);
            }
            ShowNotice("!",new Color(1f,.25f,.12f));
            waitingToReturn=false;
            agent.speed=Mathf.Max(0f,chaseSpeed);
            // Reach the requested speed within one navigation frame, preserving path following and avoidance.
            agent.acceleration=Mathf.Max(patrolAcceleration,chaseSpeed/Mathf.Max(Time.deltaTime,.0001f));
            state=Behaviour.Chase;
            FaceTarget();
            curveActive=false;
            agent.updateRotation=false;
            agent.autoBraking=false;
            agent.isStopped=false;
            nextPath=0;
            waitUntil=0;
        }
        public void Forget(RatThreatTarget rat)
        {
            if(target!=rat) return;
            if(target==null) BeginReturn();
            else BeginSearch();
        }
        void StopForReaction()
        {
            curveActive=false;
            agent.updateRotation=false;
            agent.ResetPath();
            agent.isStopped=true;
            agent.velocity=Vector3.zero;
            if(visual!=null) visual.localPosition=visualHome;
        }
        void BeginSearch()
        {
            ShowNotice("?",new Color(1f,.85f,.2f));
            target=null;
            agent.speed=Mathf.Max(0f,walkSpeed);
            agent.acceleration=patrolAcceleration;
            state=Behaviour.Idle;
            waitingToReturn=true;
            reactionUntil=Time.time+Mathf.Max(0f,returnDelay);
            StopForReaction();
        }
        void BeginReturn()
        {
            waitingToReturn=false;
            target=null; state=Behaviour.Return; curveActive=false; waypointIndex=NearestWaypoint(); nextPath=0; waitUntil=0;
            returnGoalReady=false; returningToRoute=false; CurveBlocked=false;
            if(agent!=null) { agent.speed=Mathf.Max(0f,walkSpeed); agent.acceleration=patrolAcceleration; }
            if(visual!=null) visual.localPosition=visualHome;
            if(ready && agent.isOnNavMesh) agent.ResetPath();
        }
        void Update()
        {
            if(!ready || !agent.isOnNavMesh) return;
            if(waitingToReturn)
            {
                agent.isStopped=true;
                agent.velocity=Vector3.zero;
                if(Time.time<reactionUntil) return;
                BeginReturn();
            }
            // Concealment cancels movement and pending attacks immediately.
            if(state==Behaviour.Chase || state==Behaviour.Attack)
            {
                if(target==null || !target.CanBeSeenBy(transform.position,target.detectionRadius)) { BeginSearch(); return; }
                else { Pursue(); return; }
            }
            Patrol();
        }
        void Pursue()
        {
            state=Behaviour.Chase;
            FaceTarget();
            agent.acceleration=Mathf.Max(patrolAcceleration,chaseSpeed/Mathf.Max(Time.deltaTime,.0001f));
            MoveTo(target.transform.position,chaseSpeed,0f);
        }

        void LateUpdate()
        {
            UpdateNotice();
            UpdateAnimation();
            Vector3 delta=transform.position-previousPosition;
            previousPosition=transform.position;
            if(state==Behaviour.Chase)
            {
                FaceTarget();
                return;
            }
            if(!ready || state==Behaviour.Patrol || state==Behaviour.Attack) return;
            FaceDirection(delta);
        }

        void ShowNotice(string symbol,Color color)
        {
            if(noticeLabel==null)
            {
                noticeRenderers=GetComponentsInChildren<Renderer>(true);
                var labelObject=new GameObject("AwarenessNotice");
                labelObject.transform.SetParent(transform,false);
                noticeLabel=labelObject.AddComponent<TMPro.TextMeshPro>();
                noticeLabel.font=SunShiftPhoneTypography.Font;
                noticeLabel.fontSize=noticeSize;
                noticeLabel.fontStyle=TMPro.FontStyles.Bold;
                noticeLabel.alignment=TMPro.TextAlignmentOptions.Center;
                noticeLabel.rectTransform.sizeDelta=new Vector2(2f,2f);
                noticeLabel.transform.localScale=Vector3.one*.15f;
                noticeLabel.renderer.sortingOrder=10;
            }
            noticeLabel.text=symbol;
            noticeLabel.color=color;
            noticeUntil=Time.time+Mathf.Max(0f,noticeDuration);
            noticeLabel.gameObject.SetActive(noticeDuration>0f);
            UpdateNotice();
        }

        void UpdateNotice()
        {
            if(noticeLabel==null || !noticeLabel.gameObject.activeSelf) return;
            noticeLabel.fontSize=noticeSize;
            if(Time.time>=noticeUntil)
            {
                noticeLabel.gameObject.SetActive(false);
                return;
            }
            float top=transform.position.y+(agent==null?2f:agent.height);
            bool hasBounds=false;
            foreach(var model in noticeRenderers)
            {
                if(model==null || !model.enabled || !model.gameObject.activeInHierarchy) continue;
                top=hasBounds?Mathf.Max(top,model.bounds.max.y):model.bounds.max.y;
                hasBounds=true;
            }
            noticeLabel.transform.position=new Vector3(transform.position.x,top+noticeHeight,transform.position.z);
            var camera=Camera.main;
            if(camera!=null) noticeLabel.transform.rotation=camera.transform.rotation;
        }

        void UpdateAnimation()
        {
            Vector3 delta=Vector3.ProjectOnPlane(transform.position-animationPreviousPosition,Vector3.up);
            animationPreviousPosition=transform.position;
            if(animator==null || Time.deltaTime<=0f) return;
            float speed=delta.magnitude/Time.deltaTime;
            if(agent!=null && agent.enabled && agent.isOnNavMesh)
                speed=Mathf.Max(speed,Vector3.ProjectOnPlane(agent.velocity,Vector3.up).magnitude);
            float value=state==Behaviour.Chase ? 3f :
                state==Behaviour.Idle || state==Behaviour.Search ? 0f :
                speed<idleThreshold ? 0f : 1f;
            animator.SetFloat(AnimationSpeed,value);
        }

        void FaceTarget()
        {
            if(target==null) return;
            Vector3 direction=Vector3.ProjectOnPlane(target.transform.position-transform.position,Vector3.up);
            if(direction.sqrMagnitude>.000001f)
                transform.rotation=Quaternion.LookRotation(direction);
        }

        void FaceDirection(Vector3 direction)
        {
            direction.y=0f;
            if(direction.sqrMagnitude<.000001f) return;
            transform.rotation=Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction),patrolTurnSpeed*Time.deltaTime);
        }

        void StartCurve()
        {
            curveFrom=waypointIndex;
            if(loopRoute) waypointIndex=(waypointIndex+1)%patrolPoints.Length;
            else { if(waypointIndex==patrolPoints.Length-1)direction=-1; else if(waypointIndex==0)direction=1;waypointIndex+=direction; }
            arcLengths[0]=0;Vector3 previous=CurvePoint(curveFrom,waypointIndex,0);
            for(int i=1;i<=128;i++)
            { var p=CurvePoint(curveFrom,waypointIndex,i/128f);arcLengths[i]=arcLengths[i-1]+Vector3.Distance(previous,p);previous=p; }
            curveDistance=0;curveActive=true;CurveBlocked=false;
            agent.ResetPath();agent.isStopped=true;agent.updateRotation=false;
        }
        void Patrol()
        {
            if(state==Behaviour.Return)
            {
                if(!ReturnToRoute()) return;
                agent.ResetPath();agent.isStopped=true;
                state=Behaviour.Idle;curveActive=false;waitUntil=Time.time+waypointWait;
            }
            if(patrolPoints==null || patrolPoints.Length==0)
            {
                agent.ResetPath(); agent.isStopped=true; state=Behaviour.Idle;
                return;
            }
            waypointIndex=Mathf.Clamp(waypointIndex,0,patrolPoints.Length-1);
            if(!returningToRoute || Time.time<waitUntil || patrolPoints.Length<2 || walkSpeed<=0f)
            {
                state=Behaviour.Idle;
                return;
            }
            state=Behaviour.Patrol;
            if(!curveActive)StartCurve();
            float remaining=Mathf.Max(0,walkSpeed)*Time.deltaTime;
            // Small arc-length steps preserve curves even at low frame rates; never cut a corner through a wall.
            while(remaining>0 && curveActive)
            {
                float step=Mathf.Min(.08f,remaining), next=Mathf.Min(CurveLength,curveDistance+step);
                Vector3 desired=CurveAtDistance(next);
                if(!NavMesh.SamplePosition(desired,out var sample,.25f,agent.areaMask) ||
                   Vector3.ProjectOnPlane(sample.position-desired,Vector3.up).magnitude>.08f ||
                   NavMesh.Raycast(transform.position,sample.position,out _,agent.areaMask))
                {CurveBlocked=true;state=Behaviour.Idle;return;}
                Vector3 delta=sample.position-transform.position;
                agent.Move(delta);
                if(Vector3.ProjectOnPlane(delta,Vector3.up).sqrMagnitude>.000001f)
                    transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(Vector3.ProjectOnPlane(delta,Vector3.up)),patrolTurnSpeed*Time.deltaTime*step/Mathf.Max(.0001f,walkSpeed*Time.deltaTime));
                curveDistance=next;remaining-=step;CurveBlocked=false;
                if(curveDistance>=CurveLength-.0001f) {curveActive=false;state=Behaviour.Idle;waitUntil=Time.time+waypointWait;break;}
            }
        }
        bool ReturnToRoute()
        {
            float tolerance=Mathf.Max(.05f,arrivalDistance);
            if(!returnGoalReady)
            {
                if(Time.time<nextPath) return false;
                nextPath=Time.time+Mathf.Max(.1f,repathInterval);
                int nearest=-1;
                float best=float.PositiveInfinity;
                // A nearby authored point may be inside a building or on another NavMesh island.
                for(int i=0;i<(patrolPoints?.Length??0);i++)
                {
                    float distance=(Waypoint(i)-transform.position).sqrMagnitude;
                    if(distance>=best || !TryReturnPath(Waypoint(i),tolerance)) continue;
                    best=distance;nearest=i;
                }
                returningToRoute=nearest>=0;
                if(returningToRoute) waypointIndex=nearest;
                // With no reachable route, return home and remain idle instead of targeting an invalid point forever.
                if(!TryReturnPath(returningToRoute?Waypoint(waypointIndex):origin,tolerance)) return false;
                returnGoal=returnPath.corners.Length>0?returnPath.corners[returnPath.corners.Length-1]:transform.position;
                agent.updateRotation=false;agent.autoBraking=true;
                agent.speed=Mathf.Max(0f,walkSpeed);agent.stoppingDistance=tolerance*.5f;
                agent.isStopped=false;
                returnGoalReady=agent.SetPath(returnPath);
                if(!returnGoalReady) return false;
            }
            if(agent.pathPending) return false;
            float gap=Vector3.ProjectOnPlane(returnGoal-transform.position,Vector3.up).magnitude;
            if(gap<=tolerance && (!agent.hasPath ||
               (agent.pathStatus==NavMeshPathStatus.PathComplete && agent.remainingDistance<=tolerance))) return true;
            if(!agent.hasPath || agent.pathStatus!=NavMeshPathStatus.PathComplete)
            {
                agent.ResetPath();returnGoalReady=false;
            }
            return false;
        }
        bool TryReturnPath(Vector3 goal,float tolerance)
        {
            if(!NavMesh.SamplePosition(goal,out var hit,2f,agent.areaMask) ||
               Vector3.ProjectOnPlane(hit.position-goal,Vector3.up).magnitude>tolerance) return false;
            return agent.CalculatePath(hit.position,returnPath) && returnPath.status==NavMeshPathStatus.PathComplete;
        }
        void MoveTo(Vector3 goal,float speed,float stop)
        {
            agent.updateRotation=false;
            agent.isStopped=false;
            agent.speed=Mathf.Max(0f,speed);
            agent.autoBraking=state==Behaviour.Return;
            agent.stoppingDistance=stop;
            // Retain the current path while the next destination is calculated.
            // Refresh moving targets promptly instead of running to a stale stopping point.
            float interval=state==Behaviour.Chase ? Mathf.Min(repathInterval,.1f) : repathInterval;
            if(Time.time<nextPath && agent.hasPath) return;
            if(agent.pathPending) return;
            nextPath=Time.time+Mathf.Max(.02f,interval);
            if(NavMesh.SamplePosition(goal,out var hit,2f,agent.areaMask))
                agent.SetDestination(hit.position);
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.color=Color.red; Gizmos.DrawWireSphere(transform.position,attackRange);
        }
    }
}
