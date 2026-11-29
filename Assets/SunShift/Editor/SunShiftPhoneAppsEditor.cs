using UnityEditor;
using UnityEngine;

namespace SunShift.Editor
{
    [CustomEditor(typeof(SunShiftPhoneApps))]
    public sealed class SunShiftPhoneAppsEditor : UnityEditor.Editor
    {
        static readonly string[] PageNames = { "桌面", "订单", "地图", "商城" };
        static readonly SunShiftPhoneApp?[] Pages =
            { null, SunShiftPhoneApp.Food, SunShiftPhoneApp.Browser, SunShiftPhoneApp.Store };

        public override void OnInspectorGUI()
        {
            var apps = (SunShiftPhoneApps)target;
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.LabelField("Canvas 页面预览", EditorStyles.boldLabel);
                if (apps.HasAuthoredTicketHome && apps.HasAuthoredTicketPages)
                {
                    int current = System.Array.IndexOf(Pages, apps.TicketPagePreview);
                    int chosen = GUILayout.Toolbar(Mathf.Max(0, current), PageNames);
                    if (chosen != Mathf.Max(0, current))
                    {
                        Undo.RegisterFullObjectHierarchyUndo(apps.gameObject, "切换手机预览页");
                        apps.SetTicketPagePreview(Pages[chosen]);
                        EditorUtility.SetDirty(apps);
                        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(apps.gameObject.scene);
                        SceneView.RepaintAll();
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
