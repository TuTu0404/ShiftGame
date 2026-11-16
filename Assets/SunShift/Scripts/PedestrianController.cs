using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SunShift
{
    [RequireComponent(typeof(NavMeshAgent)), DisallowMultipleComponent, DefaultExecutionOrder(200)]
    public sealed class PedestrianController : MonoBehaviour
    {
        public enum Behaviour { Patrol, Chase, Attack, Return }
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
        [Header("攻击设置")]
        [Min(.1f)] public float attackRange=1.1f;
        [Min(.05f)] public float attackWindup=.35f;
        [Min(.1f)] public float attackCooldown=1.2f;
        [Min(.05f)] public float repathInterval=.25f;
        public Transform visual;
        [SerializeField] Behaviour state;
        public Behaviour State => state;
        public RatThreatTarget Target => target;
        public int WaypointIndex => waypointIndex;
        NavMeshAgent agent;
        RatThreatTarget target;
        Vector3 origin, visualHome;
        Quaternion rotation;
        int waypointIndex, direction=1;
        float waitUntil, nextPath, strikeAt, nextAttack;
        bool ready;
        void OnEnable() { Active.Add(this); }
        void OnDisable() { Active.Remove(this); target=null; if(visual!=null) visual.localPosition=visualHome; }
        void Start()
        {
            origin=transform.position; rotation=transform.rotation;
            if(visual!=null) visualHome=visual.localPosition;
            agent=GetComponent<NavMeshAgent>();
            if(NavMesh.SamplePosition(origin,out var hit,2,NavMesh.AllAreas)) agent.Warp(hit.position);
            ready=agent.isOnNavMesh;
            if(!ready) { Debug.LogWarning("Pedestrian is outside the baked navigation surface: "+name,this); return; }
            state=Behaviour.Return; waypointIndex=NearestWaypoint();
        }
        public Vector3 Waypoint(int index) => RouteOrigin+RouteRotation*patrolPoints[index];
        public int NearestWaypoint()
        {
            int nearest=0; float best=float.PositiveInfinity;
            for(int i=0;i<(patrolPoints?.Length??0);i++)
            { float d=(Waypoint(i)-transform.position).sqrMagnitude; if(d<best){best=d;nearest=i;} }
            return nearest;
        }
        public void Notice(RatThreatTarget rat)
        {
            if(!ready || target!=null || rat==null || !rat.CanBeSeenBy(transform.position,rat.detectionRadius)) return;
            target=rat; state=Behaviour.Chase; curveActive=false; agent.updateRotation=true; nextPath=0; waitUntil=0;
        }
        public void Forget(RatThreatTarget rat) { if(target==rat) BeginReturn(); }
        void BeginReturn()
        {
            target=null; state=Behaviour.Return; curveActive=false; waypointIndex=NearestWaypoint(); nextPath=0; waitUntil=0;
            if(visual!=null) visual.localPosition=visualHome;
            if(ready && agent.isOnNavMesh) agent.ResetPath();
        }
        void Update()
        {
            if(!ready || !agent.isOnNavMesh) return;
            // Concealment cancels windup and damage immediately, independently of scan frequency.
            if(state==Behaviour.Chase || state==Behaviour.Attack)
            {
                if(target==null || !target.isActiveAndEnabled || target.IsHidden) BeginReturn();
                else { Pursue(); return; }
            }
            Patrol();
        }
        void Pursue()
        {
            bool canStrike=target.CanBeSeenBy(transform.position,attackRange);
            if(state==Behaviour.Attack)
            {
                if(!canStrike) { state=Behaviour.Chase; if(visual!=null) visual.localPosition=visualHome; }
                else
                {
                    if(visual!=null) visual.localPosition=visualHome+Vector3.forward*(.22f*Mathf.Sin(Mathf.Clamp01(1-(strikeAt-Time.time)/Mathf.Max(.05f,attackWindup))*Mathf.PI));
                    if(Time.time>=strikeAt)
                    { target.ReceiveAttack(); nextAttack=Time.time+Mathf.Max(.1f,attackCooldown); state=Behaviour.Chase; if(visual!=null) visual.localPosition=visualHome; }
                    return;
                }
            }
            if(canStrike)
            {
                agent.isStopped=true;
                Vector3 look=Vector3.ProjectOnPlane(target.transform.position-transform.position,Vector3.up);
                if(look.sqrMagnitude>.001f) transform.rotation=Quaternion.LookRotation(look);
                if(Time.time>=nextAttack) { state=Behaviour.Attack; strikeAt=Time.time+Mathf.Max(.05f,attackWindup); }
            }
            else MoveTo(target.transform.position,chaseSpeed,attackRange*.7f);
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
            if(patrolPoints==null || patrolPoints.Length==0) { agent.isStopped=true;return; }
            waypointIndex=Mathf.Clamp(waypointIndex,0,patrolPoints.Length-1);
            if(state==Behaviour.Return)
            {
                Vector3 goal=Waypoint(waypointIndex);
                if(Vector3.ProjectOnPlane(goal-transform.position,Vector3.up).magnitude>.06f)
                {MoveTo(goal,walkSpeed,.025f);return;}
                agent.ResetPath();agent.isStopped=true;
                state=Behaviour.Patrol;curveActive=false;waitUntil=Time.time+waypointWait;
            }
            if(Time.time<waitUntil || patrolPoints.Length<2)return;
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
                {CurveBlocked=true;return;}
                Vector3 delta=sample.position-transform.position;
                agent.Move(delta);
                if(Vector3.ProjectOnPlane(delta,Vector3.up).sqrMagnitude>.000001f)
                    transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(Vector3.ProjectOnPlane(delta,Vector3.up)),patrolTurnSpeed*Time.deltaTime*step/Mathf.Max(.0001f,walkSpeed*Time.deltaTime));
                curveDistance=next;remaining-=step;CurveBlocked=false;
                if(curveDistance>=CurveLength-.0001f) {curveActive=false;waitUntil=Time.time+waypointWait;break;}
            }
        }
        void MoveTo(Vector3 goal,float speed,float stop)
        {
            agent.updateRotation=true; agent.isStopped=false; agent.speed=Mathf.Max(0,speed); agent.stoppingDistance=stop;
            if(Time.time<nextPath) return;
            nextPath=Time.time+Mathf.Max(.05f,repathInterval);
            if(NavMesh.SamplePosition(goal,out var hit,2,NavMesh.AllAreas)) agent.SetDestination(hit.position);
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.color=Color.red; Gizmos.DrawWireSphere(transform.position,attackRange);
        }
    }
}
