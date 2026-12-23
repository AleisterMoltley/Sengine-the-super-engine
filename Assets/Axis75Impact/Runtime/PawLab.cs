using UnityEngine;
using Axis75.Animals;
using static UnityEngine.Mathf;

namespace Axis75.Gameplay {
    public sealed class PawTrial {
        public readonly AnimalRig actor;
        public float Elapsed{get;private set;}
        public const float Duration=6;
        public PawTrial(AnimalRig rig){
            actor=rig;actor.automatic=false;actor.terrainIK=true;actor.advanceWithGait=true;
            actor.driveBySpeed=false;actor.tempo=1;actor.meshContacts=true;
            actor.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            actor.RestartGait();actor.AdvanceOnGround(Vector3.zero,0);
        }
        public void Tick(float dt){
            actor.gait=Elapsed<2?AnimalGait.Walk:Elapsed<4?AnimalGait.Trot:AnimalGait.Gallop;
            Elapsed+=dt;actor.Step(dt);
        }
    }

    [DefaultExecutionOrder(85)]
    public sealed class PawLab:MonoBehaviour {
        public AnimalRig dog,cat;
        public Camera view;
        public Material ground;
        public bool autoplay=true;
        [Range(0,9)] public int sequence;
        GameObject course;
        PhysicsMaterial grip;
        PawTrial trial;
        Vector3 focus;
        float azimuth=96;
        void Start(){grip=TerrainCourse.Traction();Show(sequence);}
        void Clear(){
            if(!course)return;
            course.SetActive(false);
            if(course.TryGetComponent<MeshFilter>(out var filter))Destroy(filter.sharedMesh);
            Destroy(course);
        }
        void OnDestroy(){Clear();if(grip)Destroy(grip);}
        public void Show(int index){
            Clear();sequence=(index+10)%10;
            bool feline=sequence%2==1;
            dog.gameObject.SetActive(!feline);cat.gameObject.SetActive(feline);
            course=TerrainCourse.Create(sequence/2,ground,grip);
            Physics.SyncTransforms();
            trial=new PawTrial(feline?cat:dog);
            focus=trial.actor.transform.position+Vector3.up*(trial.actor.Withers*.64f);
        }
        void LateUpdate(){
            if(trial==null)return;
            if(trial.Elapsed<PawTrial.Duration){
                trial.Tick(Time.deltaTime);
                trial.actor.GetComponent<PawGroundPass>().finishManualPose=true;
            }else if(autoplay){Show(sequence+1);return;}
            var r=trial.actor;
            Vector3 center=(r.Joint(0).position+r.Joint(3).position)*.5f-Vector3.up*(r.Withers*.13f);
            focus=Vector3.Lerp(focus,center,1-Exp(-23*Time.deltaTime));
            var dir=Quaternion.Euler(-14,azimuth,0)*Vector3.forward;
            view.transform.position=focus+dir*(r.Withers*5.2f);
            view.transform.LookAt(focus);view.fieldOfView=27;view.nearClipPlane=.04f;
        }
        void OnGUI(){
            if(trial==null)return;
            var old=GUI.matrix;float scale=Min(Screen.width/1250f,Screen.height/730f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            GUI.Box(new Rect(0,0,w,64),"");
            var r=trial.actor;
            GUI.Label(new Rect(28,10,1010,44),$"SENGINE    /    PAW CONTACT         {(sequence%2==0?"Dog":"Cat")}    ·    {TerrainCourse.Names[sequence/2]}         {r.gait}       {r.GroundState}");
            if(GUI.Button(new Rect(w-200,12,175,40),autoplay?"Auto cycle on":"Auto cycle off"))autoplay=!autoplay;
            GUILayout.BeginArea(new Rect((w-1210)/2,h-80,1210,70),GUI.skin.box);GUILayout.BeginHorizontal();
            bool Btn(string t,float width=100)=>GUILayout.Button(t,GUILayout.Width(width),GUILayout.Height(42));
            if(Btn("Dog"))Show(sequence&~1);
            if(Btn("Cat"))Show(sequence|1);
            for(int j=0;j<5;j++)if(Btn(TerrainCourse.Names[j],126))Show(2*j+sequence%2);
            if(Btn("Replay"))Show(sequence);
            if(Btn("Rotate L"))azimuth-=30;
            if(Btn("Rotate R"))azimuth+=30;
            GUILayout.EndHorizontal();GUILayout.EndArea();GUI.matrix=old;
        }
    }
}
