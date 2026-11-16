using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace SunShift.Editor
{
    public static class PedestrianPrefabMigration
    {
        [MenuItem("Sun Shift/Pedestrians/Consolidate Shared Prefab")]
        public static void Consolidate()
        {
            if(EditorApplication.isPlaying)throw new Exception("Stop Play first.");
            const string shared="Assets/SunShift/Prefabs/Pedestrian.prefab";
            var people=Object.FindObjectsOfType<PedestrianController>(true);
            // Capture effective values, including inherited per-prefab values that would otherwise be lost.
            var snapshots=people.Select(p=>new { person=p,json=JsonUtility.ToJson(p),position=p.transform.localPosition,rotation=p.transform.localRotation,scale=p.transform.localScale,name=p.name,visual=p.visual }).ToArray();
            if(!File.Exists(shared))
            {
                string error=AssetDatabase.MoveAsset("Assets/SunShift/Prefabs/Pedestrian_1.prefab",shared);
                if(!string.IsNullOrEmpty(error))throw new Exception(error);
            }
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(shared);
            foreach(var snapshot in snapshots)
            {
                var go=snapshot.person.gameObject;
                if(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go)!=shared)
                    PrefabUtility.ReplacePrefabAssetOfPrefabInstance(go,prefab,new PrefabReplacingSettings {
                        objectMatchMode=ObjectMatchMode.ByHierarchy,
                        prefabOverridesOptions=PrefabOverridesOptions.KeepAllPossibleOverrides,
                        changeRootNameToAssetName=false
                    },InteractionMode.AutomatedAction);
                var person=go.GetComponent<PedestrianController>();
                JsonUtility.FromJsonOverwrite(snapshot.json,person);
                go.name=snapshot.name;go.transform.localPosition=snapshot.position;go.transform.localRotation=snapshot.rotation;go.transform.localScale=snapshot.scale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(person);
                PrefabUtility.RecordPrefabInstancePropertyModifications(go);
                PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
                if(JsonUtility.ToJson(person)!=snapshot.json || person.visual!=snapshot.visual || person.visual==null || !person.visual.IsChildOf(go.transform))
                    throw new Exception("Instance configuration mismatch: "+go.name);
                if(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go)!=shared)throw new Exception("Wrong prefab source: "+go.name);
            }
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();
            string[] old=Enumerable.Range(2,3).Select(i=>"Assets/SunShift/Prefabs/Pedestrian_"+i+".prefab").Where(File.Exists).ToArray();
            // Refuse deletion if another saved asset still depends on an old prefab.
            foreach(string asset in AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/") && !AssetDatabase.IsValidFolder(p) && !old.Contains(p)))
                if(AssetDatabase.GetDependencies(asset,false).Any(old.Contains))throw new Exception("Old prefab still used by "+asset);
            foreach(string path in old)if(!AssetDatabase.DeleteAsset(path))throw new Exception("Could not remove "+path);
            Directory.CreateDirectory("Artifacts");
            File.WriteAllText("Artifacts/Shared-prefab-verification.txt","PASS: "+snapshots.Length+" scene instances share Pedestrian.prefab; all serialized controller values, visual references and transforms preserved; obsolete prefab dependencies checked before removal.\n"+string.Join("\n",snapshots.Select(s=>s.name+": "+s.json)));
            Debug.Log("SHARED PREFAB PASS: "+snapshots.Length+" instances, identical effective configurations preserved.");
        }
    }
}
