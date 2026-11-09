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

        void Start()
        {
            if(actor==null||sunlight==null||view==null||spawnPoint==null)
            { Debug.LogError("Sun Shift: scene references are incomplete.",this); enabled=false; return; }
            if(shadowPipeline!=null)
            {previousPipeline=QualitySettings.renderPipeline;QualitySettings.renderPipeline=shadowPipeline;pipelineOverridden=true;}
            Physics.SyncTransforms();SetSun(sunAngle);ResetToSpawn();
            if(!IsSupported(playerPosition))Debug.LogError("Sun Shift spawn must be inside the shadow.",this);
        }
        void OnDestroy()
        {
            if(pipelineOverridden&&QualitySettings.renderPipeline==shadowPipeline)QualitySettings.renderPipeline=previousPipeline;
        }
        public void SetSun(float degrees)
        {
            sunAngle=Mathf.Repeat(degrees,360f);
            float a=sunAngle*Mathf.Deg2Rad;
            Vector2 direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            if(sunlight!=null) sunlight.transform.rotation=Quaternion.LookRotation(new Vector3(direction.x,-Mathf.Tan(sunElevation*Mathf.Deg2Rad),direction.y));
        }
        public bool TryGround(Vector3 position,out RaycastHit nearest)
        {
            nearest=default;float distance=float.MaxValue;bool found=false;
            var ray=new Ray(new Vector3(position.x,40,position.z),Vector3.down);
            foreach(var c in groundSurfaces)
                if(c!=null&&c.enabled&&c.gameObject.activeInHierarchy&&c.Raycast(ray,out var hit,80)&&hit.distance<distance)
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
                if(r!=null&&r.enabled&&r.shadowCastingMode!=ShadowCastingMode.Off&&c.Raycast(ray,out _,200))return true;
            }
            return false;
        }
        bool PointInShadow(Vector3 p) => TryGround(p,out var hit) && IsInSunShadow(hit.point);
        public bool IsSupported(Vector3 p)
        {
            return PointInShadow(p) && PointInShadow(p+Vector3.right*shadowEdgeInset) &&
                PointInShadow(p-Vector3.right*shadowEdgeInset) && PointInShadow(p+Vector3.forward*shadowEdgeInset) &&
                PointInShadow(p-Vector3.forward*shadowEdgeInset);
        }
        // Do not allow turning the light to strand the stationary character outside its shadow.
        public void TrySetSun(float target)
        {
            // Keep the signed requested travel separate from the wrapped display angle.
            // Comparing the wrapped angle with target would loop at 0/360.
            float remaining=target-sunAngle;sunBlocked=false;
            while(Mathf.Abs(remaining)>.001f)
            {
                float step=Mathf.Clamp(remaining,-.5f,.5f);
                float previous=sunAngle;SetSun(previous+step);
                if(!IsSupported(playerPosition)){SetSun(previous);sunBlocked=true;break;}
                remaining-=step;
            }
        }
        bool TryMove(Vector3 next)
        {
            if(!TryGround(next,out var ground))return false;
            next.y=ground.point.y;
            foreach(var obstacle in shadowCasters)
                if(obstacle!=null&&obstacle.enabled&&obstacle.gameObject.activeInHierarchy&&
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
            Vector3 forward=Vector3.ProjectOnPlane(view.transform.forward,Vector3.up).normalized;
            Vector3 right=Vector3.ProjectOnPlane(view.transform.right,Vector3.up).normalized;
            StepMovement(right*Input.GetAxisRaw("Horizontal")+forward*Input.GetAxisRaw("Vertical"),Time.deltaTime);
            float turn=(Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0);
            if(turn!=0)TrySetSun(sunAngle+turn*30*Time.deltaTime);else sunBlocked=false;
            actor.position=playerPosition;
        }
        void OnGUI()
        {
            if(!Application.isPlaying||!enabled)return;
            if(hintStyle==null)hintStyle=new GUIStyle(GUI.skin.label){fontSize=14,alignment=TextAnchor.MiddleCenter};
            string hint=sunBlocked?"Shadow edge  ·  Move with the shadow":"WASD  Move     Q / E  Sun     Scroll  Zoom     Tab  Map";
            Rect rect=new Rect(0,Screen.height-38,Screen.width,26);
            hintStyle.normal.textColor=new Color(0,0,0,.7f);GUI.Label(new Rect(rect.x+1,rect.y+1,rect.width,rect.height),hint,hintStyle);
            hintStyle.normal.textColor=new Color(1,1,1,.8f);GUI.Label(rect,hint,hintStyle);
        }

    }
}
