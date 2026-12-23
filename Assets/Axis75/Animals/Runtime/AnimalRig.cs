using UnityEngine;
using System;
using static UnityEngine.Mathf;

namespace Axis75.Animals
{
    public enum AnimalGait { Idle, Walk, Trot, Gallop, Sniff }

    /// <summary>Procedural quadruped. Root motion is owned by the game. Local +Z points forward.</summary>
    [DisallowMultipleComponent,DefaultExecutionOrder(80)]
    public sealed partial class AnimalRig : MonoBehaviour
    {
        [SerializeField,HideInInspector] AnimalShape shape;
        [SerializeField,HideInInspector] Transform[] bones;
        [SerializeField,HideInInspector] SkinnedMeshRenderer body;
        [SerializeField,HideInInspector] bool lightweight;
        public bool automatic=true;
        public AnimalGait gait;
        [Range(.05f,2.5f)] public float tempo=1;
        public bool driveBySpeed;
        [Min(0)] public float speed;
        [Range(-65,65)] public float lookYaw;
        [Range(-35,35)] public float lookPitch;
        public Transform lookAt;
        [Range(0,1)] public float wag=.5f,jaw;
        public bool terrainIK;
        public LayerMask terrain=1;
        [NonSerialized] AnimalFrame frame;
        [NonSerialized] Mesh ownedMesh;
        [NonSerialized] Material ownedMat;
        [NonSerialized] Texture2D ownedTexture;
        [NonSerialized] float clock,cycle,move,trot,run,sniff,velocity;
        readonly Vector3[] targets=new Vector3[4],normals=new Vector3[4];
        readonly float[] swings=new float[4];
        public AnimalShape Profile=>shape?.Copy();
        public bool Lightweight=>lightweight;
        public SkinnedMeshRenderer Body=>body;
        public Transform Joint(int i)=>bones[i];
        public Transform FindJoint(string jointName){foreach(var bone in bones)if(bone.name==jointName)return bone;return null;}
        public AnimalFrame Frame=>frame??(frame=new AnimalFrame(shape));
        public static AnimalRig Create(AnimalShape profile,Material template=null,bool lite=false){
            var root=new GameObject("Axis "+profile.species);
            var rig=root.AddComponent<AnimalRig>();
            try{rig.Configure(profile,template,lite);return rig;}
            catch{Release(root);throw;}
        }
        static void Release(UnityEngine.Object item){
            if(!item)return;
            if(Application.isPlaying)Destroy(item);else DestroyImmediate(item);
        }
        void DisposeGenerated(){Release(ownedMesh);Release(ownedMat);Release(ownedTexture);ownedMesh=null;ownedMat=null;ownedTexture=null;}
        void OnDestroy()=>DisposeGenerated();
        // Only the editor calls this after promoting the generated resources to persistent assets.
        public void RetainAssets(){ownedMesh=null;ownedMat=null;ownedTexture=null;}
        public void Configure(AnimalShape profile,Material template=null,bool lite=false){
            CancelFall();ResetTerrain();
            if(profile==null)throw new ArgumentNullException(nameof(profile));
            if(!template&&body)template=body.sharedMaterial;
            // A serialized material keeps the selected Lit shader in stripped player builds.
            if(!template)template=Resources.Load<Material>("SengineAnimal");
            if(!template)throw new InvalidOperationException("Import SengineAnimal.mat or supply a Lit material.");
            var next=new AnimalFrame(profile);
            var generated=new AnimalMesh(next).Build(lite,out var palette);
            var material=new Material(template);
            material.name="Axis Coat";material.mainTexture=palette;material.color=Color.white;
            if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",.16f);
            if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",.16f);
            if(material.HasProperty("_Metallic"))material.SetFloat("_Metallic",0);
            DisposeGenerated();ownedMesh=generated;ownedMat=material;ownedTexture=palette;
            shape=next.a;frame=next;lightweight=lite;
            if(bones==null||bones.Length!=AnimalFrame.Count)bones=new Transform[AnimalFrame.Count];
            for(int i=0;i<bones.Length;i++){
                if(!bones[i])bones[i]=new GameObject(next.name[i]).transform;
                bones[i].SetParent(i==0?transform:bones[next.parent[i]],false);
            }
            if(!body){body=new GameObject("Skin").AddComponent<SkinnedMeshRenderer>();body.transform.SetParent(transform,false);}
            body.sharedMesh=generated;body.sharedMaterial=material;body.rootBone=bones[0];body.bones=bones;
            body.quality=SkinQuality.Bone4;body.localBounds=new Bounds(Vector3.zero,new Vector3(3.2f,4.6f,6f)*next.unit);
            ResetPose();
            var face=GetComponent<FaceRig>();if(!face)face=gameObject.AddComponent<FaceRig>();
            face.Setup(body,bones[6],bones[8],bones[9],bones[7],false);
            var hair=GetComponent<Groom>();if(!hair)hair=gameObject.AddComponent<Groom>();
            hair.lengthCm=shape.fluff<=0?0:.4f+8.8f*shape.fluff;hair.density=lite?.38f:.91f;hair.detailDistance=Max(1,shape.withers*6);
            hair.seed=shape.seed;hair.Rebuild();
        }
        public void ResetPose(){
            var f=Frame;
            for(int i=0;i<bones.Length;i++){
                Vector3 p=f.p[i]-(i==0?Vector3.zero:f.p[f.parent[i]]);
                bones[i].SetLocalPositionAndRotation(p*f.unit,Quaternion.identity);bones[i].localScale=Vector3.one;
            }
        }
        static float Sin01(float x)=>Sin(2*PI*x);
        static float Cos01(float x)=>Cos(2*PI*x);
        static float Ease(float a){a=Clamp01(a);return a*a*(3-2*a);}
        public float CycleDuration(AnimalGait action){
            var f=Frame;
            float reference=action==AnimalGait.Idle?4:action==AnimalGait.Sniff?3:action==AnimalGait.Walk?.84f:action==AnimalGait.Trot?.58f:.44f;
            return reference*(action==AnimalGait.Sniff||action==AnimalGait.Idle?1:Clamp(Sqrt(f.a.withers/.54f),.68f,1.3f));
        }
        float Reach(float trot,float run){
            var f=Frame;
            return Min(.68f*f.front,(.145f+.069f*trot+.045f*run)*Pow(f.a.legs,.77f));
        }
        float Support(float trot,float run)=>.63f-.14f*trot-.12f*run;
        public float TravelSpeed(AnimalGait action){
            if(action==AnimalGait.Idle||action==AnimalGait.Sniff)return 0;
            float t=action==AnimalGait.Walk?0:1,r=action==AnimalGait.Gallop?1:0;
            return 2*Reach(t,r)*Frame.unit/(Support(t,r)*CycleDuration(action));
        }
        void LateUpdate(){if(automatic&&body)Step(Time.deltaTime);}
        [Tooltip("Move the root with the gait on supported terrain. Leave off if your controller drives the root.")]
        public bool advanceWithGait;
        public void RestartGait(){
            ReleaseGround();
            history=false;cycle=clock=velocity=move=trot=run=sniff=jumpRetry=0;
        }
        public void Step(float dt){
            if(!float.IsFinite(dt)||dt<0)return;
            if(Jumping){StepJump(dt);return;}
            if(Busy){StepFall(dt);return;}
            dt=Max(0,dt);float k=1-Exp(-11*dt);
            float walk=TravelSpeed(AnimalGait.Walk),jog=TravelSpeed(AnimalGait.Trot),fast=TravelSpeed(AnimalGait.Gallop);
            float requested=driveBySpeed?Max(0,speed):TravelSpeed(gait)*tempo;
            velocity=Lerp(velocity,requested,k);
            jumpRetry=Max(0,jumpRetry-dt);
            if(advanceWithGait&&terrainIK&&AdvanceOnGround(transform.forward*(velocity*Abs(transform.lossyScale.y)*dt),dt)!=SupportState.Clear){
                if(CanAutoJump&&jumpRetry==0&&requested>.001f&&velocity>.001f&&
                   (GroundState==SupportState.Step||GroundState==SupportState.Edge)){
                    if(TryJumpStep())return;
                    jumpRetry=.15f;
                }
                velocity=0;
            }
            float m=driveBySpeed?Ease(velocity/(walk*.55f)):gait==AnimalGait.Idle||gait==AnimalGait.Sniff?0:1;
            if(advanceWithGait&&terrainIK&&GroundState!=SupportState.Clear)m=0;
            float t=driveBySpeed?Ease(InverseLerp(walk,jog,velocity)):gait==AnimalGait.Trot||gait==AnimalGait.Gallop?1:0;
            float r=driveBySpeed?Ease(InverseLerp(jog,fast,velocity)):gait==AnimalGait.Gallop?1:0;
            move=Lerp(move,m,k);trot=Lerp(trot,t,k);run=Lerp(run,r,k);sniff=Lerp(sniff,!driveBySpeed&&gait==AnimalGait.Sniff?1:0,k);
            float freq=velocity*Support(trot,run)/Max(.001f,2*Reach(trot,run)*Frame.unit*Max(.25f,move));
            cycle=Repeat(cycle+dt*Min(6f,freq),1);
            clock+=dt*tempo;
            Animate(cycle,clock*.25f,move,trot,run,sniff,dt);
        }
        /// <summary>Pose at the normalized cycle phase. Can be used to bake Generic clips.</summary>
        public void Sample(AnimalGait action,float phase)=>Sample(action,phase,0);
        public void Sample(AnimalGait action,float phase,float dt){
            if(Jumping){StepJump(Max(0,dt));return;}
            if(Busy){StepFall(Max(0,dt));return;}
            float m=action==AnimalGait.Idle||action==AnimalGait.Sniff?0:1;
            Animate(Repeat(phase,1),Repeat(phase,1),m,action==AnimalGait.Trot||action==AnimalGait.Gallop?1:0,action==AnimalGait.Gallop?1:0,action==AnimalGait.Sniff?1:0,Max(0,dt));
        }
        void Rotate(int i,float x,float y,float z)=>bones[i].localRotation=Quaternion.Euler(x,y,z);
        void Animate(float u,float time,float m,float t,float r,float nose,float dt){
            var f=Frame;var p=f.p;
            float rock=Sin01(u)*m,cat=f.cat?1:0,breathe=Sin01(time),inspect=nose*(.78f+.22f*Sin01(time*3));
            float bob=(-.026f*m+.012f*m*Cos01(2*u)+.033f*r*Sin01(u+.1f))*Min(1,f.a.legs);
            bones[0].localPosition=(p[0]+new Vector3(.016f*rock,bob+.005f*breathe*(1-m),0))*f.unit;
            Rotate(0,2.7f*r*Sin01(u),-3.1f*rock,-1.7f*rock);
            Rotate(1,2.4f*r*Sin01(u+.25f),(3+cat*2)*rock,0);
            Rotate(2,.68f*breathe*(1-m)-4*r*Sin01(u+.2f),2*rock,1.6f*rock);
            Rotate(3,.52f*breathe*(1-m)+1.4f*r*Cos01(u),2.1f*rock,1.8f*rock);
            float yaw=lookYaw,pitch=lookPitch;
            if(lookAt){
                var d=transform.InverseTransformDirection(lookAt.position-bones[4].position);
                yaw=Clamp(Atan2(d.x,d.z)*Rad2Deg,-65,65);
                pitch=Clamp(-Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Rad2Deg,-35,35);
            }
            float dip=inspect*Min(1,f.h*.88f);
            Rotate(4,17*dip+4*t,yaw*.2f,0);Rotate(5,18*dip+pitch*.28f+2.5f*Cos01(2*u)*m,yaw*.27f-2*rock,0);
            Rotate(6,pitch*.68f+23*dip-3*t-1.6f*breathe,yaw*.53f+6*Sin01(time)*(1-m)+inspect*9*Cos01(time*2),1.2f*Sin01(time));
            Rotate(7,15*jaw+(1-cat)*6*t,0,0);
            float blink=0;
            for(int i=0;i<2;i++){
                bones[8+i].localScale=new Vector3(1,1-.94f*blink,1);
                int s=i==0?-1:1;
                float twitch=Pow(Max(0,Sin01(time*2+.32f*i)),12);
                Rotate(10+2*i,4*m*Cos01(u*2)+7*twitch,9*s*twitch,s*2*rock);
                Rotate(11+2*i,(f.a.ears==EarForm.Drop?16:4)*Sin01(2*u-.13f)*m,0,s*4*twitch);
            }
            for(int i=0;i<10;i++){
                float delay=i*.046f;
                float wave=Lerp(Sin01(time*3-delay),Sin01(u-delay),m);
                float y=(1-cat*.53f)*(i==0?15:4)*wave*wag;
                Rotate(i+14,1.1f*m*Cos01(u-delay),y,0);
            }
            bool grounded=PrepareSupport(dt);
            float down=0;
            for(int j=0;j<4;j++){
                bool rear=j>=2;
                int side=j%2,k=rear?34+5*side:25+5*side;
                float shift=(rear?Lerp(.28f,.5f,t):0)+.5f*side;
                shift=Lerp(shift,rear?.49f+.115f*side:.115f*side,r);
                float phase=Repeat(u+shift,1),support=Support(t,r);
                if(grounded)phase=PawPhase(j,u,phase,support,dt);
                float swing=Clamp01((phase-support)/(1-support));
                float amount=Pow(Sin(PI*swing),2)*m;swings[j]=amount;
                float reach=Reach(t,r)*m;
                float forward=phase<support?reach*(1-2*phase/support):reach*(2*Ease(swing)-1);
                float lift=amount*(.086f+.044f*t+.047f*r)*Min(f.a.legs,1.2f);
                if(!rear)Rotate(k-1,-12*forward/Max(.17f,reach)*m,0,0);
                Vector3 goal=p[k+3]+new Vector3(0,lift,forward);
                Vector3 normal=transform.up;
                if(grounded)PlacePaw(j,lift,phase,swing,reach,support,m,dt,ref goal,ref normal);
                targets[j]=goal;normals[j]=normal;
            }
            // The shoulder girdle and hips can reach different treads. Pitch about
            // the hindquarters before solving the remaining common height constraint.
            if(grounded)Balance(dt);
            for(int j=0;j<4;j++){
                int k=(j<2?25:34)+5*(j%2);
                down=Max(down,Shortening(j,k,grounded));
            }
            if(grounded)down=Settle(down,dt);
            bones[0].localPosition-=Vector3.up*(Min(down,grounded?.58f:.15f)*f.unit);
            for(int j=0;j<4;j++){
                bool rear=j>=2;int k=(rear?34:25)+5*(j%2);
                if(grounded)FoldPastern(j,k);
                Vector3 target=targets[j]-pasterns[j]*(p[k+3]-p[k+2]);
                Solve(k,target,rear?Vector3.forward:Vector3.back,grounded&&f.a.legs<.70f?1:0);
                bones[k+2].rotation=transform.rotation*pasterns[j];
                bones[k+3].rotation=Quaternion.FromToRotation(transform.up,normals[j])*transform.rotation*Quaternion.Euler(swings[j]*11,0,0);
                if(rear)Rotate(k+4,-swings[j]*8,0,0);
            }
            if(grounded){
                if(autoStepJumps)LookOverRiser(1);
                SupportTail();
                float follow=history&&dt>0?1-Exp(-dt*26):1;
                for(int i=14;i<23;i++)tailMotion[i-14]=Quaternion.Slerp(tailMotion[i-14],bones[i].rotation,follow);
                for(int i=14;i<23;i++)bones[i].rotation=tailMotion[i-14];
            }
            if(!Busy)RememberMotion(dt);
        }
        void Solve(int k,Vector3 target,Vector3 pole,float supportBend=0){
            var f=Frame;var p=f.p;
            Vector3 a=transform.InverseTransformPoint(bones[k].position)/f.unit,x=p[k+1]-p[k],y=p[k+2]-p[k+1];
            float l=x.magnitude,r=y.magnitude,d=Clamp((target-a).magnitude,Abs(l-r)+.0001f,l+r-.0001f);
            Vector3 axis=(target-a).normalized;
            float along=(d*d+l*l-r*r)/(2*d);
            var bend=Vector3.ProjectOnPlane(pole,axis).normalized*Sqrt(Max(0,l*l-along*along));
            if(supportBend>0)bend=Vector3.Slerp(bend,SupportBend(k,a+axis*along,axis,bend),supportBend);
            Vector3 mid=axis*along+bend;
            bones[k].rotation=transform.rotation*Quaternion.FromToRotation(x,mid);
            bones[k+1].rotation=transform.rotation*Quaternion.FromToRotation(y,axis*d-mid);
        }
    }
}
