using UnityEditor;
using UnityEngine;

namespace SunShift.Editor
{
    // Display labels only: serialized field names and all existing prefab overrides stay intact.
    internal static class ChineseInspector
    {
        public static void Script(SerializedObject obj)
        {
            using(new EditorGUI.DisabledScope(true)) Field(obj,"m_Script","脚本","当前组件使用的脚本文件。");
        }
        public static void Section(string title)
        { EditorGUILayout.Space();EditorGUILayout.LabelField(title,EditorStyles.boldLabel); }
        public static void Field(SerializedObject obj,string name,string label,string tooltip)
        { EditorGUILayout.PropertyField(obj.FindProperty(name),new GUIContent(label,tooltip),true); }
        public static void VectorArray(SerializedObject obj,string name,string label,string tooltip,string item)
        {
            var property=obj.FindProperty(name);
            property.isExpanded=EditorGUILayout.Foldout(property.isExpanded,new GUIContent(label,tooltip),true);
            if(!property.isExpanded)return;
            EditorGUI.indentLevel++;
            EditorGUILayout.HelpBox(tooltip,MessageType.None);
            EditorGUI.BeginChangeCheck();
            int count=EditorGUILayout.IntField("数量",property.arraySize);
            if(EditorGUI.EndChangeCheck())property.arraySize=Mathf.Clamp(count,0,1024);
            for(int i=0;i<property.arraySize;i++)
                EditorGUILayout.PropertyField(property.GetArrayElementAtIndex(i),new GUIContent(item+" "+(i+1),tooltip));
            EditorGUI.indentLevel--;
        }
        public static string State(PedestrianController.Behaviour state)
        {
            switch(state)
            {
                case PedestrianController.Behaviour.Patrol:return "曲线巡逻";
                case PedestrianController.Behaviour.Chase:return "追击老鼠";
                case PedestrianController.Behaviour.Attack:return "准备攻击";
                case PedestrianController.Behaviour.Return:return "返回路径点";
                case PedestrianController.Behaviour.Alert:return "发现玩家，等待追击";
                case PedestrianController.Behaviour.Search:return "丢失玩家，等待返回";
                case PedestrianController.Behaviour.Idle:return "静止";
                default:return "未知";
            }
        }
    }
}
