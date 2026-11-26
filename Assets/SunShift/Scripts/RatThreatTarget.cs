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
            if(city==null) city=FindObjectOfType<SunShiftPrototype>();
            visuals=GetComponentsInChildren<Renderer>();
            block=new MaterialPropertyBlock();
            if(GetComponent<Collider>()==null)
            {
                var body=gameObject.AddComponent<CapsuleCollider>();
                body.radius=.25f;
                body.height=.8f;
                body.center=Vector3.up*.4f;
            }
            if(GetComponent<SunShiftCaughtUI>()==null) gameObject.AddComponent<SunShiftCaughtUI>();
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
        {
            if(!isActiveAndEnabled || IsHidden || Vector3.Distance(observer,transform.position)>Mathf.Max(0,range)) return false;
            if(!requireLineOfSight) return true;
            Vector3 from=observer+Vector3.up*.7f, to=transform.position+Vector3.up*.4f;
            return !city.HasSightObstacle(from,to);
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
