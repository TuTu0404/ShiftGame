using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunShift.Editor
{
    [CustomEditor(typeof(SunShiftVehicle))]
    public sealed class SunShiftVehicleEditor : UnityEditor.Editor
    {
        static readonly Color LaneColor = new Color(.14f, .81f, 1f);
        static readonly Color StopColor = new Color(1f, .70f, .17f);
        static readonly Vector3 DrawOffset = Vector3.up * .12f;
        readonly Vector3[] segmentPreview = new Vector3[25];
        int selectedPoint = -1;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            ChineseInspector.Script(serializedObject);
            ChineseInspector.Field(serializedObject, "driveClosedCircuit", "沿城市线路循环行驶", "按路点顺序平滑行驶，并从最后一个路点回到第一个。");
            if (!serializedObject.FindProperty("driveClosedCircuit").boolValue)
            {
                DrawPropertiesExcluding(serializedObject, "m_Script", "driveClosedCircuit", "startWaypointIndex",
                    "stopWaypointIndices", "stopDuration", "cornerHandleLength");
            }
            else
            {
                ChineseInspector.Field(serializedObject, "speed", "行驶速度（米/秒）", "车辆沿路线的速度。");
                ChineseInspector.Field(serializedObject, "cornerHandleLength", "弯道控制柄长度（米）", "调大后弯道更圆滑，设为 0 可得到直线路段。");
                ChineseInspector.Field(serializedObject, "startWaypointIndex", "起始路点编号", "首次行驶时从这个路点出发。路点编号从 0 开始。");
                ChineseInspector.Field(serializedObject, "stopWaypointIndices", "停靠路点编号", "填写沿途各站对应的路点编号，0 为首个路点。留空时全程不停站。");
                ChineseInspector.Field(serializedObject, "stopDuration", "停站时间（秒）", "每次到达停靠路点后等待的时长。");
                DrawRouteFields();
                ChineseInspector.Field(serializedObject, "wheels", "独立车轮（可选）", "仅在模型有独立车轮子物体时填写；轮子随行驶距离旋转。");
                if (serializedObject.FindProperty("wheels").arraySize > 0)
                    ChineseInspector.Field(serializedObject, "wheelRadius", "车轮半径（米）", "用于计算每行驶一米应转过的角度。");
            }
            if (serializedObject.ApplyModifiedProperties()) SceneView.RepaintAll();
        }

        void DrawRouteFields()
        {
            var points = serializedObject.FindProperty("route");
            points.isExpanded = EditorGUILayout.Foldout(points.isExpanded, "线路路点（世界坐标）", true);
            if (points.isExpanded)
            {
                using (new EditorGUI.IndentLevelScope())
                {
                    EditorGUI.BeginChangeCheck();
                    int count = EditorGUILayout.IntField("数量", points.arraySize);
                    if (EditorGUI.EndChangeCheck()) points.arraySize = Mathf.Max(0, count);
                    for (int i = 0; i < points.arraySize; i++)
                        EditorGUILayout.PropertyField(points.GetArrayElementAtIndex(i), new GUIContent("路点 " + i));
                }
            }
            EditorGUILayout.HelpBox("在 Scene 中点击路点，再拖动坐标轴调整位置。箭头表示行驶方向，金色路点是停靠站。", MessageType.Info);
            if (points.arraySize == 0 || !GUILayout.Button("查看整条路线")) return;
            var bounds = new Bounds(points.GetArrayElementAtIndex(0).vector3Value, Vector3.one);
            for (int i = 1; i < points.arraySize; i++) bounds.Encapsulate(points.GetArrayElementAtIndex(i).vector3Value);
            bounds.Expand(4f);
            var view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            view.Frame(bounds, false);
            view.Focus();
        }

        void OnSceneGUI()
        {
            var vehicle = (SunShiftVehicle)target;
            if (!vehicle.driveClosedCircuit || vehicle.route == null || vehicle.route.Length == 0) return;
            var depth = Handles.zTest;
            var color = Handles.color;
            try
            {
                Handles.zTest = CompareFunction.Always;
                Handles.color = LaneColor;
                if (vehicle.route.Length > 1 && Event.current.type == EventType.Repaint)
                {
                    for (int i = 0; i < vehicle.route.Length; i++) DrawSegment(vehicle, i);
                }

                for (int i = 0; i < vehicle.route.Length; i++)
                {
                    bool isStop = vehicle.IsStopWaypoint(i) && vehicle.stopDuration > 0f;
                    Handles.color = isStop ? StopColor : LaneColor;
                    Vector3 at = vehicle.route[i] + DrawOffset;
                    float size = HandleUtility.GetHandleSize(at) * .07f;
                    if (Handles.Button(at, Quaternion.identity, size, size * 1.4f, Handles.SphereHandleCap)) selectedPoint = i;
                    string name = i.ToString();
                    if (i == vehicle.startWaypointIndex) name += " 起点";
                    if (isStop) name += " 停靠";
                    Handles.Label(at + Vector3.up * size * 2f, name);
                }

                if (Application.isPlaying || selectedPoint < 0 || selectedPoint >= vehicle.route.Length) return;
                EditorGUI.BeginChangeCheck();
                Vector3 value = Handles.PositionHandle(vehicle.route[selectedPoint], Quaternion.identity);
                if (EditorGUI.EndChangeCheck())
                {
                    serializedObject.Update();
                    serializedObject.FindProperty("route").GetArrayElementAtIndex(selectedPoint).vector3Value = value;
                    serializedObject.ApplyModifiedProperties();
                }
            }
            finally
            {
                Handles.zTest = depth;
                Handles.color = color;
            }
        }

        void DrawSegment(SunShiftVehicle vehicle, int index)
        {
            for (int step = 0; step < segmentPreview.Length; step++)
                segmentPreview[step] = vehicle.CircuitPoint(index, (float)step / (segmentPreview.Length - 1)) + DrawOffset;
            Handles.DrawAAPolyLine(3f, segmentPreview);
            int mid = segmentPreview.Length / 2;
            Vector3 tip = segmentPreview[mid];
            Vector3 tangent = segmentPreview[mid + 1] - segmentPreview[mid - 1];
            float length = Mathf.Min(HandleUtility.GetHandleSize(tip) * .22f, tangent.magnitude);
            if (length < .001f) return;
            Vector3 basePoint = tip - tangent.normalized * length;
            Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized * length * .45f;
            Handles.DrawAAPolyLine(3f, basePoint + side, tip, basePoint - side);
        }
    }
}
