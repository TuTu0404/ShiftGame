using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunShift.Editor
{
    public static class ShadowSceneRegistration
    {
        public const string GroundLayer="SunShiftGround", ShadowLayer="SunShiftShadow";
        public static void EnsureLayers()
        {
            var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers=tags.FindProperty("layers");
            foreach(var name in new[]{GroundLayer,ShadowLayer,SunShiftPrototype.TreeShadowLayer})
            {
                if(LayerMask.NameToLayer(name)>=0)continue;
                bool assigned=false;
                for(int i=8;i<layers.arraySize;i++)if(string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue))
                {layers.GetArrayElementAtIndex(i).stringValue=name;assigned=true;break;}
                if(!assigned)throw new System.Exception("没有可用的用户 Layer");
                tags.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        public static void Configure(SunShiftPrototype city)
        {
            EnsureLayers();
            int ground=LayerMask.NameToLayer(GroundLayer),shadow=LayerMask.NameToLayer(ShadowLayer);
            var roots=city.gameObject.scene.GetRootGameObjects();
            var colliders=roots.Where(r=>r.name.StartsWith("02_CITY_BLOCKS") || r.name.StartsWith("01_STREETS"))
                .SelectMany(r=>r.GetComponentsInChildren<Collider>(true)).ToArray();
            var floors=colliders.Where(c=>c.name.Contains("Ground") || c.name.Contains("Plaza")).Distinct().ToArray();
            var casters=colliders.Where(c=>!floors.Contains(c) && c.TryGetComponent<Renderer>(out var r) && r.shadowCastingMode!=ShadowCastingMode.Off)
                .Distinct().ToArray();
            foreach(var c in floors){Undo.RecordObject(c.gameObject,"设置地面层");c.gameObject.layer=ground;PrefabUtility.RecordPrefabInstancePropertyModifications(c.gameObject);EditorUtility.SetDirty(c.gameObject);}
            foreach(var c in casters){Undo.RecordObject(c.gameObject,"设置遮光层");c.gameObject.layer=shadow;PrefabUtility.RecordPrefabInstancePropertyModifications(c.gameObject);EditorUtility.SetDirty(c.gameObject);}
            city.groundMask=1<<ground;city.shadowMask=(1<<shadow)|SunShiftPrototype.TreeShadowMask;EditorUtility.SetDirty(city);
            TreeShadeRegistration.ConfigureSceneTrees(city);
            EditorSceneManager.MarkSceneDirty(city.gameObject.scene);Physics.SyncTransforms();
            Debug.Log($"LAYERS: {city.gameObject.scene.name}, grounds={floors.Length}, casters={casters.Length}");
        }
        [MenuItem("Sun Shift/Debug/配置城市检测层")]
        public static void Repair()
        {
            if(EditorApplication.isPlaying)throw new System.Exception("请先停止运行");
            foreach(var city in Object.FindObjectsOfType<SunShiftPrototype>())Configure(city);
            EditorSceneManager.SaveOpenScenes();
        }
        [MenuItem("Sun Shift/Debug/迁移所有城市场景到检测层")]
        public static void MigrateAll()
        {
            if(EditorApplication.isPlaying)throw new System.Exception("请先停止运行");
            EditorSceneManager.SaveOpenScenes();
            foreach(var guid in AssetDatabase.FindAssets("t:Scene",new[]{"Assets/SunShift/Scenes"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);bool opened=!scene.isLoaded;
                if(opened)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                foreach(var root in scene.GetRootGameObjects())foreach(var city in root.GetComponentsInChildren<SunShiftPrototype>(true))Configure(city);
                EditorSceneManager.SaveScene(scene);if(opened)EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
