using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace SunShift.Editor
{
    public static class PedestrianValidation
    {
        static EditorApplication.CallbackFunction running;
        [MenuItem("Sun Shift/Pedestrians/Verify Behaviour")]
        public static void Verify()
        {
            if(!EditorApplication.isPlaying || running!=null) throw new InvalidOperationException("Enter Play, and allow the previous test to finish.");
            var game=Object.FindObjectOfType<SunShiftPrototype>();
            var rat=game.actor.GetComponent<RatThreatTarget>();
            var people=Object.FindObjectsOfType<PedestrianController>().OrderBy(p=>p.name).ToArray();
            if(people.Length!=4 || rat==null) throw new Exception("Expected rat target and four pedestrians.");
            var person=people[0]; var agent=person.GetComponent<NavMeshAgent>();
            var originalPosition=game.playerPosition; float originalSun=game.sunAngle;
            var originalTangents=person.curveTangents; person.curveTangents=new Vector3[0];
            var originalPoints=person.patrolPoints; float originalRadius=rat.detectionRadius;
            float originalWait=person.waypointWait; bool originalBackground=Application.runInBackground;
            Application.runInBackground=true;
            foreach(var p in people) { p.enabled=false; if(p!=person)p.GetComponent<NavMeshAgent>().enabled=false; }
            rat.enabled=false;
            Vector3 lit=default,shade=default; bool foundLit=false,foundShade=false;
            // Locate real shade and light on this scene's navigable streets (not hardcoded old layout).
            for(float radius=1;radius<=45 && !(foundLit&&foundShade);radius+=1)
                for(int angle=0;angle<32;angle++)
                {
                    Vector3 wish=originalPosition+new Vector3(Mathf.Cos(angle*Mathf.PI/16),0,Mathf.Sin(angle*Mathf.PI/16))*radius;
                    if(!NavMesh.SamplePosition(wish,out var hit,.3f,NavMesh.AllAreas) || !game.TryGround(hit.position,out var ground)) continue;
                    if(game.IsSupported(ground.point)) { if(!foundShade){shade=ground.point;foundShade=true;} }
                    else if(!foundLit){lit=ground.point;foundLit=true;}
                }
            if(!foundLit || !foundShade) { Application.runInBackground=originalBackground; foreach(var p in people)p.enabled=true;rat.enabled=true;throw new Exception("Scene needs lit and shaded streets."); }
            Vector3 origin=person.RouteOrigin;
            Vector3 routeA=lit, routeB=lit;
            foreach(var d in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back})
                if(!NavMesh.Raycast(lit,lit+d*3,out _,NavMesh.AllAreas)) {routeB=lit+d*3;break;}
            if(Vector3.Distance(routeA,routeB)<2) throw new Exception("No patrol test segment.");
            person.patrolPoints=new[]{Quaternion.Inverse(person.RouteRotation)*(routeA-origin),Quaternion.Inverse(person.RouteRotation)*(routeB-origin)}; person.waypointWait=0;
            agent.Warp(routeA); person.enabled=true; person.Forget(null);
            game.playerPosition=shade; game.actor.position=shade;
            int phase=0, beforeHits=rat.HitsReceived, nearest=0;
            double deadline=Time.timeAsDouble+2, timeout=EditorApplication.timeSinceStartup+60;
            Vector3 patrolStart=person.transform.position;
            running=()=>
            {
                EditorApplication.QueuePlayerLoopUpdate();
                if(!EditorApplication.isPlaying) { Finish("FAIL: Play stopped before verification completed."); return; }
                try
                {
                    if(EditorApplication.timeSinceStartup>timeout) throw new Exception("Timed out at phase "+phase);
                    if(Time.timeAsDouble<deadline) return;
                    if(phase==0)
                    {
                        if(Vector3.Distance(person.transform.position,patrolStart)<.5f) throw new Exception("Patrol did not move.");
                        person.enabled=false; agent.Warp(routeB); person.enabled=true;
                        game.playerPosition=lit; game.actor.position=lit; rat.enabled=true;
                        rat.detectionRadius=.1f;
                        if(rat.CanBeSeenBy(lit+Vector3.right*2,.1f)) throw new Exception("Detection ignored radius.");
                        // Free movement outside shadow.
                        game.StepMovement((routeB-routeA).normalized,.05f);
                        if(Vector3.Distance(game.playerPosition,lit)<.05f) throw new Exception("Lit ground still blocks movement.");
                        game.playerPosition=lit;game.actor.position=lit;
                        rat.detectionRadius=12;person.Notice(rat);
                        if(person.Target!=rat) throw new Exception("Exposed nearby rat was not acquired.");
                        phase=1;deadline=Time.timeAsDouble+2;
                    }
                    else if(phase==1)
                    {
                        if(rat.HitsReceived<=beforeHits) throw new Exception("Attack did not hit after windup.");
                        game.playerPosition=shade; game.actor.position=shade;
                        beforeHits=rat.HitsReceived; nearest=person.NearestWaypoint();
                        phase=2;deadline=Time.timeAsDouble+.1;
                    }
                    else if(phase==2)
                    {
                        if(person.Target!=null || person.State==PedestrianController.Behaviour.Attack || rat.HitsReceived!=beforeHits) throw new Exception("Shadow did not cancel aggro and attacks.");
                        // Move to a non-waypoint, reacquire, then hide: ensure nearest waypoint chosen.
                        agent.Warp(Vector3.Lerp(routeA,routeB,.7f));
                        game.playerPosition=lit; game.actor.position=lit;person.Notice(rat);
                        nearest=person.NearestWaypoint();game.playerPosition=shade;game.actor.position=shade;
                        phase=3;deadline=Time.timeAsDouble+.05;
                    }
                    else if(phase==3)
                    {
                        if(person.State!=PedestrianController.Behaviour.Return || person.WaypointIndex!=nearest) throw new Exception("Did not return to nearest waypoint.");
                        phase=4;deadline=Time.timeAsDouble+5;
                    }
                    else if(phase==4)
                    {
                        if(person.State!=PedestrianController.Behaviour.Patrol || person.Target!=null) throw new Exception("Patrol did not resume: state="+person.State+" pos="+person.transform.position+" goal="+person.Waypoint(person.WaypointIndex)+" remaining="+agent.remainingDistance+" status="+agent.pathStatus);
                        // Once acquired, leaving acquisition range must not clear aggression.
                        game.playerPosition=lit;game.actor.position=lit;agent.Warp(lit);person.Notice(rat);
                        rat.detectionRadius=.1f;agent.Warp(routeB);
                        phase=5;deadline=Time.timeAsDouble+.1;
                    }
                    else
                    {
                        if(person.Target!=rat) throw new Exception("Leaving detection range incorrectly cleared aggro.");
                        Finish("PASS: four prefab instances; patrol movement; radius restriction; lit-ground movement; nearby acquisition; navigated pursuit and timed attack; shadow cancels aggression and damage; nearest-waypoint return; resumed patrol; persistent pursuit beyond detection radius.");
                    }
                }
                catch(Exception error) {Finish("FAIL: "+error.Message);Debug.LogException(error);}
            };
            void Finish(string result)
            {
                EditorApplication.update-=running;running=null;
                Application.runInBackground=originalBackground;
                if(EditorApplication.isPlaying)
                {
                    person.patrolPoints=originalPoints;person.curveTangents=originalTangents;person.waypointWait=originalWait;
                    rat.detectionRadius=originalRadius;
                    game.playerPosition=originalPosition;game.actor.position=originalPosition;game.SetSun(originalSun);
                    foreach(var p in people) {p.GetComponent<NavMeshAgent>().enabled=true;p.enabled=true;p.Forget(rat);}
                    rat.enabled=true;
                }
                Directory.CreateDirectory("Artifacts"); File.WriteAllText("Artifacts/Pedestrian-verification.txt",result);Debug.Log(result);
            }
            EditorApplication.update+=running;
        }
    }
}

