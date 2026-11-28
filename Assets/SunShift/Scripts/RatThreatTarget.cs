using UnityEngine;
using UnityEngine.Events;

namespace SunShift
{
    [DisallowMultipleComponent, DefaultExecutionOrder(100)]
    public sealed class RatThreatTarget : MonoBehaviour
    {
        public SunShiftPrototype city;
        [Header("索敌设置")]
        [Min(0)] public float detectionRadius = 12f;
        [Min(.02f)] public float scanInterval = .1f;
        public bool requireLineOfSight = true;
        [Header("抓捕反馈")]
        [Min(0)] public float hitFlashDuration = .25f;
        public UnityEvent onAttacked = new UnityEvent();
        [SerializeField] int hitsReceived;
        public int HitsReceived => hitsReceived;
        public bool IsHidden => Time.time < protectedUntil || city == null || city.movementLocked || city.IsSupported(transform.position);
        float nextScan, flashUntil;
        float protectedUntil;

        public void ResumeAfterCheckpoint()
        {
            protectedUntil = Time.time + 2f;
            nextScan = protectedUntil;
            flashUntil = 0;
            foreach (var person in PedestrianController.Active) person.Forget(this);
        }
        Renderer[] visuals;
        MaterialPropertyBlock block;

        void Awake()
        {
            if(GetComponent<Collider>()==null)
            {
                var body=gameObject.AddComponent<CapsuleCollider>();
                body.radius=.25f;
                body.height=.8f;
                body.center=Vector3.up*.4f;
            }
            if(GetComponent<SunShiftCaughtUI>()==null) gameObject.AddComponent<SunShiftCaughtUI>();
        }
        void OnEnable()
        {
            if(city==null) city=FindObjectOfType<SunShiftPrototype>();
            // Runtime caches are lost on a script reload; Awake is not called again.
            visuals=GetComponentsInChildren<Renderer>();
            block=new MaterialPropertyBlock();
        }
        void OnValidate() { detectionRadius=Mathf.Max(0,detectionRadius); }
        void Update()
        {
            if(Time.time>=nextScan)
            {
                nextScan=Time.time+Mathf.Max(.02f,scanInterval);
                if(!IsHidden)
                    foreach(var person in PedestrianController.Active)
                        if(CanBeSeenBy(person.transform.position,detectionRadius)) person.Notice(this);
            }
            foreach(var visual in visuals)
            {
                if(visual==null || visual.sharedMaterial==null) continue;
                visual.GetPropertyBlock(block);
                block.SetColor("_BaseColor",Time.time<flashUntil ? new Color(1f,.3f,.2f) : visual.sharedMaterial.GetColor("_BaseColor"));
                visual.SetPropertyBlock(block);
            }
        }
        public bool CanBeSeenBy(Vector3 observer,float range)
            => GetVisibility(observer,range,out _)==Visibility.Visible;

        public enum Visibility { Visible, Disabled, Hidden, OutOfRange, Occluded, MissingCity }
        public static Vector3 SightOrigin(Vector3 observer) => observer+Vector3.up*.7f;
        public Vector3 SightTarget => transform.position+Vector3.up*.4f;

        // Shared by gameplay and Scene diagnostics so debug lines use the exact same query.
        public Visibility GetVisibility(Vector3 observer,float range,out RaycastHit obstruction)
        {
            obstruction=default;
            if(!isActiveAndEnabled) return Visibility.Disabled;
            if(city==null) return Visibility.MissingCity;
            if(IsHidden) return Visibility.Hidden;
            if(Vector3.Distance(observer,transform.position)>Mathf.Max(0,range)) return Visibility.OutOfRange;
            if(requireLineOfSight && city.HasSightObstacle(SightOrigin(observer),SightTarget,out obstruction))
                return Visibility.Occluded;
            return Visibility.Visible;
        }
        public void ReceiveAttack()
        {
            if(IsHidden || !isActiveAndEnabled || SunShiftCaughtUI.IsCaught || SunShiftPauseMenu.IsPaused || SunShiftSceneTransition.IsRunning) return;
            hitsReceived++; flashUntil=Time.time+hitFlashDuration;
            GetComponent<SunShiftCaughtUI>().Show();
            onAttacked.Invoke();
        }
        void OnDisable()
        {
            foreach(var person in PedestrianController.Active) person.Forget(this);
            if(visuals!=null) foreach(var visual in visuals) if(visual!=null) visual.SetPropertyBlock(null);
        }
    }
}
