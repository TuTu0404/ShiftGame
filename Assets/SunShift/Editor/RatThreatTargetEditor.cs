using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunShift.Editor
{
    [CustomEditor(typeof(RatThreatTarget))]
    public sealed class RatThreatTargetEditor : UnityEditor.Editor
    {
        const string ShowKey="SunShift.ShowRatThreatRanges";
        static readonly Color Detection=new Color(1f,.8f,.15f);
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            ChineseInspector.Script(serializedObject);
            ChineseInspector.Field(serializedObject,"city","城市控制器","用于判断阴影和下水道隐藏。拖入场景中的 00_GAMEPLAY，通常无需修改。");
            ChineseInspector.Field(serializedObject,"detectionRadius","索敌半径（米）","老鼠暴露时，这个三维距离内的路人能发现它；发现后不会因为跑远而脱战。");
            ChineseInspector.Field(serializedObject,"scanInterval","索敌检查间隔（秒）","0.1 表示每秒检查 10 次；越小发现越及时。回阴影时脱战不等待这个间隔。");
            ChineseInspector.Field(serializedObject,"requireLineOfSight","需要无遮挡视线","勾选后，实体建筑能阻止路人发现老鼠和隔墙攻击；遮挡本身不会清除已有仇恨。");
            ChineseInspector.Field(serializedObject,"hitFlashDuration","受击闪红时长（秒）","攻击命中后，老鼠模型闪红的持续时间；0 表示关闭闪红。");
            ChineseInspector.Field(serializedObject,"onAttacked","被攻击时触发","每次有效命中触发一次。可在这里连接音效、外卖损坏等功能；暂时留空也可以。");
            using(new EditorGUI.DisabledScope(true))
                ChineseInspector.Field(serializedObject,"hitsReceived","累计受击次数（只读）","当前运行中实际命中的次数，用于观察测试结果，不是血量。");
            serializedObject.ApplyModifiedProperties();
            bool old=EditorPrefs.GetBool(ShowKey,true);
            bool show=EditorGUILayout.Toggle("Scene 显示仇恨范围",old);
            if(show!=old){EditorPrefs.SetBool(ShowKey,show);SceneView.RepaintAll();}
            EditorGUILayout.HelpBox("黄色：亮处索敌范围。发现后持续追击，不因距离放弃。阴影内不索敌并立即脱战；建筑仍会遮挡视线。圆圈表示同高度范围，实际判断使用三维距离。",MessageType.Info);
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
