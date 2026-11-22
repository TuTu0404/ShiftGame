using UnityEditor;

namespace SunShift.Editor
{
    [CustomEditor(typeof(SunAngleObjectShift))]
    public sealed class SunAngleObjectShiftEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            ChineseInspector.Script(serializedObject);
            ChineseInspector.Field(serializedObject, "directionalLight", "直射光", "读取光源 Inspector 中的本地 Rotation Y。");
            ChineseInspector.Field(serializedObject, "invertFadeCondition", "反转虚化判定", "勾选后改为在 -360°～-180° 范围内虚化，范围外恢复。");
            EditorGUILayout.HelpBox("默认在 Y 角度 -360°～-180°（等价于 0°～180°）内使用原材质，范围外虚化。反转开关可对调这两种状态。虚化时勾选自身及子物体 BoxCollider 的 Is Trigger，恢复时还原原值。", MessageType.Info);
            ChineseInspector.Field(serializedObject, "fadedOpacity", "虚化不透明度", "0 完全透明，1 完全不透明。");
            ChineseInspector.Field(serializedObject, "shiftedColor", "虚化颜色", "物体虚化时显示的颜色。");
            serializedObject.ApplyModifiedProperties();
        }
    }
}
