using Axis75.Animals;
using UnityEngine;

namespace Axis75.Gameplay {
    public sealed class AnimalFallTrial {
        public const float ReleaseTime=2.2f;
        public readonly AnimalRig actor;
        readonly int course;
        float elapsed;
        public int Stage{get;private set;}
        public AnimalFallTrial(AnimalRig rig,int track){
            actor=rig;course=track;
            actor.CancelFall();actor.RestartGait();actor.ResetPose();
            actor.automatic=false;actor.advanceWithGait=true;actor.driveBySpeed=false;
            actor.terrainIK=true;actor.meshContacts=true;actor.autoGetUp=true;
            // Keep the scheduled fall independent from optional ledge traversal.
            actor.autoStepJumps=false;actor.tempo=1;actor.restDelay=.51f;actor.riseSpeed=1;
            actor.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            actor.AdvanceOnGround(Vector3.zero,0);actor.gait=AnimalGait.Trot;
        }
        public void Tick(float dt){
            elapsed+=dt;
            actor.Step(dt);
            if(Stage==0&&elapsed>=ReleaseTime){
                float side=(course%2==0?1:-1)*(actor.Frame.cat?-1:1);
                float v=Mathf.Sqrt(actor.Withers/.53f);
                actor.gait=AnimalGait.Idle;
                float lateral=course==0?.23f:course==2?1.32f:1.04f;
                float roll=course==0?.7f:course==2?7.2f:4.7f;
                float forward=course==0?1.09f:course==4?.66f:.33f;
                actor.Collapse(new Vector3(side*lateral,-.28f,forward)*v,
                    new Vector3(course==0?3.7f:1.7f,.28f,-side*roll)/v);
            }
            Stage=actor.Falling?1:actor.GettingUp?2:elapsed>=ReleaseTime?3:0;
        }
    }
}
