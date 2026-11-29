using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SunShift.Editor
{
    public static class PedestrianSetup
    {
        [MenuItem("Sun Shift/Pedestrians/Install Test Pedestrians")]
        public static void Install()
        {
            if(EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first.");
            var game=Object.FindObjectOfType<SunShiftPrototype>();
            if(game==null || game.actor==null) throw new InvalidOperationException("Open a city scene first.");
            Directory.CreateDirectory("Backups");
            EditorSceneManager.SaveScene(game.gameObject.scene);
            string backup="Backups/"+game.gameObject.scene.name+"-before-pedestrians-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity";
            File.Copy(game.gameObject.scene.path,backup);
            var rat=game.actor.GetComponent<RatThreatTarget>();
            if(rat==null) rat=Undo.AddComponent<RatThreatTarget>(game.actor.gameObject);
            rat.city=game; EditorUtility.SetDirty(rat);
            Bake();
            if(GameObject.Find("08_PEDESTRIANS")!=null) { EditorSceneManager.SaveScene(game.gameObject.scene); return; }
            var root=new GameObject("08_PEDESTRIANS"); Undo.RegisterCreatedObjectUndo(root,"Install pedestrians");
            Directory.CreateDirectory("Assets/SunShift/Prefabs");
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/SunShift/Materials/Pedestrian Grey.mat");
            if(material==null)
            {
                material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/SunShift/Materials/City White Massing.mat"));
                material.SetColor("_BaseColor",new Color(.43f,.43f,.43f));
                AssetDatabase.CreateAsset(material,"Assets/SunShift/Materials/Pedestrian Grey.mat");
            }
            var nav=Object.FindObjectOfType<PedestrianNavigation>();
            var instance=NavMesh.AddNavMeshData(nav.data);
            try
            {
                string path="Assets/SunShift/Prefabs/Pedestrian.prefab";
                if(AssetDatabase.LoadAssetAtPath<GameObject>(path)==null)
                {
                    var template=new GameObject("Pedestrian");
                    var agent=template.AddComponent<NavMeshAgent>(); agent.radius=.3f; agent.height=1.8f; agent.acceleration=12; agent.angularSpeed=360;
                    var person=template.AddComponent<PedestrianController>();
                    var capsule=GameObject.CreatePrimitive(PrimitiveType.Capsule); capsule.name="Grey_Capsule"; capsule.transform.SetParent(template.transform,false);
                    capsule.transform.localPosition=Vector3.up*.9f; capsule.transform.localScale=new Vector3(.65f,.9f,.65f);
                    Object.DestroyImmediate(capsule.GetComponent<Collider>());
                    var renderer=capsule.GetComponent<Renderer>(); renderer.sharedMaterial=material; renderer.shadowCastingMode=ShadowCastingMode.Off;
                    person.visual=capsule.transform;
                    PrefabUtility.SaveAsPrefabAsset(template,path); Object.DestroyImmediate(template);
                }
                for(int i=0;i<4;i++)
                {
                    var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path)); go.transform.SetParent(root.transform,false); go.name="Pedestrian_"+(i+1);
                    Vector3[] offsets={new Vector3(3,0,0),new Vector3(0,0,5),new Vector3(9,0,0),new Vector3(0,0,-6)};
                    Vector3 wish=game.playerPosition+offsets[i];
                    if(!NavMesh.SamplePosition(wish,out var start,8,NavMesh.AllAreas)) throw new Exception("No navigation near test spawn "+wish);
                    go.transform.position=start.position;
                    Vector3 delta=i%2==0?Vector3.right*7:Vector3.forward*7;
                    Vector3 end=NavMesh.Raycast(start.position,start.position+delta,out var edge,NavMesh.AllAreas)?edge.position-delta.normalized*.4f:start.position+delta;
                    var controller=go.GetComponent<PedestrianController>();
                    controller.walkSpeed=1.2f+i*.25f; controller.chaseSpeed=2.8f+i*.2f; controller.waypointWait=.3f+i*.25f; controller.attackCooldown=1.1f+i*.2f;
                    controller.patrolPoints=new[]{Vector3.zero,end-start.position};
                    PrefabUtility.RecordPrefabInstancePropertyModifications(go);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
                }
            }
            finally { instance.Remove(); }
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(game.gameObject.scene); EditorSceneManager.SaveScene(game.gameObject.scene);
            Selection.activeGameObject=root;
            Debug.Log("PEDESTRIANS INSTALLED: rat detection, four instances of one shared pedestrian prefab, baked navigation.");
        }
        [MenuItem("Sun Shift/Pedestrians/Rebake Navigation")]
        public static void Bake()
        {
            if(EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first.");
            var game=Object.FindObjectOfType<SunShiftPrototype>();
            var sources=new List<NavMeshBuildSource>(); var seen=new HashSet<Collider>();
            Bounds bounds=new Bounds(game.playerPosition,Vector3.one);
            foreach(var c in game.GroundColliders()) AddSource(c,0,sources,seen,ref bounds);
            foreach(var c in game.ShadowColliders())
                if(c!=null && !c.isTrigger && (SunShiftPrototype.TreeShadowMask & (1<<c.gameObject.layer))==0)
                    AddSource(c,1,sources,seen,ref bounds);
            var settings=NavMesh.GetSettingsByIndex(0); settings.agentRadius=.3f; settings.agentHeight=1.8f; settings.agentClimb=.3f;
            bounds.Expand(4);
            var data=UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);
            if(data==null) throw new Exception("Navigation bake failed.");
            Directory.CreateDirectory("Assets/SunShift/Navigation");
            string path="Assets/SunShift/Navigation/"+game.gameObject.scene.name+"_Pedestrians.asset";
            var previous=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if(previous==null) AssetDatabase.CreateAsset(data,path);
            else { EditorUtility.CopySerialized(data,previous); Object.DestroyImmediate(data); data=previous; }
            var holder=game.GetComponent<PedestrianNavigation>(); if(holder==null) holder=Undo.AddComponent<PedestrianNavigation>(game.gameObject);
            holder.data=data; EditorUtility.SetDirty(holder); EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        }
        static void AddSource(Collider collider,int area,List<NavMeshBuildSource> sources,HashSet<Collider> seen,ref Bounds bounds)
        {
            if(collider==null || !collider.enabled || !collider.gameObject.activeInHierarchy || !seen.Add(collider)) return;
            bounds.Encapsulate(collider.bounds);
            if(collider is BoxCollider box)
                sources.Add(new NavMeshBuildSource { shape=NavMeshBuildSourceShape.Box,transform=box.transform.localToWorldMatrix*Matrix4x4.Translate(box.center),size=box.size,area=area });
            else if(collider is MeshCollider mesh && mesh.sharedMesh!=null)
                sources.Add(new NavMeshBuildSource { shape=NavMeshBuildSourceShape.Mesh,transform=mesh.transform.localToWorldMatrix,sourceObject=mesh.sharedMesh,area=area });
        }
    }
}
