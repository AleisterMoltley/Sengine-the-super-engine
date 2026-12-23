using UnityEngine;
using static UnityEngine.Mathf;
namespace Axis75.Gameplay {
    [DefaultExecutionOrder(165)]
    public sealed class ImpactLab:MonoBehaviour {
        public AxisImpactRig female,male;
        public Camera view;
        public Transform marker;
        public bool autoplay=true;
        public int sequence;
        public AxisImpactRig Actor{get;private set;}
        public int Mode{get;private set;}
        public float Clock{get;private set;}
        public BodyZone Selected{get;private set;}=BodyZone.LeftUpperArm;
        public Vector3 Direction{get;private set;}
        public static readonly string[] Names={"—","Becken","Bauch","Brustkorb","Kopf","Oberarm L","Unterarm L","Hand L","Oberarm R","Unterarm R","Hand R","Oberschenkel L","Unterschenkel L","Fuß L","Oberschenkel R","Unterschenkel R","Fuß R","Hals","Schulter L","Schulter R"};
        public static readonly string[] Modes={"Gehen","Laufen","Hocke","Stand"};
        public static readonly BodyZone[] First={BodyZone.LeftUpperArm,BodyZone.RightShoulder,BodyZone.RightThigh,BodyZone.LeftForearm,BodyZone.Chest,BodyZone.Abdomen};
        public static readonly BodyZone[] Second={BodyZone.Chest,BodyZone.LeftShoulder,BodyZone.RightShoulder,BodyZone.Pelvis,BodyZone.LeftUpperArm,BodyZone.Chest};
        float phase;int stage;Vector3 localMarker;HitVolume active;
        bool flip;
        public static Vector3 Force(int seq,bool second){
            var v=(seq%2==0?1:-1)*new Vector3(.84f,0,.03f);
            return (second?v+Vector3.back*(seq>=4?1.3f:.4f):v+Vector3.back*.64f).normalized;
        }
        void Start(){Begin(sequence);}
        public void Begin(int n){
            sequence=(n+6)%6;
            Select(sequence%2==0,sequence/2);
            Selected=First[sequence];
        }
        public void Select(bool woman,int mode){
            if(Actor&&Actor.Ready)Actor.Life.ResetLife();
            Actor=woman?female:male;Mode=mode;
            female.gameObject.SetActive(woman);male.gameObject.SetActive(!woman);
            Actor.Build();Actor.Life.ResetLife();Actor.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            Actor.Rig.playAutomatically=false;
            Clock=0;stage=0;phase=.17f;marker.gameObject.SetActive(false);active=null;
            Pose(0);
        }
        void Pose(float dt){
            float speed=Mode==0?1.4f:Mode==1?3.8f:0;
            if(Actor.Busy)return;
            var rig=Actor.Rig;
            Actor.transform.position+=Vector3.forward*speed*dt;
            rig.speed=speed;rig.crouch=Mode==2?1:0;
            phase=Repeat(phase+dt*AxisRig.Frequency(speed),1);
            rig.Sample(phase,Clock,speed,rig.crouch);
        }
        public void Strike(BodyZone z,Vector3 direction,bool drop){
            if(Actor.Busy)return;
            Selected=z;Direction=direction.normalized;
            active=Actor.Volume(z);
            var point=active.Center-Direction*active.shape.radius*active.transform.lossyScale.x*.85f;
            localMarker=active.transform.InverseTransformPoint(point);
            Actor.Life.Apply(drop?500:23,0,point,null,false,z,Direction);
        }
        void Update(){
            if(!Actor)return;
            float dt=Min(Time.deltaTime,.1f);Clock+=dt;
            if(autoplay&&Clock>4.5f){Begin(sequence+1);return;}
            Pose(dt);
        }
        void LateUpdate(){
            if(!Actor)return;
            if(autoplay){
                if(stage==0&&Clock>=.68f){Strike(First[sequence],Force(sequence,false),false);stage++;}
                if(stage==1&&Clock>=2f){Strike(Second[sequence],Force(sequence,true),true);stage++;}
            }
            marker.gameObject.SetActive(active&&Actor.SinceHit<.48f);
            if(active)marker.position=active.transform.TransformPoint(localMarker);
            var center=Actor.Rig.Joint(0).position;
            float drop=Actor.GettingUp?Clamp01(1-Actor.RiseProgress*1.1f):Actor.Falling?SmoothStep(0,1,Clamp01(Actor.SinceHit*1.1f)):0;
            Vector3 at=new Vector3(center.x,Lerp(Mode==2?.70f:.87f,.21f,drop),center.z);
            view.transform.position=at+new Vector3(Actor==female?-2.65f:2.65f,1.08f+drop,3.8f);
            view.transform.LookAt(at);
        }
        void OnGUI(){
            if(!Actor||!Actor.Ready)return;
            var old=GUI.matrix;float s=Min(Screen.width/1250f,Screen.height/730f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
            float w=Screen.width/s,h=Screen.height/s;
            GUI.Box(new Rect(0,0,w,60),"");
            GUI.Label(new Rect(24,7,990,45),$"AXIS 75    /   Trefferreaktionen         {(Actor==female?"Weiblich":"Männlich")}     ·     {Modes[Mode]}       /       {Names[(int)Actor.LastZone]}      ·      {Actor.Life.Health:F0} TP       /       {(Actor.GettingUp?"Aufstehen":Actor.Falling?"Ragdoll":Actor.SinceHit<.7f?"Reaktion":"Animation")}");
            if(GUI.Button(new Rect(w-214,10,186,40),autoplay?"Automatik an":"Automatik aus")){autoplay=!autoplay;if(autoplay)Begin(sequence);}
            if(Actor.Falling&&GUI.Button(new Rect(w-245,75,216,44),"Wiederbeleben & aufstehen")){
                autoplay=false;Actor.TryGetUp(true);
            }
            GUI.Box(new Rect(18,76,210,503),"TREFFERZONE");
            for(int i=1;i<=19;i++){
                GUI.backgroundColor=(int)Selected==i?Color.cyan:Color.white;
                if(GUI.Button(new Rect(28,100+(i-1)*25,190,24),Names[i])){
                    autoplay=false;Selected=(BodyZone)i;
                }
            }
            GUI.backgroundColor=Color.white;
            GUILayout.BeginArea(new Rect((w-1230)/2,h-77,1230,65),GUI.skin.box);GUILayout.BeginHorizontal();
            bool Btn(string t,float width)=>GUILayout.Button(t,GUILayout.Width(width),GUILayout.Height(42));
            if(Btn("Weiblich",93)){autoplay=false;Select(true,Mode);}
            if(Btn("Männlich",93)){autoplay=false;Select(false,Mode);}
            for(int j=0;j<4;j++)if(Btn(Modes[j],86)){autoplay=false;Select(Actor==female,j);}
            if(Btn(flip?"Von rechts":"Von links",118)){autoplay=false;flip=!flip;}
            if(Btn("Reaktion",117)){autoplay=false;Strike(Selected,Force(flip?1:0,false),false);}
            if(Btn("Ragdoll",113)){autoplay=false;Strike(Selected,Force(flip?1:0,true),true);}
            if(Btn("Zurücksetzen",151)){autoplay=false;Select(Actor==female,Mode);}
            GUILayout.EndHorizontal();GUILayout.EndArea();GUI.matrix=old;
        }
    }
}
