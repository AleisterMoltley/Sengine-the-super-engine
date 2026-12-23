using UnityEngine;
namespace Axis75.Gameplay {
    [DefaultExecutionOrder(170)]
    public sealed class RecoveryLab:MonoBehaviour {
        public AxisImpactRig female,male;
        public Camera view;
        public int sequence;
        public bool autoplay=true;
        public AxisImpactRig Actor{get;private set;}
        float delay,angle=-61;
        public float tempo=1;
        public static string[] Names={"Prone","Supine","Left side","Right side"};
        void Start(){Show(sequence);}
        public void Show(int index){
            if(Actor&&Actor.Ready)Actor.Life.ResetLife();
            sequence=(index+8)%8;bool woman=sequence%2==0;
            Actor=woman?female:male;female.gameObject.SetActive(woman);male.gameObject.SetActive(!woman);
            Actor.Build();Actor.Rig.playAutomatically=true;Actor.riseSpeed=tempo;
            Actor.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            Actor.Life.ResetLife();Actor.PreviewGetUp((RestPose)(sequence/2));
            delay=0;
        }
        void LateUpdate(){
            if(!Actor)return;
            Actor.riseSpeed=tempo;
            if(autoplay&&!Actor.Busy&&(delay+=Time.deltaTime)>.85f)Show(sequence+1);
            var p=Actor.Rig.Joint(0).position;
            float stand=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,.9f,p.y));
            Vector3 at=new Vector3(p.x*.62f,Mathf.Lerp(.48f,.9f,stand),p.z*.65f);
            var dir=Quaternion.Euler(-Mathf.Lerp(24,7,stand),angle,0)*Vector3.forward;
            view.transform.position=at+dir*4.25f;view.transform.LookAt(at);
            view.fieldOfView=Mathf.Lerp(25,33,stand);
        }
        void OnGUI(){
            if(!Actor)return;
            var old=GUI.matrix;float scale=Mathf.Min(Screen.width/1250f,Screen.height/730f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            GUI.Box(new Rect(0,0,w,64),"");
            GUI.Label(new Rect(28,10,1010,44),$"SENGINE    /    RECOVERY         {(Actor==female?"Female":"Male")}    ·    {Names[sequence/2]}         {(Actor.GettingUp?$"Getting up   {Actor.RiseProgress:P0}":"Standing")}");
            if(GUI.Button(new Rect(w-200,12,175,40),autoplay?"Auto cycle on":"Auto cycle off"))autoplay=!autoplay;
            GUILayout.BeginArea(new Rect((w-1210)/2,h-80,1210,70),GUI.skin.box);GUILayout.BeginHorizontal();
            bool Btn(string t,float width=99)=>GUILayout.Button(t,GUILayout.Width(width),GUILayout.Height(42));
            if(Btn("Female"))Show(sequence&~1);
            if(Btn("Male"))Show(sequence|1);
            for(int j=0;j<4;j++)if(Btn(Names[j]))Show(2*j+sequence%2);
            if(Btn("Replay"))Show(sequence);
            if(Btn("Rotate L"))angle-=30;
            if(Btn("Rotate R"))angle+=30;
            if(Btn(tempo<.9f?"Slow motion":"Real time",143))tempo=tempo<.9f?1:.55f;
            GUILayout.EndHorizontal();GUILayout.EndArea();GUI.matrix=old;
        }
    }
}
