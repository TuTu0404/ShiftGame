using System;
using UnityEngine;

namespace SunShift.Editor
{
    // Baseline city checks stay out of player builds.
    public static class SunShiftCityValidation
    {
        public static string Verify(SunShiftPrototype game)
        {
            game.Restart();Physics.SyncTransforms();
            if(game.ShadowColliders().Length!=26)throw new Exception("City building registration incomplete");
            if(!game.IsSupported(game.playerPosition))throw new Exception("City spawn not in shadow");
            WalkTo(game,new Vector3(-16,0,0));WalkTo(game,new Vector3(-4,0,0));
            if(!game.IsSupported(game.playerPosition))throw new Exception("Boulevard traversal left shade");
            // A building is a solid obstacle, not a walk-through shadow generator.
            game.Restart();for(int i=0;i<100;i++)game.StepMovement(Vector3.left,.02f);
            if(game.playerPosition.x< -29.78f)throw new Exception("Player entered west building");
            game.Restart();for(int i=0;i<240;i++)game.StepMovement(Vector3.back,.02f);
            if(!game.TryGround(game.playerPosition,out _))throw new Exception("Player left ground");
            if(game.IsSupported(game.playerPosition))throw new Exception("Player could not leave shade");
            game.Restart();game.TrySetSun(-1);game.TrySetSun(361);
            if(game.limitSunAngle)
            { if(Mathf.Abs(game.sunAngle-game.sunAngleMax)>.01f)throw new Exception("City sun clamp failed"); }
            else if(Mathf.Abs(game.sunAngle-1)>.01f)throw new Exception("City sun wrap failed");
            game.Restart();return "PASS: 26 registered building casters, shaded spawn, 24m boulevard traversal, building blocking, unrestricted lit-ground movement and sun angle handling. City is an exploration blockout, not a completed puzzle sequence.";
        }
        static void WalkTo(SunShiftPrototype game, Vector3 target)
        {
            int budget=2000;
            while(Vector3.ProjectOnPlane(game.playerPosition-target,Vector3.up).magnitude>.035f&&budget-->0)
            {Vector3 d=Vector3.ProjectOnPlane(target-game.playerPosition,Vector3.up);game.StepMovement(d.normalized,Mathf.Min(.01f,d.magnitude/game.speed));}
            if(budget<=0)throw new Exception("Movement blocked at "+game.playerPosition+" toward "+target);
        }
    }
}
