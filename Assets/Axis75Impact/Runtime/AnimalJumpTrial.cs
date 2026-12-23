using Axis75.Animals;
using UnityEngine;

namespace Axis75.Gameplay {
    // All course dimensions in metres. The same geometry is used in the
    // interactive scene, validation and captures.
    public sealed class AnimalJumpTrial {
        public static readonly string[] Profiles={"Chihuahua","Mini cat","Zwergspitz","Perserkatze","Europäisch Kurzhaar"};
        public static float Rise(int pair,bool compact=false)=>compact&&pair==0?.17f:pair<2?.137f:pair==2?.185f:pair==3?.205f:.19f;
        public static float Tread(int pair,bool compact=false)=>compact&&pair<2?(pair==0?.28f:.35f):pair<3?.42f:pair==3?.58f:.54f;
        public static int Track(int section)=>3+section%2;
        public static AnimalShape Shape(int section)=>AnimalStairProfiles.Get(Profiles[section/2]);
        public static GameObject Course(int section,Material material,PhysicsMaterial grip,bool compact=false){
            var obj=TerrainCourse.Create(Track(section),material,grip);
            obj.transform.localScale=new Vector3(1,Rise(section/2,compact)/TerrainCourse.Rise,Tread(section/2,compact)/TerrainCourse.Tread);
            return obj;
        }
        public static float Height(int section,float z,bool compact=false)=>Mathf.Floor(z/Tread(section/2,compact)+.5f)*Rise(section/2,compact)*(section%2==0?1:-1);
        public static void DenseCoat(Groom coat){
            coat.density=1.5f;
            coat.volume=1;
            coat.SetLength(14);
        }
        public readonly AnimalRig actor;
        public int Count{get;private set;}
        public bool Done=>Count>=3;
        public AnimalJumpTrial(AnimalRig rig){
            actor=rig;actor.CancelFall();actor.RestartGait();actor.ResetPose();
            actor.automatic=false;actor.advanceWithGait=true;actor.driveBySpeed=false;
            actor.terrainIK=true;actor.meshContacts=true;actor.autoStepJumps=true;
            actor.tempo=1;actor.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            actor.AdvanceOnGround(Vector3.zero,0);actor.Sample(AnimalGait.Idle,0,0);
            actor.gait=AnimalGait.Trot;
        }
        public void Tick(float dt){
            bool active=actor.Jumping;
            actor.Step(dt);
            if(active&&!actor.Jumping){
                Count++;
                if(Done)actor.gait=AnimalGait.Idle;
            }
        }
    }
}
