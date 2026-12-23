using UnityEngine;
using Axis75.Animals;
using static UnityEngine.Mathf;

namespace Axis75.Gameplay {
    [DefaultExecutionOrder(85)]
    public sealed class AnimalJumpLab:MonoBehaviour {
        public AnimalRig dog,cat;
        public Camera view;
        public Material ground;
        public bool autoplay=true,slow=true,compact,dense;
        [Range(0,9)] public int sequence;
        GameObject course;
        PhysicsMaterial grip;
        AnimalJumpTrial trial;
        Vector3 focus;
        float rotation,settled,zoom=1;
        void Start(){grip=TerrainCourse.Traction();Show(sequence);}
        void Clear(){
            if(trial!=null&&trial.actor){
                trial.actor.CancelFall();
                if(trial.actor.TryGetComponent<PawGroundPass>(out var pass))pass.finishManualPose=false;
            }
            trial=null;
            if(course){course.SetActive(false);Destroy(course);}
        }
        void OnDestroy(){Clear();if(grip)Destroy(grip);}
        public void Show(int index){
            Clear();sequence=(index%10+10)%10;
            var shape=AnimalJumpTrial.Shape(sequence);
            bool feline=shape.species==Species.Cat;
            dog.gameObject.SetActive(!feline);cat.gameObject.SetActive(feline);
            var r=feline?cat:dog;
            r.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            var groom=r.GetComponent<Groom>();
            groom.volume=.45f;
            r.Configure(shape);
            if(dense)AnimalJumpTrial.DenseCoat(groom);
            course=AnimalJumpTrial.Course(sequence,ground,grip,compact);
            Physics.SyncTransforms();
            trial=new AnimalJumpTrial(r);
            settled=0;
            focus=r.transform.position+Vector3.up*(r.Withers*.64f);
        }
        void LateUpdate(){
            if(trial==null)return;
            var r=trial.actor;
            float dt=Min(.034f,Time.deltaTime*(slow?.5f:1));
            trial.Tick(dt);
            if(r.TryGetComponent<PawGroundPass>(out var pass))pass.finishManualPose=true;
            if(trial.Done)settled+=Time.deltaTime;
            if(autoplay&&settled>.85f){Show(sequence+1);return;}
            Vector3 center=(r.Joint(0).position+r.Joint(3).position)*.5f+
                (Vector3.forward*.09f-Vector3.up*.12f)*r.Withers;
            focus=Vector3.Lerp(focus,center,1-Exp(-23*dt));
            var dir=Quaternion.Euler(-17,(sequence%2==0?100:76)+rotation,0)*Vector3.forward;
            view.transform.position=focus+dir*(r.Withers*6*zoom);
            view.transform.LookAt(focus);view.fieldOfView=31;view.nearClipPlane=.03f;
        }
        void OnGUI(){
            if(trial==null)return;
            var old=GUI.matrix;float scale=Min(Screen.width/1250f,Screen.height/730f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            GUI.Box(new Rect(0,0,w,64),"");
            var r=trial.actor;
            var names=AnimalJumpTrial.Profiles;
            int pair=sequence/2;
            string state=trial.Done?"Standing":r.Jumping?r.JumpStage.ToString():"Approach";
            GUI.Label(new Rect(24,16,996,36),$"SENGINE    /    STEP JUMPS       {names[pair]}    ·    {r.Withers*100:F0} cm      {(sequence%2==0?"Up":"Down")}    ·    {AnimalJumpTrial.Rise(pair,compact)*100:F1} × {AnimalJumpTrial.Tread(pair,compact)*100:F0} cm      {state}       {trial.Count} / 3 landed");
            if(GUI.Button(new Rect(w-200,12,175,40),autoplay?"Auto cycle on":"Auto cycle off"))autoplay=!autoplay;
            GUILayout.BeginArea(new Rect((w-1210)/2,68,1210,60));GUILayout.BeginHorizontal();
            bool Btn(string t,float width=100)=>GUILayout.Button(t,GUILayout.Width(width),GUILayout.Height(42));
            for(int j=0;j<names.Length;j++)if(Btn(names[j],173))Show(2*j+sequence%2);
            if(Btn("Up"))Show(sequence&~1);
            if(Btn("Down"))Show(sequence|1);
            if(Btn("Replay"))Show(sequence);
            GUILayout.EndHorizontal();GUILayout.EndArea();
            GUILayout.BeginArea(new Rect((w-965)/2,h-72,965,65),GUI.skin.box);GUILayout.BeginHorizontal();
            GUI.enabled=pair<2;
            if(Btn(compact&&pair<2?"Compact stairs":"Standard stairs",152)){compact=!compact;Show(sequence);}
            GUI.enabled=true;
            if(Btn(dense?"Max coat":"Profile coat",152)){dense=!dense;Show(sequence);}
            if(Btn(slow?"Speed  0.5x":"Speed  1x",145))slow=!slow;
            if(Btn("Rotate L"))rotation-=30;
            if(Btn("Rotate R"))rotation+=30;
            if(Btn("Closer"))zoom=Max(.5f,zoom-.1f);
            if(Btn("Wider"))zoom=Min(2,zoom+.1f);
            GUILayout.EndHorizontal();GUILayout.EndArea();GUI.matrix=old;
        }
    }
}
