using UnityEngine;
using Axis75.Animals;
using static UnityEngine.Mathf;

namespace Axis75.Gameplay {
    [DefaultExecutionOrder(85)]
    public sealed class AnimalFallLab:MonoBehaviour {
        public AnimalRig dog,cat;
        public Camera view;
        public Material ground;
        public bool autoplay=true;
        public bool petSteps;
        readonly string[][] choices={AnimalStairProfiles.Names(Species.Dog),AnimalStairProfiles.Names(Species.Cat)};
        readonly int[] selection={0,0};
        float stepSize;
        void SelectProfile(int direction){
            int s=sequence%2,count=choices[s].Length;
            selection[s]=(selection[s]+direction+count)%count;
            Clear();
            var actor=s==0?dog:cat;
            actor.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            actor.Configure(AnimalStairProfiles.Get(choices[s][selection[s]]));
            Show(sequence);
        }
        [Range(0,9)] public int sequence;
        GameObject course;
        PhysicsMaterial grip;
        AnimalFallTrial trial;
        Vector3 focus;
        float azimuth=84,settled,down;
        static readonly string[] states={"Trot","Fall","Get up","Standing"};
        void Start(){grip=TerrainCourse.Traction();Show(sequence);}
        void Clear(){
            if(trial!=null&&trial.actor){
                trial.actor.CancelFall();
                if(trial.actor.TryGetComponent<PawGroundPass>(out var pass))pass.finishManualPose=false;
            }
            trial=null;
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
            stepSize=petSteps?AnimalStairProfiles.PetStep(feline?cat:dog):TerrainCourse.Rise;
            if(sequence>=6)AnimalStairProfiles.SetHeight(course,stepSize);
            Physics.SyncTransforms();
            trial=new AnimalFallTrial(feline?cat:dog,sequence/2);
            settled=down=0;
            focus=trial.actor.transform.position+Vector3.up*(trial.actor.Withers*.64f);
        }
        void LateUpdate(){
            if(trial==null)return;
            var r=trial.actor;
            float dt=Time.deltaTime;
            trial.Tick(dt);
            if(r.TryGetComponent<PawGroundPass>(out var pass))pass.finishManualPose=true;
            if(trial.Stage==3)settled+=dt;
            if(autoplay&&settled>1.3f){Show(sequence+1);return;}
            down=Lerp(down,r.Falling?1:r.GettingUp?1-r.RiseProgress:0,1-Exp(-6*dt));
            Vector3 center=(r.Joint(0).position+r.Joint(3).position)*.5f+
                Vector3.up*(r.Withers*(-.11f+.25f*down));
            focus=Vector3.Lerp(focus,center,1-Exp(-23*dt));
            var dir=Quaternion.Euler(-14-13*down,azimuth,0)*Vector3.forward;
            view.transform.position=focus+dir*(r.Withers*5.7f*Max(1,r.Frame.a.back/(1.27f*r.Frame.h)));
            view.transform.LookAt(focus);view.fieldOfView=29;view.nearClipPlane=.04f;
        }
        void OnGUI(){
            if(trial==null)return;
            var old=GUI.matrix;float scale=Min(Screen.width/1250f,Screen.height/730f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            GUI.Box(new Rect(0,0,w,64),"");
            var r=trial.actor;
            GUI.Label(new Rect(28,10,1010,44),$"SENGINE    /    ANIMAL RECOVERY         {(sequence%2==0?"Dog":"Cat")}    ·    {TerrainCourse.Names[sequence/2]}         {states[trial.Stage]}       {(trial.Stage>=2?r.RiseFrom.ToString():"")}");
            if(GUI.Button(new Rect(w-200,12,175,40),autoplay?"Auto cycle on":"Auto cycle off"))autoplay=!autoplay;
            GUI.Box(new Rect(0,64,w,50),"");
            if(GUI.Button(new Rect(23,70,94,34),"Previous"))SelectProfile(-1);
            if(GUI.Button(new Rect(409,70,94,34),"Next"))SelectProfile(1);
            int species=sequence%2;
            GUI.Label(new Rect(127,75,278,36),$"{choices[species][selection[species]]}   ·   {r.Withers*100:F0} cm");
            if(sequence>=6){
                if(GUI.Button(new Rect(540,70,206,34),petSteps?"Use standard stairs":"Use lower pet stairs")){
                    petSteps=!petSteps;Show(sequence);
                }
                GUI.Label(new Rect(763,75,446,36),$"{stepSize*100:F2} cm rise     {(trial.Stage==0?r.GroundState.ToString():"")}");
            }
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
