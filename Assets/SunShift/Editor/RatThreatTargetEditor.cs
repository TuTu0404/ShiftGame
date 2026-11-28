using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunShift.Editor
{
    [CustomEditor(typeof(RatThreatTarget))]
    public sealed class RatThreatTargetEditor : UnityEditor.Editor
    {
        const string ShowKey="SunShift.ShowRatThreatRanges";
        const string SightKey="SunShift.ShowSightLines";
        public static void SightToggle()
        {
            bool old=EditorPrefs.GetBool(SightKey,true);
            bool show=EditorGUILayout.Toggle("Scene 显示视线遮挡",old);
            if(show!=old){EditorPrefs.SetBool(SightKey,show);SceneView.RepaintAll();}
            EditorGUILayout.HelpBox("绿线表示无遮挡。红线停在第一个遮挡物，虚线延伸到老鼠。文字另列实际索敌状态。选中一个路人，可在圈外检查视线；淡绿地面点表示从该路人看过去无遮挡的采样位置。",MessageType.Info);
        }
        static readonly Color Detection=new Color(1f,.8f,.15f);
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            ChineseInspector.Script(serializedObject);
            ChineseInspector.Field(serializedObject,"city","城市控制器","用于判断阴影和下水道隐藏。拖入场景中的 00_GAMEPLAY，通常无需修改。");
            ChineseInspector.Field(serializedObject,"detectionRadius","索敌半径（米）","老鼠暴露时，这个三维距离内的路人能发现它；当前追击也使用此范围，超出后进入返回流程。");
            ChineseInspector.Field(serializedObject,"scanInterval","索敌检查间隔（秒）","0.1 表示每秒检查 10 次；越小发现越及时。回阴影时脱战不等待这个间隔。");
            ChineseInspector.Field(serializedObject,"requireLineOfSight","需要无遮挡视线","勾选后使用遮挡 Layer 检查路人到老鼠之间的视线；被挡住会失去目标。关闭后不进行视线遮挡判断，仍检查距离和隐藏状态。");
            ChineseInspector.Field(serializedObject,"hitFlashDuration","受击闪红时长（秒）","攻击命中后，老鼠模型闪红的持续时间；0 表示关闭闪红。");
            ChineseInspector.Field(serializedObject,"onAttacked","被攻击时触发","每次有效命中触发一次。可在这里连接音效、外卖损坏等功能；暂时留空也可以。");
            using(new EditorGUI.DisabledScope(true))
                ChineseInspector.Field(serializedObject,"hitsReceived","累计受击次数（只读）","当前运行中实际命中的次数，用于观察测试结果，不是血量。");
            serializedObject.ApplyModifiedProperties();
            bool old=EditorPrefs.GetBool(ShowKey,true);
            bool show=EditorGUILayout.Toggle("Scene 显示仇恨范围",old);
            if(show!=old){EditorPrefs.SetBool(ShowKey,show);SceneView.RepaintAll();}
            EditorGUILayout.HelpBox("黄色圆圈表示同高度索敌范围，实际使用三维距离。阴影内不索敌并脱战；超出范围或视线受阻也会丢失目标。",MessageType.Info);
            SightToggle();
            if(GUILayout.Button("查看仇恨范围")) Frame((RatThreatTarget)target);
            if(GUILayout.Button("显示阴影判定区域（红色）")) ShadowAreaDebug.Open();
        }
        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected | GizmoType.InSelectionHierarchy)]
        static void DrawRanges(RatThreatTarget rat,GizmoType type)
        {
            if(!IsSceneCamera() || !EditorPrefs.GetBool(ShowKey,true))return;
            Color old=Handles.color;var depth=Handles.zTest;
            Handles.zTest=CompareFunction.Always;
            Vector3 p=rat.transform.position+Vector3.up*.12f;
            float inner=Mathf.Max(0,rat.detectionRadius);
            Handles.color=new Color(Detection.r,Detection.g,Detection.b,.035f);
            Handles.DrawSolidDisc(p,Vector3.up,inner);
            Ring(p,inner,Detection,"索敌 "+inner.ToString("0.#")+" m",Vector3.right);
            string state=rat.city==null?"未配置城市引用":rat.city.movementLocked?"下水道隐藏 · 已脱战":rat.IsHidden?"阴影隐藏 · 已脱战":"亮处暴露 · 范围内可索敌";
            if(!rat.isActiveAndEnabled)state="仇恨检测已禁用";
            var label=new GUIStyle(EditorStyles.boldLabel);
            label.normal.textColor=rat.IsHidden?new Color(.35f,1f,.6f):Detection;
            Handles.Label(p+Vector3.up*1.8f,"老鼠 · "+state,label);
            Handles.color=old;Handles.zTest=depth;
        }
        static void Ring(Vector3 p,float radius,Color color,string text,Vector3 side)
        {
            Handles.color=color;Handles.DrawWireDisc(p,Vector3.up,radius);
            var label=new GUIStyle(EditorStyles.boldLabel);label.normal.textColor=color;
            Handles.Label(p+side*radius+Vector3.up*.25f,text,label);
        }
        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected | GizmoType.InSelectionHierarchy)]
        static void DrawSight(RatThreatTarget rat,GizmoType type)
        {
            if(!IsSceneCamera() || !EditorPrefs.GetBool(SightKey,true)) return;
            Color old=Handles.color;var depth=Handles.zTest;
            Handles.zTest=CompareFunction.Always;
            try
            {
                var style=new GUIStyle(EditorStyles.boldLabel);
                var selected = Selection.activeTransform != null
                    ? Selection.activeTransform.GetComponentInParent<PedestrianController>() : null;
                foreach(var person in Object.FindObjectsOfType<PedestrianController>())
                {
                    if(person.gameObject.scene!=rat.gameObject.scene) continue;
                    float distance=Vector3.Distance(person.transform.position,rat.transform.position);
                    if(distance>rat.detectionRadius && person!=selected) continue;
                    if(person==selected) PedestrianSightSamples.Draw(person,rat);
                    bool checkSight,blocked;
                    var state=InspectSight(rat,person,out checkSight,out blocked,out var hit);
                    Vector3 from=RatThreatTarget.SightOrigin(person.transform.position),to=rat.SightTarget;
                    Color color=!checkSight ? Color.gray : blocked ? new Color(1f,.3f,.18f) : new Color(.35f,1f,.55f);
                    Handles.color=color;
                    Handles.SphereHandleCap(0,from,Quaternion.identity,.14f,EventType.Repaint);
                    if(blocked)
                    {
                        Handles.DrawAAPolyLine(3,from,hit.point);
                        Handles.SphereHandleCap(0,hit.point,Quaternion.identity,.24f,EventType.Repaint);
                        style.normal.textColor=color;
                        Handles.Label(hit.point+Vector3.up*.22f,"遮挡 · "+hit.collider.name,style);
                        Handles.DrawDottedLine(hit.point,to,5);
                    }
                    else if(checkSight) Handles.DrawAAPolyLine(3,from,to);
                    else Handles.DrawDottedLine(from,to,5);
                    string sight=checkSight ? (blocked?"视线被挡":"视线无遮挡")
                        : rat.requireLineOfSight ? "未检查视线" : "视线检测已关闭";
                    style.normal.textColor=color;
                    Handles.Label(from+Vector3.up*.7f,sight+" · "+SightStatus(state,person.Target==rat)
                        +" · "+distance.ToString("0.0")+" m",style);
                }
            }
            finally { Handles.color=old;Handles.zTest=depth; }
        }
        // Gameplay skips the ray when already hidden or outside the radius. In
        // those two cases the Scene view also answers the separate geometry question.
        internal static RatThreatTarget.Visibility InspectSight(RatThreatTarget rat,PedestrianController person,
            out bool checkSight,out bool blocked,out RaycastHit hit)
        {
            var state=rat.GetVisibility(person.transform.position,rat.detectionRadius,out hit);
            if(!person.isActiveAndEnabled) state=RatThreatTarget.Visibility.Disabled;
            checkSight=rat.requireLineOfSight && state!=RatThreatTarget.Visibility.Disabled
                && state!=RatThreatTarget.Visibility.MissingCity;
            blocked=state==RatThreatTarget.Visibility.Occluded;
            if(checkSight && (state==RatThreatTarget.Visibility.Hidden || state==RatThreatTarget.Visibility.OutOfRange))
                blocked=rat.city.HasSightObstacle(RatThreatTarget.SightOrigin(person.transform.position),rat.SightTarget,out hit);
            return state;
        }
        static string SightStatus(RatThreatTarget.Visibility state,bool chasing)
        {
            switch(state)
            {
                case RatThreatTarget.Visibility.Visible: return chasing?"追击中":"可索敌";
                case RatThreatTarget.Visibility.Occluded: return "不可索敌";
                case RatThreatTarget.Visibility.Hidden: return "已隐藏，不索敌";
                case RatThreatTarget.Visibility.OutOfRange: return "超出索敌半径";
                case RatThreatTarget.Visibility.MissingCity: return "未配置城市";
                default: return "索敌已禁用";
            }
        }
        static bool IsSceneCamera() => Camera.current!=null && Camera.current.cameraType==CameraType.SceneView;

        internal static void Frame(RatThreatTarget rat,PedestrianController person=null)
        {
            EditorPrefs.SetBool(ShowKey,true);
            EditorPrefs.SetBool(SightKey,true);
            var view=SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            view.drawGizmos=true;
            var bounds=new Bounds(rat.transform.position,Vector3.one*(Mathf.Max(0,rat.detectionRadius)*2+3));
            if(person!=null)bounds.Encapsulate(new Bounds(person.transform.position,bounds.size));
            view.Frame(bounds,false);
            view.Focus();view.Repaint();
        }
        [MenuItem("Sun Shift/Pedestrians/Show Rat Threat Ranges")]
        static void Show()
        {
            var rat=Object.FindObjectOfType<RatThreatTarget>();
            if(rat!=null)Frame(rat);
        }
    }
}
