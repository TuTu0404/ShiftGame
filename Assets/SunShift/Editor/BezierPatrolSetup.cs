using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace SunShift.Editor
{
    public static class BezierPatrolSetup
    {
        [MenuItem("Sun Shift/Pedestrians/Verify Curved Movement")]
        static void VerifyMovement()
        {
            if(!EditorApplication.isPlaying)throw new Exception("Enter Play first.");
            var people=Object.FindObjectsOfType<PedestrianController>();
            var rat=Object.FindObjectOfType<RatThreatTarget>();bool ratEnabled=rat.enabled, background=Application.runInBackground;
            rat.enabled=false;Application.runInBackground=true;
            var positions=new Vector3[people.Length];var travel=new float[people.Length];
            for(int i=0;i<people.Length;i++)positions[i]=people[i].transform.position;
            double start=Time.timeAsDouble,previousTime=start;int speedSamples=0;float maxSpeedError=0;
            EditorApplication.CallbackFunction tick=null;
            tick=()=>
            {
                EditorApplication.QueuePlayerLoopUpdate();
                if(!EditorApplication.isPlaying){Finish("FAIL: play stopped");return;}
                double now=Time.timeAsDouble;float dt=(float)(now-previousTime);if(dt<=0)return;previousTime=now;
                try
                {
                    for(int i=0;i<people.Length;i++)
                    {
                        var p=people[i];Vector3 current=p.transform.position;
                        float moved=Vector3.Distance(current,positions[i]);travel[i]+=moved;
                        if(p.CurveBlocked)throw new Exception(p.name+" blocked on authored curve");
                        if(p.State==PedestrianController.Behaviour.Patrol)
                        {
                            float nearest=float.PositiveInfinity;
                            for(int segment=0;segment<p.patrolPoints.Length-1;segment++)
                                for(int sample=0;sample<=256;sample++)nearest=Mathf.Min(nearest,Vector3.Distance(current,p.CurvePoint(segment,segment+1,sample/256f)));
                            if(nearest>.15f)throw new Exception(p.name+" departed from curve: "+nearest);
                            bool middle=true;
                            for(int point=0;point<p.patrolPoints.Length;point++)
                                if(Vector3.Distance(current,p.Waypoint(point))<.5f || Vector3.Distance(positions[i],p.Waypoint(point))<.5f)middle=false;
                            if(middle && dt<.1f && moved>.001f)
                            {speedSamples++;maxSpeedError=Mathf.Max(maxSpeedError,Mathf.Abs(moved/dt-p.walkSpeed)/p.walkSpeed);}
                        }
                        positions[i]=current;
                    }
                    if(now-start>5)
                    {
                        foreach(float distance in travel)if(distance<1)throw new Exception("A pedestrian did not traverse its route");
                        if(speedSamples<10 || maxSpeedError>.15f)throw new Exception("Uneven curve speed: "+maxSpeedError+" samples="+speedSamples);
                        Finish("PASS: all four authored Bezier routes traversed without obstruction; on-curve position; constant arc-length speed. Samples="+speedSamples+", maximum relative speed error="+maxSpeedError.ToString("P2"));
                    }
                }
                catch(Exception error){Finish("FAIL: "+error.Message);Debug.LogException(error);}
            };
            void Finish(string result)
            {
                EditorApplication.update-=tick;Application.runInBackground=background;if(rat!=null)rat.enabled=ratEnabled;
                Directory.CreateDirectory("Artifacts");File.WriteAllText("Artifacts/Bezier-movement-verification.txt",result);Debug.Log(result);
            }
            EditorApplication.update+=tick;
        }
        [MenuItem("Sun Shift/Pedestrians/Initialize Bezier Demo")]
        static void Initialize()
        {
            if(EditorApplication.isPlaying)throw new Exception("Stop Play first.");
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Backups");File.Copy(scene.path,"Backups/Before-Bezier-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity");
            var nav=Object.FindObjectOfType<PedestrianNavigation>();var instance=NavMesh.AddNavMeshData(nav.data);
            try
            {
                foreach(var person in Object.FindObjectsOfType<PedestrianController>())
                {
                    if(person.patrolPoints.Length!=2 || person.curveTangents.Length!=0)continue;
                    Undo.RecordObject(person,"Initialize Bezier handles");
                    Vector3 delta=person.patrolPoints[1]-person.patrolPoints[0], side=Vector3.Cross(Vector3.up,delta.normalized);
                    bool valid=false;
                    foreach(float bend in new[]{1.2f,-1.2f,.6f,-.6f,.2f,-.2f,0f})
                    {
                        person.curveTangents=new[]{delta/3+side*bend,delta/3-side*bend};valid=true;
                        Vector3 previous=person.CurvePoint(0,1,0);
                        for(int i=0;i<=128;i++)
                        {
                            Vector3 p=person.CurvePoint(0,1,i/128f);
                            if(!NavMesh.SamplePosition(p,out var hit,.2f,NavMesh.AllAreas) || Vector3.ProjectOnPlane(hit.position-p,Vector3.up).magnitude>.05f || NavMesh.Raycast(previous,hit.position,out _,NavMesh.AllAreas)) {valid=false;break;}
                            previous=hit.position;
                        }
                        if(valid)break;
                    }
                    if(!valid)Debug.LogWarning("Route needs manual adjustment: "+person.name,person);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(person);EditorUtility.SetDirty(person);
                }
            }
            finally {instance.Remove();}
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Debug.Log("Bezier demo saved; each curve checked against baked navigation.");
        }
        [MenuItem("Sun Shift/Pedestrians/Verify Bezier Geometry")]
        static void VerifyGeometry()
        {
            var fixture=new GameObject("Bezier verification fixture");fixture.SetActive(false);
            try
            {
                var person=fixture.AddComponent<PedestrianController>();
                person.patrolPoints=new[]{Vector3.zero,new Vector3(5,0,0),new Vector3(5,0,5)};
                person.curveTangents=new[]{new Vector3(1,0,2),new Vector3(1,0,1),new Vector3(-1,0,1)};
                for(int i=0;i<=100;i++)
                    if(Vector3.Distance(person.CurvePoint(0,1,i/100f),person.CurvePoint(1,0,1-i/100f))>.0001f)throw new Exception("Reverse curve mismatch");
                Vector3 before=(person.CurvePoint(0,1,1)-person.CurvePoint(0,1,.999f)).normalized;
                Vector3 after=(person.CurvePoint(1,2,.001f)-person.CurvePoint(1,2,0)).normalized;
                if(Vector3.Dot(before,after)<.999f)throw new Exception("Join tangent discontinuity");
                person.loopRoute=true;
                if(Vector3.Distance(person.CurvePoint(2,0,1),person.Waypoint(0))>.0001f)throw new Exception("Loop closure failed");
                person.patrolPoints=new[]{Vector3.zero};person.curveTangents=new Vector3[0];
                if(person.Tangent(0)!=Vector3.zero)throw new Exception("Single point failed");
                Directory.CreateDirectory("Artifacts");File.WriteAllText("Artifacts/Bezier-geometry-verification.txt","PASS: mirrored reverse traversal, continuous join tangents, loop closure, single waypoint fallback.");
                Debug.Log("BEZIER GEOMETRY PASS");
            }
            finally {Object.DestroyImmediate(fixture);}
        }
    }
}
