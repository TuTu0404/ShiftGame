using System.Collections.Generic;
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
        public List<Collider> groundSurfaces = new List<Collider>();
        public List<Collider> shadowCasters = new List<Collider>();
        public Transform actor;
        public Light sunlight;
        public Camera view;
        public UniversalRenderPipelineAsset shadowPipeline;
        [Header("Gameplay")]
        [Range(0,360)] public float sunAngle=0;
        [Range(10,80)] public float sunElevation=35;
        public float speed=3.4f;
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
        [Tooltip("Owned by the sewer: movement is suspended while the player is under a lid.")]
        public bool movementLocked;

        void Start()
        {
            if(actor==null||sunlight==null||view==null||spawnPoint==null)
            { Debug.LogError("Sun Shift: scene references are incomplete.",this); enabled=false; return; }
            if(shadowPipeline!=null)
            {previousPipeline=QualitySettings.renderPipeline;QualitySettings.renderPipeline=shadowPipeline;pipelineOverridden=true;}
            Physics.SyncTransforms();SetSun(sunAngle);StartAtAuthoredPosition();
            if(!IsSupported(playerPosition))Debug.LogError("Sun Shift spawn must be inside the shadow.",this);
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
        // Collider.Raycast may skip trigger colliders, but a trigger must still read as a solid
        // shadow caster shape. Those fall back to a query that explicitly includes triggers.
        static bool Hits(Collider c,Ray ray,float maxDistance,out RaycastHit hit)
        {
            hit=default;
            if(!c.isTrigger)return c.Raycast(ray,out hit,maxDistance);
            var hits=Physics.RaycastAll(ray,maxDistance,~0,QueryTriggerInteraction.Collide);
            float best=float.MaxValue;bool found=false;
            for(int i=0;i<hits.Length;i++)
                if(hits[i].collider==c&&hits[i].distance<best){best=hits[i].distance;hit=hits[i];found=true;}
            return found;
        }
        public bool TryGround(Vector3 position,out RaycastHit nearest)
        {
            nearest=default;float distance=float.MaxValue;bool found=false;
            var ray=new Ray(new Vector3(position.x,40,position.z),Vector3.down);
            foreach(var c in groundSurfaces)
                if(c!=null&&c.enabled&&c.gameObject.activeInHierarchy&&Hits(c,ray,80,out var hit)&&hit.distance<distance)
                {nearest=hit;distance=hit.distance;found=true;}
            return found;
        }
        public bool IsInSunShadow(Vector3 groundPoint)
        {
            if(sunlight==null)return false;
            var towardSun=-sunlight.transform.forward;
            var ray=new Ray(groundPoint+towardSun*.003f,towardSun);
            foreach(var c in shadowCasters)
            {
                if(c==null||!c.enabled||!c.gameObject.activeInHierarchy)continue;
                var r=c.GetComponent<Renderer>();
                if(r!=null&&r.enabled&&r.shadowCastingMode!=ShadowCastingMode.Off&&Hits(c,ray,200,out _))return true;
            }
            return false;
        }
        public bool PointInShadow(Vector3 p) => TryGround(p,out var hit) && IsInSunShadow(hit.point);
        public bool IsSupported(Vector3 p)
        {
            return PointInShadow(p) && PointInShadow(p+Vector3.right*shadowEdgeInset) &&
                PointInShadow(p-Vector3.right*shadowEdgeInset) && PointInShadow(p+Vector3.forward*shadowEdgeInset) &&
                PointInShadow(p-Vector3.forward*shadowEdgeInset);
        }
        // Do not allow turning the light to strand the stationary character outside its shadow.
        // Under a sewer cover the player is sheltered, so the sun is free to steer anywhere from
        // there: the cover itself has to land in shade before they can climb back out.
        public void TrySetSun(float target)
        {
            sunBlocked=false;sunAtLimit=false;
            if(limitSunAngle)
            {
                float clamped=Mathf.Clamp(target,sunAngleMin,sunAngleMax);
                if(Mathf.Abs(clamped-target)>.001f)sunAtLimit=true;
                target=clamped;
            }
            // Keep the signed requested travel separate from the wrapped display angle.
            // Comparing the wrapped angle with target would loop at 0/360.
            float remaining=target-sunAngle;
            while(Mathf.Abs(remaining)>.001f)
            {
                float step=Mathf.Clamp(remaining,-.5f,.5f);
                float previous=sunAngle;SetSun(previous+step);
                // Sheltered by the sewer cover: the player's own footprint no longer caps the sun.
                if(!movementLocked&&!IsSupported(playerPosition)){SetSun(previous);sunBlocked=true;break;}
                remaining-=step;
            }
        }
        bool TryMove(Vector3 next)
        {
            if(!TryGround(next,out var ground))return false;
            next.y=ground.point.y;
            // Triggers keep casting shade but stop being solid: the player may walk through them.
            foreach(var obstacle in shadowCasters)
                if(obstacle!=null&&obstacle.enabled&&obstacle.gameObject.activeInHierarchy&&!obstacle.isTrigger&&
                    Vector3.Distance(obstacle.ClosestPoint(next+Vector3.up*.55f),next+Vector3.up*.55f)<.23f)return false;
            if(!IsSupported(next))return false;
            playerPosition=next;return true;
        }
        public void StepMovement(Vector3 direction,float dt)
        {
            Vector3 displacement=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(direction,Vector3.up),1)*speed*Mathf.Clamp(dt,0,1);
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
            float turn=(Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0);
            if(turn!=0)TrySetSun(sunAngle+turn*30*Time.deltaTime);else{sunBlocked=false;sunAtLimit=false;}
            if(!movementLocked)
            {
                Vector3 forward=Vector3.ProjectOnPlane(view.transform.forward,Vector3.up).normalized;
                Vector3 right=Vector3.ProjectOnPlane(view.transform.right,Vector3.up).normalized;
                StepMovement(right*Input.GetAxisRaw("Horizontal")+forward*Input.GetAxisRaw("Vertical"),Time.deltaTime);
            }
            actor.position=playerPosition;
        }
        void OnGUI()
        {
            if(!Application.isPlaying||!enabled)return;
            if(hintStyle==null)hintStyle=new GUIStyle(GUI.skin.label){fontSize=14,alignment=TextAnchor.MiddleCenter};
            string hint=sunBlocked?"Shadow edge  ·  Move with the shadow":
                sunAtLimit?"Sun limit reached  ·  Turn back":"WASD  Move     Q / E  Sun     Scroll  Zoom     Tab  Map";
            Rect rect=new Rect(0,Screen.height-38,Screen.width,26);
            hintStyle.normal.textColor=new Color(0,0,0,.7f);GUI.Label(new Rect(rect.x+1,rect.y+1,rect.width,rect.height),hint,hintStyle);
            hintStyle.normal.textColor=new Color(1,1,1,.8f);GUI.Label(rect,hint,hintStyle);
        }

    }
}
