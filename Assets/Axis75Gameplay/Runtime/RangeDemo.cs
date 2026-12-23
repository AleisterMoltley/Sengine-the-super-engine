using UnityEngine;
using Axis75.Motion;
using static UnityEngine.Mathf;
namespace Axis75.Gameplay {
    [DefaultExecutionOrder(86)]
    public sealed class RangeDemo:MonoBehaviour {
        public ArsenalPlayer actor;
        public FlightDisplay display;
        public Camera viewer;
        public Damageable drone,wing;
        public Transform rotor,sideRotor;
        public ArsenalPickup pickup;
        public bool cycle=true;
        public int first=31;
        public const int Frames=600;
        public float Damage{get;private set;}
        public float DamageTime{get;private set;}
        public float PickupTime{get;private set;}
        public float ReloadTime{get;private set;}
        public float DownTime{get;private set;}
        public float PickupCount{get;private set;}
        public int Shots{get;private set;}
        public int Impacts{get;private set;}
        public int Defeats{get;private set;}
        public int Frame{get;private set;}
        public int Mode{get;private set;}
        public float Speed{get;private set;}
        public float Crouch{get;private set;}
        public float Travel{get;private set;}
        public Vector3 Aim{get;private set;}
        public float Yaw{get;private set;}
        public float Elevation{get;private set;}
        public float Field{get;private set;}
        public float Distance=>5.3f;
        [System.NonSerialized] public int[] StateHits=new int[4],StateShots=new int[4];
        public int Reloads{get;private set;}
        public float AreaDamage{get;private set;}
        public float TotalDamage{get;private set;}
        bool initialized,showInventory,trigger;
        int manualMode;
        float age,phase,accum,targetAge;
        float downAt=-10;
        AxisRig rig;
        Vector3 home;
        const float dt=1f/60;
        static float Ramp(float a,float b,float value)=>SmoothStep(0,1,InverseLerp(a,b,value));
        public void Setup(bool visual){
            if(initialized)return;
            home=actor.transform.position;
            actor.automaticStep=false;actor.Initialize();actor.Motion.standingPose=false;
            rig=actor.GetComponent<AxisRig>();rig.playAutomatically=false;
            display.manual=true;display.Setup(visual);
            actor.Projectiles.Damage+=Report;
            actor.Projectiles.Impact+=Hit;
            actor.Fired+=Shot;actor.Collected+=Collected;actor.Reloaded+=Loaded;
            initialized=true;
        }
        void OnDestroy(){
            if(!actor||!initialized)return;
            actor.Projectiles.Damage-=Report;actor.Projectiles.Impact-=Hit;
            actor.Fired-=Shot;actor.Collected-=Collected;actor.Reloaded-=Loaded;
        }
        void Hit(Contact h){Impacts++;}
        void Report(HitReport h){
            if(h.target==wing){AreaDamage+=h.Total;return;}
            if(h.target!=drone)return;
            if(DamageTime<.92f)Damage=0;
            Damage+=h.Total;DamageTime=1;TotalDamage+=h.Total;
            StateHits[Mode]++;
            if(h.destroyed){Defeats++;downAt=age;DownTime=1;}
        }
        void Shot(int id,Vector3 start){Shots++;StateShots[Mode]++;}
        void Collected(int id,int n){PickupTime=1;PickupCount=n;}
        void Loaded(int id,int n){ReloadTime=1;Reloads++;}
        void Start(){Setup(true);Begin(first);}
        public void Begin(int id){
            actor.CancelReload();actor.ReleaseTrigger();actor.Equip(id);actor.Projectiles.Clear();display.Clear();
            actor.Motion.aim=1;actor.Motion.recoil=1;actor.Motion.pitch=0;actor.Motion.yaw=0;
            Shots=Impacts=Defeats=Frame=Reloads=0;
            for(int i=0;i<StateHits.Length;i++){StateHits[i]=0;StateShots[i]=0;}
            downAt=-10;age=targetAge=Travel=Speed=Crouch=phase=0;
            Damage=DamageTime=ReloadTime=DownTime=PickupTime=PickupCount=AreaDamage=TotalDamage=0;
            drone.ResetLife();wing.ResetLife();pickup.quantity=Max(1,actor.Current.capacity/2);
            pickup.gameObject.SetActive(true);pickup.transform.position=home+new Vector3(-.26f,.26f,2.52f);
            actor.transform.position=home;
            for(int i=0;i<35;i++){rig.speed=cycle?1.4f:0;rig.crouch=0;rig.Sample(0,0,rig.speed);actor.Motion.Step(dt);}
        }
        void Update(){
            if(showInventory)return;
            accum+=Min(.2f,Time.deltaTime);
            while(accum+.000001f>=dt){accum-=dt;if(cycle&&Frame>=Frames)Begin(actor.Inventory.Next(1));Advance();}
        }
        public void Advance(){
            float t=Frame*dt;
            age+=dt;
            Mode=cycle?(Frame<195?0:Frame<390?1:2):manualMode;
            DamageTime=Max(0,DamageTime-dt*1.6f);PickupTime=Max(0,PickupTime-dt);ReloadTime=Max(0,ReloadTime-dt*1.6f);
            DownTime=Max(0,DownTime-dt*1.28f);
            if(drone.Down&&age-downAt>.86f){drone.ResetLife();wing.ResetLife();targetAge=0;}
            targetAge+=dt;
            float walk=cycle?Ramp(2.98f,3.54f,t):Mode==1?1:0;
            float stop=cycle?Ramp(6.11f,6.63f,t):Mode==2||Mode==3?1:0;
            Speed=(1.4f+2.4f*walk)*(1-stop);
            Crouch=cycle?Ramp(6.23f,6.95f,t):Mode==2?1:0;
            Travel+=Speed*dt;
            actor.transform.position=home+Vector3.forward*Travel;
            rig.speed=Speed;rig.crouch=Crouch;
            if(Speed>.001f)phase=Repeat(phase+dt*AxisRig.Frequency(Speed),1);
            rig.Sample(phase,age,Speed,Crouch);
            var pos=actor.transform.position;
            var d=pos+new Vector3(.045f*Sin(2*age),1.314f+.065f*Sin(3*age),4.34f+.133f*Sin(1.7f*age));
            drone.transform.position=d;
            bool extra=actor.Current.blast>0;
            wing.gameObject.SetActive(extra);
            wing.transform.position=d+new Vector3(1.27f,.225f,-.57f);
            rotor.localRotation=Quaternion.Euler(0,0,age*41);
            sideRotor.localRotation=Quaternion.Euler(0,0,-age*52);
            drone.transform.localScale=Vector3.one*(drone.Down?Max(.05f,1-Ramp(0,.35f,age-downAt)):Lerp(.2f,1,Ramp(0,.18f,targetAge)));
            pickup.transform.rotation=Quaternion.Euler(0,age*112,0);
            if(pickup.gameObject.activeSelf&&Travel>2.34f)pickup.Collect(actor);
            actor.aimTarget=drone.transform;actor.Motion.aim=1;
            actor.Motion.pitch=Atan2(d.y-pos.y-1.426f+.27f*Crouch+.054f*walk,3.66f)*Rad2Deg;
            actor.Motion.yaw=-.85f+.6f*Sin(2*age);
            Physics.SyncTransforms();
            if(cycle){
                var p=actor.Current;
                int f=Mode==0?Frame:Mode==1?Frame-195:Frame-390;
                int start=Mode==2?(p.capacity==1?39:46):32;
                bool volley=f>=start&&f<start+(p.automatic?32:1);
                if(p.capacity>2&&!p.automatic&&p.kind!=RoundKind.Pulse&&f==start+36)volley=true;
                if(Mode==2&&p.capacity>2&&f>=119&&f<119+(p.automatic?26:1))volley=true;
                actor.SetTrigger(volley&&!drone.Down);
                if(actor.Inventory.Current.loaded==0&&!actor.Motion.Reloading)actor.Reload();
                if(Mode==1&&f==72&&actor.Inventory.Current.loaded>0)actor.Reload();
            }
            actor.Tick(dt);display.Tick(dt);
            float duck=Ramp(6.3f,7.22f,t);
            float progress=Clamp01(t/10);
            Yaw=139-9*Sin(PI*progress)+3*duck;
            Elevation=6+3*Sin(PI*progress);
            Field=2.93f-.075f*duck;
            Aim=pos+new Vector3(.0f,.801f-.058f*duck,1.866f);
            var axis=Quaternion.Euler(-Elevation,Yaw,0)*Vector3.forward;
            viewer.transform.position=Aim+axis*Distance;viewer.transform.LookAt(Aim,Vector3.up);
            viewer.fieldOfView=2*Atan(Field/(2*Distance))*Rad2Deg;
            Frame++;
        }
        void Manual(int mode){cycle=false;manualMode=mode;trigger=false;actor.ReleaseTrigger();}
        void Select(int id){if(actor.Inventory.Get(id).owned){showInventory=false;Begin(id);}}
        void OnGUI(){
            if(!initialized)return;
            var m=GUI.matrix;float scale=Min(Screen.width/1200f,Screen.height/700f);GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            var slot=actor.Inventory.Current;
            GUI.Box(new Rect(0,0,w,64),"");
            GUI.Label(new Rect(25,6,350,48),$"AXIS 75    /    A{slot.id:00}    {actor.Current.title}");
            GUI.Label(new Rect(w*.35f,6,370,48),$"Magazin   {slot.loaded} / {actor.Current.capacity}       Reserve   {slot.reserve}       {(actor.Motion.Reloading?"Lädt …":"")}");
            GUI.Label(new Rect(w-356,6,350,48),$"Schild   {CeilToInt(drone.Shield)}      TP   {CeilToInt(drone.Health)}     Treffer   {RoundToInt(TotalDamage)}");
            if(DamageTime>0||drone.Down){
                var pt=viewer.WorldToScreenPoint(drone.transform.position+Vector3.up*.71f);
                GUI.Label(new Rect(pt.x/scale-30,h-pt.y/scale-12,195,30),drone.Down?"ZIEL AUS":$"−{Damage:F0} TP + Schild");
            }
            if(PickupTime>0)GUI.Label(new Rect(w*.5f-80,h-132,210,35),$"+{PickupCount} Reserve");
            GUILayout.BeginArea(new Rect((w-1160)/2,h-72,1160,54),GUI.skin.box);GUILayout.BeginHorizontal();
            bool Btn(string label,float width)=>GUILayout.Button(label,GUILayout.Height(39),GUILayout.Width(width));
            if(Btn("‹",48))Select(actor.Inventory.Next(-1));
            if(Btn("Inventar",123))showInventory=!showInventory;
            if(Btn("›",48))Select(actor.Inventory.Next(1));
            if(Btn(cycle?"Auto  ●":"Auto",111)){cycle=!cycle;ManualOrStart();}
            if(Btn("Gehen",115))Manual(0);if(Btn("Laufen",115))Manual(1);if(Btn("Hocke",115))Manual(2);if(Btn("Stand",106))Manual(3);
            bool on=GUILayout.RepeatButton("Feuern",GUILayout.Height(39),GUILayout.Width(142));
            if(on&&cycle)Manual(Mode);
            if(on!=trigger){trigger=on;actor.SetTrigger(on);}
            if(Btn("Nachladen",139)){if(cycle)Manual(Mode);actor.Reload();}
            GUILayout.EndHorizontal();GUILayout.EndArea();
            if(showInventory){
                GUI.Box(new Rect((w-1140)/2,70,1140,536),"INVENTAR   /   Magazin und Reserve");
                for(int k=0;k<36;k++){
                    var a=actor.Inventory.Get(k+1);
                    GUI.enabled=a.owned;
                    if(GUI.Button(new Rect((w-1118)/2+(k%4)*280,105+(k/4)*54,275,50),
                      $"A{k+1:00}    {actor.catalog.Find(k+1).title}     {a.loaded}  |  {a.reserve}"))Select(k+1);
                }
                GUI.enabled=true;
            }
            GUI.matrix=m;
        }
        void ManualOrStart(){if(cycle)Begin(actor.Inventory.Selected);else Manual(Mode);}
    }
}
