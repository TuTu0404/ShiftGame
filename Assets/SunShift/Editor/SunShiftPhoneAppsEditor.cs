using UnityEditor;
using UnityEngine;

namespace SunShift.Editor
{
    [CustomEditor(typeof(SunShiftPhoneApps))]
    public sealed class SunShiftPhoneAppsEditor : UnityEditor.Editor
    {
        static readonly string[] PageNames =
            { "桌面", "时钟", "设置", "天气", "绿信", "地图", "相机", "订单", "相册", "健身", "卫星电话", "商城" };

        public override void OnInspectorGUI()
        {
            var apps = (SunShiftPhoneApps)target;
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.LabelField("Canvas 页面预览", EditorStyles.boldLabel);
                if (apps.HasAuthoredTicketHome)
                {
                    var preview = apps.TicketPagePreview;
                    int current = preview.HasValue ? (int)preview.Value + 1 : 0;
                    int chosen = EditorGUILayout.Popup("应用", current, PageNames);
                    if (chosen != current)
                    {
                        preview = chosen == 0 ? (SunShiftPhoneApp?)null : (SunShiftPhoneApp)(chosen - 1);
                        if (preview.HasValue && apps.FindTicketPage(preview.Value) == null)
                            SunShiftPhonePagesBuilder.EnsurePages(apps);
                        SetPreview(apps, preview);
                    }
                    var page = preview.HasValue ? apps.FindTicketPage(preview.Value) : null;
                    if (page != null && page.TryGetComponent<SunShiftPhoneAppLayout>(out var layout) &&
                        layout.states != null && layout.states.Length > 1)
                    {
                        int state = System.Array.FindIndex(layout.states, s => s.root != null && s.root.gameObject.activeSelf);
                        int selected = EditorGUILayout.Popup("页面状态", Mathf.Max(0, state),
                            System.Array.ConvertAll(layout.states, s => s.label));
                        if (selected != state) SetPreview(apps, preview, layout.states[selected].key);
                    }
                }
                else if (GUILayout.Button("将手机界面保存到 Canvas"))
                {
                    Undo.RegisterFullObjectHierarchyUndo(apps.gameObject, "保存手机界面到 Canvas");
                    SunShiftPhoneUIBuilder.MaterializeTickets(apps);
                }
                EditorGUILayout.Space();
            }
            if (DrawDefaultInspector() && !Application.isPlaying && apps.HasAuthoredTicketHome)
            {
                apps.RefreshTicketHomePreview();
                if (apps.TicketPagePreview.HasValue)
                    apps.SetTicketPagePreview(apps.TicketPagePreview);
                SceneView.RepaintAll();
            }
            EditorGUILayout.HelpBox("应用名字直接修改手机图标下对应 TMP 组件的 Text Input。此组件负责配送与解锁逻辑。鼠标停在参数名称上可查看说明。", MessageType.Info);
            EditorGUILayout.HelpBox("每个订单拖入取餐 Box 和送达 Box。接单后显示取餐点，进入 Box 后切换送达点，送达后领取下一单。Box 建议使用独立物体，并勾选 Is Trigger。", MessageType.Info);
            using (new EditorGUI.DisabledScope(Application.isPlaying))
                if (GUILayout.Button("添加一组取餐 / 送达 Box"))
                    AddTask((SunShiftPhoneApps)target);
        }

        static void SetPreview(SunShiftPhoneApps apps, SunShiftPhoneApp? app, string state = null)
        {
            Undo.RegisterFullObjectHierarchyUndo(apps.gameObject, "切换手机预览页");
            apps.SetTicketStatePreview(app, state);
            EditorUtility.SetDirty(apps);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(apps.gameObject.scene);
            SceneView.RepaintAll();
        }

        public static void AddTask(SunShiftPhoneApps apps)
        {
            Undo.RecordObject(apps, "Add delivery boxes");
            var game = Object.FindObjectOfType<SunShiftPrototype>();
            var player = apps.deliveryPlayer != null ? apps.deliveryPlayer : game != null ? game.actor : null;
            Vector3 origin = player != null ? player.position : Vector3.zero;
            var pickup = CreateBox("取餐点 Box", origin + Vector3.right * 5);
            var destination = CreateBox("送达点 Box", origin + Vector3.forward * 10);
            var tasks = new System.Collections.Generic.List<SunShiftPhoneApps.DeliveryTask>(
                apps.deliveryTasks ?? new SunShiftPhoneApps.DeliveryTask[0]);
            tasks.Add(new SunShiftPhoneApps.DeliveryTask
            {
                saveId = System.Guid.NewGuid().ToString("N"),
                title = "配送订单 " + (tasks.Count + 1),
                pickup = pickup,
                destination = destination
            });
            apps.deliveryTasks = tasks.ToArray();
            apps.deliveryPlayer = player;
            EditorUtility.SetDirty(apps);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(apps.gameObject.scene);
            Selection.activeGameObject = pickup.gameObject;
        }

        static Transform CreateBox(string name, Vector3 position)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Undo.RegisterCreatedObjectUndo(box, "Add delivery boxes");
            box.name = name;
            box.transform.position = position;
            box.transform.localScale = new Vector3(3, 3, 3);
            box.GetComponent<BoxCollider>().isTrigger = true;
            return box.transform;
        }
    }
}
