using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace SunShift.Editor
{
    [CustomEditor(typeof(PedestrianController))]
    public sealed class PedestrianControllerEditor : UnityEditor.Editor
    {
        const string ShowKey="SunShift.ShowPatrolRoutes";
        static bool ShowRoutes => EditorPrefs.GetBool(ShowKey,true);
        static Vector3 Point(PedestrianController person,int i) => Application.isPlaying
            ? person.Waypoint(i) : person.transform.position+person.transform.rotation*person.patrolPoints[i];

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            ChineseInspector.Script(serializedObject);
            ChineseInspector.VectorArray(serializedObject,"patrolPoints","巡逻路径点（米）","相对于路人出生时的位置和朝向。X 为左右，Y 为上下，Z 为前后；可在场景视图中拖动。","路径点");
            ChineseInspector.Field(serializedObject,"loopRoute","首尾循环","勾选后从最后一点沿闭合曲线回到第一点；不勾选则沿原曲线往返。");
            ChineseInspector.VectorArray(serializedObject,"curveTangents","曲线控制柄（米）","每个路径点的出切线偏移，入切线为镜像。数量需与路径点一致；留空或数量不一致时使用自动切线。","控制柄");
            ChineseInspector.Section("移动与停留");
            ChineseInspector.Field(serializedObject,"walkSpeed","巡逻／返回速度（米/秒）","沿贝塞尔曲线巡逻以及脱战返回路径点时的速度；0 为不移动。");
            ChineseInspector.Field(serializedObject,"chaseSpeed","追击速度（米/秒）","发现老鼠后通过导航追击的移动速度。");
            ChineseInspector.Field(serializedObject,"patrolTurnSpeed","巡逻转身速度（度/秒）","巡逻时模型朝向变化的最大速度；越大转身越快，不改变曲线形状。");
            ChineseInspector.Field(serializedObject,"waypointWait","到点停留时间（秒）","到达每个路径点后的停留时间；设为 0 可连续巡逻。");
            ChineseInspector.Field(serializedObject,"arrivalDistance","返回到达距离（米）","返回目标附近多少米视为到达，默认 0.25 米。返回会跳过导航无法到达的路径点；全部不可达时尝试回到出生位置。过大会导致接回曲线时位置跳变。");
            ChineseInspector.Field(serializedObject,"repathInterval","追击／返回寻路间隔（秒）","追击时更新目标、返回路径失效时重试的间隔。返回路径有效时持续沿原路径行走。不影响曲线巡逻。");
            ChineseInspector.Section("索敌缓冲");
            ChineseInspector.Field(serializedObject,"returnDelay","脱战后等待（秒）","玩家进入阴影后原地等待，再以巡逻速度返回最近的可达路径点；没有可达路线时返回出生位置。");
            ChineseInspector.Section("头顶提示");
            ChineseInspector.Field(serializedObject,"discoveryClip","发现玩家音效","每个敌人播放后冷却30分钟（真实时间，暂停也计时），冷却结束后下次发现玩家可再次播放。重新进入场景会重置冷却。拖入 AudioClip 可替换，留空不播放。");
            ChineseInspector.Field(serializedObject,"discoveryVolume","发现音效音量","0 为静音，1 为原始音量。");
            ChineseInspector.Field(serializedObject,"noticeSize","符号大小","头顶感叹号和问号的字体大小。");
            ChineseInspector.Field(serializedObject,"noticeDuration","提示持续时间（秒）","发现玩家显示感叹号，丢失目标显示问号；再次切换时重新计时，0 为关闭。");
            ChineseInspector.Field(serializedObject,"noticeHeight","头顶间距（米）","提示相对角色模型顶部的高度。");
            ChineseInspector.Section("模型与运行状态");
            ChineseInspector.Field(serializedObject,"animator","角色 Animator","绑定模型上的 Animator；留空时自动查找子物体。");
            ChineseInspector.Field(serializedObject,"idleThreshold","静止速度阈值","非追击状态低于此速度时播放 Idle。");
            ChineseInspector.Field(serializedObject,"visual","路人模型","角色模型子物体。抓捕由碰撞接触触发，不使用攻击前摇或攻击距离。");
            serializedObject.ApplyModifiedProperties();
            var person=(PedestrianController)target;
            using(new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.TextField("当前行为（只读）",Application.isPlaying?ChineseInspector.State(person.State):"未运行");
                EditorGUILayout.Toggle(new GUIContent("曲线受阻（只读）","运行时曲线离开可走区域或被建筑阻挡，路人会停止。请调整路径或控制柄。"),person.CurveBlocked);
            }
            EditorGUILayout.HelpBox("参数只修改当前场景中的路人实例。路径与速度不同仍共用同一个预制体，无需另建预制体。鼠标悬停在字段名称上可查看详细说明。",MessageType.Info);
            EditorGUILayout.Space();
            bool show=EditorGUILayout.Toggle("显示所有巡逻路线",ShowRoutes);
            if(show!=ShowRoutes) { EditorPrefs.SetBool(ShowKey,show); SceneView.RepaintAll(); }
            RatThreatTargetEditor.SightToggle();
            if(GUILayout.Button("查看该路人与老鼠的视线"))
            {
                var rats=Object.FindObjectsOfType<RatThreatTarget>();
                var rat=System.Array.Find(rats,r=>r.gameObject.scene==person.gameObject.scene);
                if(rat!=null) RatThreatTargetEditor.Frame(rat,person);
            }
            EditorGUILayout.HelpBox("巡逻沿贝塞尔曲线匀速移动。选中后拖动圆形路径点或方形控制柄；两个控制柄镜像联动，保持切线平滑。红色路段表示地面或建筑冲突。黄色虚线为追击/返回的 NavMesh 路径。",MessageType.Info);
            if(GUILayout.Button("查看当前巡逻路线")) Frame((PedestrianController)target);
        }

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected | GizmoType.InSelectionHierarchy | GizmoType.Pickable)]
        static void DrawRoute(PedestrianController person,GizmoType type)
        {
            if(!ShowRoutes || person.patrolPoints==null || person.patrolPoints.Length==0) return;
            Color previous=Handles.color; var depth=Handles.zTest;
            Handles.zTest=CompareFunction.Always;
            float hue=Mathf.Repeat(person.GetInstanceID()*.618034f,1);
            Color color=Color.HSVToRGB(hue,.65f,1);
            Handles.color=color;
            Vector3 lift=Vector3.up*.12f;
            var label=new GUIStyle(EditorStyles.boldLabel); label.normal.textColor=color;
            for(int i=0;i<person.patrolPoints.Length;i++)
            {
                Vector3 p=Point(person,i)+lift;
                Handles.DrawWireDisc(p,Vector3.up,.22f);
                Handles.Label(p+Vector3.up*.3f,(i+1).ToString(),label);
                if(i>0) Curve(person,i-1,i,color);
            }
            if(person.loopRoute && person.patrolPoints.Length>1)
                Curve(person,person.patrolPoints.Length-1,0,color);
            Handles.Label(Point(person,0)+Vector3.up*.9f,person.name+" · "+(person.loopRoute?"循环":"往返"),label);
            if(Application.isPlaying)
            {
                var agent=person.GetComponent<NavMeshAgent>();
                Handles.color=Color.yellow;
                if(agent!=null && agent.enabled && agent.isOnNavMesh && agent.hasPath)
                {
                    var corners=agent.path.corners;
                    for(int i=1;i<corners.Length;i++) Handles.DrawDottedLine(corners[i-1]+lift,corners[i]+lift,4);
                }
                if(person.State==PedestrianController.Behaviour.Patrol || person.State==PedestrianController.Behaviour.Return)
                    Handles.DrawWireDisc(Point(person,Mathf.Clamp(person.WaypointIndex,0,person.patrolPoints.Length-1))+lift,Vector3.up,.4f);
                Handles.Label(person.transform.position+Vector3.up*2.2f,ChineseInspector.State(person.State));
            }
            Handles.color=previous; Handles.zTest=depth;
        }
        static void Curve(PedestrianController person,int from,int to,Color color)
        {
            var city=Object.FindObjectOfType<SunShiftPrototype>();
            Vector3 previous=person.CurvePoint(from,to,0);
            float polygon=Vector3.Distance(person.Waypoint(from),person.Waypoint(to))+person.Tangent(from).magnitude+person.Tangent(to).magnitude;
            int samples=Mathf.Clamp(Mathf.CeilToInt(polygon/.12f),32,512);
            for(int i=1;i<=samples;i++)
            {
                Vector3 p=person.CurvePoint(from,to,(float)i/samples);
                bool blocked=Blocked(city,p) || Blocked(city,(p+previous)*.5f);
                Handles.color=blocked?Color.red:color;
                Handles.DrawAAPolyLine(3,previous+Vector3.up*.12f,p+Vector3.up*.12f);
                previous=p;
            }
            Handles.color=color;
            Arrow(person.CurvePoint(from,to,.65f)+Vector3.up*.12f,(person.CurvePoint(from,to,.67f)-person.CurvePoint(from,to,.63f)).normalized*3);
            if(!person.loopRoute) Arrow(person.CurvePoint(from,to,.35f)+Vector3.up*.12f,(person.CurvePoint(from,to,.33f)-person.CurvePoint(from,to,.37f)).normalized*3);
        }
        static bool Blocked(SunShiftPrototype city,Vector3 p)
        {
            if(city==null)return false;
            if(!city.TryGround(p,out _))return true;
            Vector3 body=p+Vector3.up*.9f;
            return city.HasSolidObstacle(body,.3f);
        }
        static void Arrow(Vector3 tip,Vector3 direction)
        {
            float size=Mathf.Min(.45f,direction.magnitude*.15f);
            Vector3 back=direction.normalized*size;
            Vector3 side=Vector3.Cross(Vector3.up,direction.normalized)*size*.55f;
            Handles.DrawAAPolyLine(3,tip-back+side,tip,tip-back-side);
        }
        void OnSceneGUI()
        {
            if(Application.isPlaying || !ShowRoutes) return;
            var person=(PedestrianController)target;
            serializedObject.Update();
            var points=serializedObject.FindProperty("patrolPoints");
            var tangents=serializedObject.FindProperty("curveTangents");
            for(int i=0;i<points.arraySize;i++)
            {
                Vector3 current=Point(person,i);
                EditorGUI.BeginChangeCheck();
                Vector3 moved=Handles.PositionHandle(current,person.transform.rotation);
                if(EditorGUI.EndChangeCheck())
                {
                    points.GetArrayElementAtIndex(i).vector3Value=Quaternion.Inverse(person.transform.rotation)*(moved-person.transform.position);
                    serializedObject.ApplyModifiedProperties();SceneView.RepaintAll();
                }
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Vector3 handle=current+person.transform.rotation*person.Tangent(i)*sign;
                    Handles.color=Color.cyan;Handles.DrawDottedLine(current,handle,4);
                    EditorGUI.BeginChangeCheck();
                    Vector3 edited=Handles.FreeMoveHandle(handle,HandleUtility.GetHandleSize(handle)*.075f,Vector3.zero,Handles.RectangleHandleCap);
                    if(EditorGUI.EndChangeCheck())
                    {
                        if(tangents.arraySize!=points.arraySize)
                        {
                            var defaults=new Vector3[points.arraySize];for(int j=0;j<defaults.Length;j++)defaults[j]=person.Tangent(j);
                            tangents.arraySize=points.arraySize;for(int j=0;j<defaults.Length;j++)tangents.GetArrayElementAtIndex(j).vector3Value=defaults[j];
                        }
                        tangents.GetArrayElementAtIndex(i).vector3Value=Quaternion.Inverse(person.transform.rotation)*(edited-current)*sign;
                        serializedObject.ApplyModifiedProperties();SceneView.RepaintAll();
                    }
                }
            }
        }
        static void Frame(PedestrianController person)
        {
            EditorPrefs.SetBool(ShowKey,true);
            var view=SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            view.drawGizmos=true;
            Bounds bounds=new Bounds(person.transform.position,Vector3.one*4);
            if(person.patrolPoints!=null) for(int i=0;i<person.patrolPoints.Length;i++) bounds.Encapsulate(Point(person,i));
            bounds.Expand(3); view.Frame(bounds,false); view.Focus(); view.Repaint();
        }
        [MenuItem("Sun Shift/Pedestrians/Show Patrol Routes")]
        static void ShowAll()
        {
            EditorPrefs.SetBool(ShowKey,true);
            var people=Object.FindObjectsOfType<PedestrianController>();
            if(people.Length==0) return;
            var view=SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            view.drawGizmos=true;
            Bounds bounds=new Bounds(people[0].transform.position,Vector3.one*4);
            foreach(var person in people)
                if(person.patrolPoints!=null) for(int i=0;i<person.patrolPoints.Length;i++) bounds.Encapsulate(Point(person,i));
            bounds.Expand(4); view.Frame(bounds,false); view.Focus(); view.Repaint();
        }
    }
}
