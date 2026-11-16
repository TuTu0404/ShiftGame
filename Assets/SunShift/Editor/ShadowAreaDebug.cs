using System.Collections.Generic;
using System.Diagnostics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunShift.Editor
{
    // Editor-only sampling of the exact gameplay predicate, not a replacement shadow renderer.
    [InitializeOnLoad]
    public sealed class ShadowAreaDebug : EditorWindow
    {
        struct Cell { public Vector3 point; public bool full; }
        static bool visible;
        static float radius=20, spacing=.5f;
        static List<Cell> cells=new List<Cell>();
        static List<Cell> pending=new List<Cell>();
        static Vector3 displayedCenter;
        static float displayedStep, displayedRadius;
        static SunShiftPrototype city;
        static Vector3 center;
        static int cursor,side;
        static float step;
        static bool building;
        static double nextBuild;
        static readonly Vector3[] quad=new Vector3[4];
        static ShadowAreaDebug()
        {
            SceneView.duringSceneGui+=Draw;
            EditorApplication.update+=Tick;
        }
        [MenuItem("Sun Shift/Debug/显示阴影判定区域")]
        public static void Open()
        {
            visible=true;
            GetWindow<ShadowAreaDebug>("阴影判定调试");
            Refresh();
            if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.Repaint();
        }
        void OnGUI()
        {
            EditorGUI.BeginChangeCheck();
            visible=EditorGUILayout.Toggle("显示判定区域",visible);
            radius=EditorGUILayout.Slider("显示半径（米）",radius,5,50);
            spacing=EditorGUILayout.Slider("采样间距（米）",spacing,.2f,2);
            if(EditorGUI.EndChangeCheck())Refresh();
            EditorGUILayout.HelpBox("红色：完整脚底判定在阴影中，可隐藏。橙色：中心点有阴影，但脚底边缘仍暴露。网格是采样示意，不是精确阴影轮廓；缩小间距可细看边界。",MessageType.Info);
            EditorGUILayout.HelpBox("以场景视图中心为采样中心。移动视图或转动太阳后自动刷新；只绘制在场景视图，不修改玩法或游戏画面。老鼠脚边显示实际使用的五个检测点：红色命中阴影，灰色未命中。",MessageType.None);
            if(GUILayout.Button("查看老鼠附近"))
            {
                city=Object.FindObjectOfType<SunShiftPrototype>();
                if(city!=null && city.actor!=null)
                {
                    var view=SceneView.lastActiveSceneView ?? GetWindow<SceneView>();
                    view.Frame(new Bounds(city.actor.position,Vector3.one*radius*1.5f),false);view.Focus();
                }
                Refresh();
            }
            if(GUILayout.Button("立即重新采样"))Refresh();
            EditorGUILayout.LabelField(building?"正在采样…":"采样完成",cells.Count+" 个阴影网格");
        }
        static void Refresh(){building=false;nextBuild=0;SceneView.RepaintAll();}
        static void Begin()
        {
            city=Object.FindObjectOfType<SunShiftPrototype>();
            if(city==null)return;
            Physics.SyncTransforms();
            var view=SceneView.lastActiveSceneView;
            center=view!=null?view.pivot:city.actor!=null?city.actor.position:Vector3.zero;
            // Limit the number of queries for large views, keeping the editor responsive.
            step=Mathf.Max(spacing,radius/70);side=Mathf.CeilToInt(radius*2/step);
            center.x=Mathf.Floor(center.x/step)*step;center.z=Mathf.Floor(center.z/step)*step;
            pending.Clear();cursor=0;building=true;
        }
        static void Tick()
        {
            if(!visible || EditorApplication.isCompiling)return;
            if(!building)
            {if(EditorApplication.timeSinceStartup<nextBuild)return;Begin();}
            if(city==null)return;
            var watch=Stopwatch.StartNew();
            while(cursor<side*side && watch.Elapsed.TotalMilliseconds<4)
            {
                int index=cursor++;
                Vector3 p=new Vector3(center.x-radius+(index%side+.5f)*step,0,center.z-radius+(index/side+.5f)*step);
                if(city.TryGround(p,out var ground) && city.IsInSunShadow(ground.point))
                    pending.Add(new Cell{point=ground.point,full=city.IsSupported(ground.point)});
            }
            if(cursor>=side*side)
            {
                var old=cells;cells=pending;pending=old;
                displayedCenter=center;displayedStep=step;displayedRadius=radius;
                building=false;nextBuild=EditorApplication.timeSinceStartup+.75;
            }
            SceneView.RepaintAll();
        }
        static void Draw(SceneView view)
        {
            if(!visible || city==null || Event.current.type!=EventType.Repaint)return;
            var depth=Handles.zTest;var color=Handles.color;
            Handles.zTest=CompareFunction.LessEqual;
            float half=displayedStep*.48f;
            foreach(var cell in cells)
            {
                Vector3 p=cell.point+Vector3.up*.035f;
                quad[0]=p+new Vector3(-half,0,-half);quad[1]=p+new Vector3(-half,0,half);
                quad[2]=p+new Vector3(half,0,half);quad[3]=p+new Vector3(half,0,-half);
                Handles.DrawSolidRectangleWithOutline(quad,cell.full?new Color(1,0,0,.3f):new Color(1,.55f,0,.4f),Color.clear);
            }
            Handles.zTest=CompareFunction.Always;
            Handles.color=new Color(1,.2f,.2f,.6f);
            Handles.DrawWireCube(new Vector3(displayedCenter.x,.08f,displayedCenter.z),new Vector3(displayedRadius*2,.01f,displayedRadius*2));
            if(city.actor!=null)
            {
                Vector3 p=city.actor.position;float inset=city.shadowEdgeInset;
                foreach(var offset in new[]{Vector3.zero,Vector3.right*inset,Vector3.left*inset,Vector3.forward*inset,Vector3.back*inset})
                {
                    Vector3 test=p+offset;Handles.color=city.PointInShadow(test)?Color.red:Color.gray;
                    if(city.TryGround(test,out var hit))test=hit.point;
                    Handles.SphereHandleCap(0,test+Vector3.up*.08f,Quaternion.identity,.075f,EventType.Repaint);
                }
                Handles.Label(p+Vector3.up*2.5f,city.IsSupported(p)?"脚底阴影判定：通过":"脚底阴影判定：未通过");
            }
            Handles.BeginGUI();GUI.Label(new Rect(12,36,650,24),"阴影调试：红色=可隐藏；橙色=中心有阴影但边缘暴露"+(building?"　正在刷新（保留上一轮结果）…":""));Handles.EndGUI();
            Handles.color=color;Handles.zTest=depth;
        }
    }
}
