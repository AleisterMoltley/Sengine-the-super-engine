using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75.Gameplay {
    // One deterministic movement script shared by the live scene and offline tests.
    public sealed class TerrainTrial {
        public const float Trip=4.1f;
        public int Stage{get;private set;}
        public float TimeInTrial{get;private set;}
        public readonly AxisImpactRig actor;
        readonly int course;
        float phase;
        bool released;
        public TerrainTrial(AxisImpactRig player,int track){
            actor=player;course=track;
            actor.Build();actor.Life.ResetLife();
            actor.automatic=false;actor.terrainContacts=true;actor.autoGetUp=true;actor.restDelay=.42f;
            actor.Rig.playAutomatically=false;actor.Rig.groundIK=false;actor.Rig.StandAfterFall();
            actor.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            actor.ReleaseGround();actor.AdvanceOnGround(Vector3.zero,0);
            actor.inheritMotion=.68f;
            phase=course>=3?.22f:.11f;
        }
        public void Tick(float dt){
            TimeInTrial+=dt;
            float t=TimeInTrial;
            if(!released){
                bool stairs=course>=3;
                float mix=SmoothStep(0,1,InverseLerp(1.75f,2.38f,t));
                float v=stairs?Lerp(1.04f,2.56f,mix):Lerp(1.37f,3.35f,mix);
                float rate=stairs?Lerp(1.04f/.84f,2.56f/1.68f,mix):Lerp(1.13f,1.66f,mix);
                actor.strideRate=rate;
                if(actor.AdvanceOnGround(Vector3.forward*(dt*v),dt)!=AxisImpactRig.MoveResult.Clear)v=0;
                phase=Repeat(phase+rate*dt,1);
                actor.Rig.Sample(phase,t,v);
                Stage=mix<.5f?0:1;
                if(t>=Trip){
                    actor.Sample(dt);released=true;actor.strideRate=0;
                    actor.Collapse(BodyZone.Chest,new Vector3(.35f,-.2f,1),.77f);
                }
            }else if(!actor.Busy)actor.Rig.Sample(0,t,0);
            actor.Sample(dt);
            if(released)Stage=actor.Falling?2:actor.GettingUp?3:4;
        }
    }

    [DefaultExecutionOrder(85)]
    public sealed class TerrainLab:MonoBehaviour {
        public AxisImpactRig female,male;
        public Camera view;
        public Material ground;
        public bool autoplay=true;
        [Range(0,9)] public int sequence;
        static readonly string[] States={"Walk","Run","Fall","Get up","Standing"};
        GameObject course;
        PhysicsMaterial grip;
        TerrainTrial trial;
        float delay,azimuth=-68;
        Vector3 focus;
        void Start(){grip=TerrainCourse.Traction();Show(sequence);}
        static void Free(Object item){if(item)Destroy(item);}
        void Clear(){
            if(!course)return;
            course.SetActive(false);
            if(course.TryGetComponent<MeshFilter>(out var surface))Free(surface.sharedMesh);
            Free(course);
        }
        void OnDestroy(){Clear();Free(grip);}
        public void Show(int index){
            if(trial!=null)trial.actor.Restore();
            Clear();sequence=(index+10)%10;
            bool woman=sequence%2==0;
            female.gameObject.SetActive(woman);male.gameObject.SetActive(!woman);
            course=TerrainCourse.Create(sequence/2,ground,grip);
            Physics.SyncTransforms();
            trial=new TerrainTrial(woman?female:male,sequence/2);
            trial.actor.GetComponent<AxisGroundPass>().finishManualPose=true;
            focus=trial.actor.transform.position+Vector3.up*.85f;delay=0;
        }
        void LateUpdate(){
            if(trial==null)return;
            trial.Tick(Time.deltaTime);
            var p=trial.actor.Rig.Joint(0).position;
            focus=Vector3.Lerp(focus,p+Vector3.up*.11f,1-Exp(-12*Time.deltaTime));
            var dir=Quaternion.Euler(-16,azimuth,0)*Vector3.forward;
            view.transform.position=focus+dir*4.9f;view.transform.LookAt(focus);view.fieldOfView=33;
            if(autoplay&&((trial.Stage==4&&(delay+=Time.deltaTime)>1.2f)||trial.TimeInTrial>18))Show(sequence+1);
        }
        // Face and body run later in LateUpdate. Use the existing final pass for this manual driver.
        void OnGUI(){
            if(trial==null)return;
            var old=GUI.matrix;float scale=Min(Screen.width/1250f,Screen.height/730f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            GUI.Box(new Rect(0,0,w,64),"");
            GUI.Label(new Rect(28,10,1010,44),$"SENGINE    /    TERRAIN         {(sequence%2==0?"Female":"Male")}    ·    {TerrainCourse.Names[sequence/2]}         {States[trial.Stage]}");
            if(GUI.Button(new Rect(w-200,12,175,40),autoplay?"Auto cycle on":"Auto cycle off"))autoplay=!autoplay;
            GUILayout.BeginArea(new Rect((w-1210)/2,h-80,1210,70),GUI.skin.box);GUILayout.BeginHorizontal();
            bool Btn(string t,float width=100)=>GUILayout.Button(t,GUILayout.Width(width),GUILayout.Height(42));
            if(Btn("Female"))Show(sequence&~1);
            if(Btn("Male"))Show(sequence|1);
            for(int j=0;j<5;j++)if(Btn(TerrainCourse.Names[j],126))Show(2*j+sequence%2);
            if(Btn("Replay"))Show(sequence);
            if(Btn("Rotate L"))azimuth-=30;
            if(Btn("Rotate R"))azimuth+=30;
            GUILayout.EndHorizontal();GUILayout.EndArea();GUI.matrix=old;
        }
    }
}
