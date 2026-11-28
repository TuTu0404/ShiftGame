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
            bool show=EditorGUILayout.Toggle("Scene 显示视线检测",old);
            if(show!=old){EditorPrefs.SetBool(SightKey,show);SceneView.RepaintAll();}
            EditorGUILayout.HelpBox("当前是 360° 距离＋遮挡检测，没有朝向扇形。绿线：可发现；红线＋交点：建筑遮挡；青色虚线：老鼠隐藏；灰色虚线：超出范围或禁用。默认显示范围内路人，选中路人可查看范围外的检测线。",MessageType.Info);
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
            if(!EditorPrefs.GetBool(ShowKey,true))return;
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
            if(!EditorPrefs.GetBool(SightKey,true)) return;
            Color old=Handles.color;var depth=Handles.zTest;
            Handles.zTest=CompareFunction.Always;
            try
            {
                foreach(var person in Object.FindObjectsOfType<PedestrianController>())
                {
                    bool selected=Selection.Contains(person.gameObject) ||
                        (Selection.activeTransform!=null && Selection.activeTransform.IsChildOf(person.transform));
                    float distance=Vector3.Distance(person.transform.position,rat.transform.position);
                    if(distance>rat.detectionRadius && !selected) continue;
                    var state=rat.GetVisibility(person.transform.position,rat.detectionRadius,out var hit);
                    if(!person.isActiveAndEnabled) state=RatThreatTarget.Visibility.Disabled;
                    Vector3 from=RatThreatTarget.SightOrigin(person.transform.position),to=rat.SightTarget;
                    string text;
                    switch(state)
                    {
                        case RatThreatTarget.Visibility.Visible: Handles.color=Color.green;text=rat.requireLineOfSight?"可发现":"可发现（遮挡检测关闭）";break;
                        case RatThreatTarget.Visibility.Occluded: Handles.color=new Color(1,.25f,.2f);text="视线被挡 · "+hit.collider.name;break;
                        case RatThreatTarget.Visibility.Hidden: Handles.color=Color.cyan;text="老鼠隐藏";break;
                        case RatThreatTarget.Visibility.OutOfRange: Handles.color=Color.gray;text="超出索敌范围";break;
                        case RatThreatTarget.Visibility.MissingCity: Handles.color=Color.gray;text="未配置城市";break;
                        default: Handles.color=Color.gray;text="检测已禁用";break;
                    }
                    Handles.SphereHandleCap(0,from,Quaternion.identity,.14f,EventType.Repaint);
                    if(state==RatThreatTarget.Visibility.Occluded)
                    {
                        Handles.DrawAAPolyLine(3,from,hit.point);
                        Handles.DrawWireDisc(hit.point,hit.normal,.16f);
                        Handles.DrawLine(hit.point,hit.point+hit.normal*.4f);
                        Handles.DrawDottedLine(hit.point,to,5);
                    }
                    else if(state==RatThreatTarget.Visibility.Visible) Handles.DrawAAPolyLine(3,from,to);
                    else Handles.DrawDottedLine(from,to,5);
                    var style=new GUIStyle(EditorStyles.boldLabel);style.normal.textColor=Handles.color;
                    Handles.Label(from+Vector3.up*.7f,text+" · "+distance.ToString("0.0")+"m",style);
                }
            }
            finally { Handles.color=old;Handles.zTest=depth; }
        }
        static void Frame(RatThreatTarget rat)
        {
            EditorPrefs.SetBool(ShowKey,true);
            var view=SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            view.drawGizmos=true;
            view.Frame(new Bounds(rat.transform.position,Vector3.one*(Mathf.Max(0,rat.detectionRadius)*2+3)),false);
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
