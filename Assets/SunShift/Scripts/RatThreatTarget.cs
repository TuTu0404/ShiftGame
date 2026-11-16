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
        [Header("受击反馈（无死亡或复活）")]
        [Min(0)] public float hitFlashDuration = .25f;
        public UnityEvent onAttacked = new UnityEvent();
        [SerializeField] int hitsReceived;
        public int HitsReceived => hitsReceived;
        public bool IsHidden => city == null || city.movementLocked || city.IsSupported(transform.position);
        float nextScan, flashUntil;
        Renderer[] visuals;
        MaterialPropertyBlock block;

        void Awake()
        {
            if(city==null) city=FindObjectOfType<SunShiftPrototype>();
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
        {
            if(!isActiveAndEnabled || IsHidden || Vector3.Distance(observer,transform.position)>Mathf.Max(0,range)) return false;
            if(!requireLineOfSight) return true;
            Vector3 from=observer+Vector3.up*.7f, to=transform.position+Vector3.up*.4f;
            Vector3 delta=to-from;
            foreach(var obstacle in city.shadowCasters)
                if(obstacle!=null && obstacle.enabled && obstacle.gameObject.activeInHierarchy && !obstacle.isTrigger &&
                   obstacle.Raycast(new Ray(from,delta.normalized),out _,delta.magnitude)) return false;
            return true;
        }
        public void ReceiveAttack()
        {
            if(IsHidden || !isActiveAndEnabled) return;
            hitsReceived++; flashUntil=Time.time+hitFlashDuration; onAttacked.Invoke();
        }
        void OnDisable()
        {
            foreach(var person in PedestrianController.Active) person.Forget(this);
            if(visuals!=null) foreach(var visual in visuals) if(visual!=null) visual.SetPropertyBlock(null);
        }
    }
}
