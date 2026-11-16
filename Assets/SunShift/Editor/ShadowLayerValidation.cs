using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace SunShift.Editor
{
    public static class ShadowLayerValidation
    {
        [MenuItem("Sun Shift/Debug/验证 Layer 阴影检测")]
        static void Verify()
        {
            var city=Object.FindObjectOfType<SunShiftPrototype>();
            if(city==null || city.sunlight==null)throw new Exception("缺少城市或太阳");
            var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var caster=GameObject.CreatePrimitive(PrimitiveType.Cube);GameObject copy=null;
            try
            {
                Vector3 point=new Vector3(1000,0,1000);
                ground.layer=LayerMask.NameToLayer(ShadowSceneRegistration.GroundLayer);
                ground.transform.position=point-Vector3.up*.5f;ground.transform.localScale=new Vector3(20,1,20);
                caster.layer=LayerMask.NameToLayer(ShadowSceneRegistration.ShadowLayer);
                caster.transform.position=point-city.sunlight.transform.forward*5;
                caster.transform.localScale=Vector3.one*2;Physics.SyncTransforms();
                if(!city.TryGround(point,out var hit) || Mathf.Abs(hit.point.y)>.01f)throw new Exception("地面层检测失败");
                if(!city.IsSupported(point))throw new Exception("新增遮光物未生效");
                caster.layer=0;Physics.SyncTransforms();
                if(city.PointInShadow(point))throw new Exception("非遮光层仍然遮光");
                caster.layer=LayerMask.NameToLayer(ShadowSceneRegistration.ShadowLayer);
                copy=Object.Instantiate(caster);caster.SetActive(false);Physics.SyncTransforms();
                if(!city.IsSupported(point))throw new Exception("复制遮光物未自动生效");
                copy.GetComponent<Collider>().isTrigger=true;Physics.SyncTransforms();
                if(!city.IsSupported(point) || city.HasSolidObstacle(copy.transform.position,.1f))throw new Exception("触发器遮光/通行行为错误");
                copy.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                if(city.PointInShadow(point))throw new Exception("关闭投影后仍被识别为阴影");
                Directory.CreateDirectory("Artifacts");File.WriteAllText("Artifacts/Shadow-layer-verification.txt","PASS: layer ground queries; newly created and duplicated casters work without registration; wrong layer ignored; trigger casts shade without blocking; disabled shadow casting ignored.");
                Debug.Log("SHADOW LAYER PASS");
            }
            finally {Object.DestroyImmediate(ground);Object.DestroyImmediate(caster);if(copy!=null)Object.DestroyImmediate(copy);Physics.SyncTransforms();}
        }
    }
}
