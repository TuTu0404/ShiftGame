using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;

namespace SunShift.Editor
{
    public static class SunShiftCameraSetup
    {
        [MenuItem("Sun Shift/Verify Cinemachine Follow")]
        public static void VerifyFollow()
        {
            if(!EditorApplication.isPlaying)throw new System.InvalidOperationException("Enter Play first.");
            var game=Object.FindObjectOfType<SunShiftPrototype>();var controls=game.view.GetComponent<SunShiftCityCamera>();
            var brain=game.view.GetComponent<CinemachineBrain>();var body=controls.followCamera.GetComponent<CinemachineFollow>();
            game.Restart();controls.overview=false;controls.Apply();
            Vector3 start=game.playerPosition;float size=controls.playSize;int phase=0;
            game.StepMovement(Vector3.right,1);game.actor.position=game.playerPosition;
            double deadline=Time.timeAsDouble+2;
            EditorApplication.CallbackFunction tick=null;
            tick=()=>
            {
                EditorApplication.QueuePlayerLoopUpdate();
                if(Time.timeAsDouble<deadline)return;
                try
                {
                    if(!EditorApplication.isPlaying)throw new System.Exception("Play mode ended during camera check");
                    if(phase==0)
                    {
                        if(Vector3.Distance(game.playerPosition,start)<3)throw new System.Exception("Movement test did not move player");
                        if(Vector3.Distance(game.view.transform.position,game.actor.position+body.FollowOffset)>.15f)throw new System.Exception("Follow camera did not settle on player: camera="+game.view.transform.position+", target="+game.actor.position);
                        if(!ReferenceEquals(brain.ActiveVirtualCamera,controls.followCamera))throw new System.Exception("Follow camera is not live");
                        controls.overview=true;controls.Apply();phase=1;deadline=Time.timeAsDouble+2;
                    }
                    else if(phase==1)
                    {
                        if(!ReferenceEquals(brain.ActiveVirtualCamera,controls.overviewCamera)||brain.IsBlending)throw new System.Exception("Overview blend failed");
                        controls.overview=false;controls.playSize=12;controls.Apply();phase=2;deadline=Time.timeAsDouble+2;
                    }
                    else
                    {
                        if(!ReferenceEquals(brain.ActiveVirtualCamera,controls.followCamera)||Mathf.Abs(game.view.orthographicSize-12)>.05f)throw new System.Exception("Return-to-follow or zoom failed");
                        controls.playSize=size;controls.Apply();game.Restart();EditorApplication.update-=tick;
                        System.IO.Directory.CreateDirectory("Artifacts");System.IO.File.WriteAllText("Artifacts/Cinemachine-verification.txt","PASS: real player movement, Cinemachine tracking, overview blend, return to follow and lens zoom.");
                        Debug.Log("SUN SHIFT CINEMACHINE PASS: movement follow, overview blend, return and zoom.");
                    }
                }
                catch(System.Exception error)
                {
                    EditorApplication.update-=tick;controls.overview=false;controls.playSize=size;controls.Apply();game.Restart();
                    System.IO.Directory.CreateDirectory("Artifacts");System.IO.File.WriteAllText("Artifacts/Cinemachine-verification.txt","FAIL: "+error.Message);Debug.LogException(error);
                }
            };
            EditorApplication.update+=tick;
        }
        [MenuItem("Sun Shift/Install Cinemachine Rig")]
        public static void Install()
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play first.");
            var game=Object.FindObjectOfType<SunShiftPrototype>();
            Configure(game);
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            EditorSceneManager.SaveScene(game.gameObject.scene);
            Debug.Log("SUN SHIFT: Cinemachine Follow and Overview rig saved.");
        }
        public static void Configure(SunShiftPrototype game)
        {
            var main=game.view;
            var brain=main.GetComponent<CinemachineBrain>();if(brain==null)brain=main.gameObject.AddComponent<CinemachineBrain>();
            brain.UpdateMethod=CinemachineBrain.UpdateMethods.LateUpdate;
            brain.BlendUpdateMethod=CinemachineBrain.BrainUpdateMethods.LateUpdate;
            brain.DefaultBlend=new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut,.45f);
            brain.LensModeOverride=new CinemachineBrain.LensModeOverrideSettings{Enabled=true,DefaultMode=LensSettings.OverrideModes.Orthographic};
            var controls=main.GetComponent<SunShiftCityCamera>();if(controls==null)controls=main.gameObject.AddComponent<SunShiftCityCamera>();
            Vector3 overviewCenter=new Vector3(0,6,0);
            var parent=main.transform.parent;
            controls.followCamera=GetCamera(parent,"CM_PlayerFollow");
            var follow=controls.followCamera;follow.Follow=game.actor;
            follow.Lens.ModeOverride=LensSettings.OverrideModes.Orthographic;follow.Lens.OrthographicSize=controls.playSize;follow.Lens.NearClipPlane=.1f;follow.Lens.FarClipPlane=250;
            Vector3 offset=new Vector3(16,38,-22);follow.transform.SetPositionAndRotation(game.actor.position+offset,Quaternion.LookRotation(-offset));
            var body=follow.GetComponent<CinemachineFollow>();if(body==null)body=follow.gameObject.AddComponent<CinemachineFollow>();
            body.FollowOffset=offset;body.TrackerSettings.BindingMode=BindingMode.WorldSpace;body.TrackerSettings.PositionDamping=new Vector3(.35f,.35f,.35f);
            controls.overviewCamera=GetCamera(parent,"CM_CityOverview");var map=controls.overviewCamera;
            map.Follow=null;map.transform.SetPositionAndRotation(overviewCenter+new Vector3(-48,70,-65),Quaternion.LookRotation(new Vector3(48,-70,65)));
            map.Lens.ModeOverride=LensSettings.OverrideModes.Orthographic;map.Lens.OrthographicSize=controls.overviewSize;map.Lens.NearClipPlane=.1f;map.Lens.FarClipPlane=250;
            controls.overview=false;controls.Apply();
            main.transform.SetPositionAndRotation(follow.transform.position,follow.transform.rotation);main.orthographic=true;main.orthographicSize=controls.playSize;
            EditorUtility.SetDirty(controls);EditorUtility.SetDirty(brain);EditorUtility.SetDirty(game);
        }
        static CinemachineCamera GetCamera(Transform parent,string name)
        {
            var child=parent.Find(name);if(child==null){child=new GameObject(name).transform;child.SetParent(parent,false);}
            var camera=child.GetComponent<CinemachineCamera>();return camera!=null?camera:child.gameObject.AddComponent<CinemachineCamera>();
        }
    }
}
