using System;
using System.Collections.Generic;
using UnityEngine;
using Axis75.Motion;
using static UnityEngine.Mathf;

namespace Axis75.Gameplay {
    // Render bones are never rigidbodies. Sibling proxies avoid nested rigidbody transforms.
    [DefaultExecutionOrder(93),DisallowMultipleComponent,RequireComponent(typeof(AxisRig),typeof(Damageable))]
    public sealed partial class AxisImpactRig : MonoBehaviour {
        public const int LinkCount=16, ZoneCount=19;
        static readonly int[] bones={0,1,3,5,10,12,14,44,46,48,34,36,38,68,70,72};
        static readonly int[] parent={-1,0,1,2,2,4,5,2,7,8,0,10,11,0,13,14};
        static readonly float[] fractions={.16f,.12f,.25f,.08f,.03f,.018f,.007f,.03f,.018f,.007f,.10f,.05f,.015f,.10f,.05f,.015f};
        [Range(0,2)] public float reaction=1, impulse=1,inheritMotion=1;
        [Range(0,2)] public float recovery=1;
        [Range(40,175)] public float fallbackMass=75;
        public bool automatic=true,drawVolumes;
        [Tooltip("Additional locomotion or pose writers suspended during ragdoll.")] public Behaviour[] pauseOnFall;
        public AxisRig Rig{get;private set;}
        public Damageable Life{get;private set;}
        public bool Falling{get;private set;}
        public bool Ready=>holder;
        public BodyZone LastZone{get;private set;}
        public float SinceHit{get;private set;}=100;
        public float Mass{get;private set;}
        public event Action<bool> PhysicsChanged;
        public Rigidbody Link(int i)=>links[i];
        public HitVolume Volume(BodyZone z)=>(int)z>=1&&(int)z<=ZoneCount?volumes[(int)z-1]:null;
        Transform holder;
        BodyProfile form;
        WeaponMotion motion;
        ArsenalPlayer armed;
        readonly Rigidbody[] links=new Rigidbody[LinkCount];
        readonly HitVolume[] volumes=new HitVolume[ZoneCount];
        readonly Transform[] joints=new Transform[LinkCount];
        readonly Vector3[] last=new Vector3[LinkCount],speed=new Vector3[LinkCount],spin=new Vector3[LinkCount];
        readonly Quaternion[] lastRot=new Quaternion[LinkCount];
        bool sampleValid;
        float oldWeight,oldHeight,oldBust,oldGlutes;
        int oldType=-1;
        void OnEnable(){if(Application.isPlaying)Build();}
        void OnDisable(){if(Ready)Detach();}
        void OnDestroy(){if(Ready)Detach();}
        static void Dispose(UnityEngine.Object item){
            if(!item)return;
            if(Application.isPlaying)Destroy(item);else DestroyImmediate(item);
        }
        public void Build(){
            if(Ready)return;
            Rig=GetComponent<AxisRig>();Life=GetComponent<Damageable>();form=GetComponent<BodyProfile>();
            armed=GetComponent<ArsenalPlayer>();motion=GetComponent<WeaponMotion>();
            if(form)form.Apply();
            holder=new GameObject("Axis75 • Physics").transform;
            holder.SetParent(transform,false);
            for(int i=0;i<LinkCount;i++){
                joints[i]=Rig.Joint(bones[i]);
                var go=new GameObject(joints[i].name);go.layer=gameObject.layer;go.transform.SetParent(holder,false);
                var b=links[i]=go.AddComponent<Rigidbody>();
                b.isKinematic=true;b.solverIterations=20;b.solverVelocityIterations=6;
                b.angularDamping=1.35f;b.linearDamping=.075f;b.maxAngularVelocity=17;
                b.maxDepenetrationVelocity=2.2f;
            }
            for(int i=0;i<ZoneCount;i++){
                int k=i<LinkCount?i:i==16?3:2;
                var zone=(BodyZone)(i+1);
                var go=new GameObject(zone.ToString());go.layer=gameObject.layer;go.transform.SetParent(links[k].transform,false);
                var v=volumes[i]=go.AddComponent<HitVolume>();
                v.link=k;v.zone=zone;v.owner=Life;v.shape=go.AddComponent<CapsuleCollider>();v.shape.isTrigger=true;
            }
            Life.HasVolumes=true;Life.Damaged+=Impact;Life.LifeReset+=LifeChanged;
            Fit(true);Follow(0);BindSurface();
            if(Application.isPlaying&&Life.Down&&Life.Health==0) pendingCheck=true;
        }
        bool pendingCheck;
        void Detach(){
            if(groundPass)groundPass.ResetSurface();
            if(Life){Life.Damaged-=Impact;Life.LifeReset-=LifeChanged;Life.HasVolumes=false;}
            if(Busy)Restore();
            if(holder){holder.gameObject.SetActive(false);Dispose(holder.gameObject);}
            ReleaseGround();holder=null;sampleValid=false;ClearOffsets();
        }
        void Shape(int n,Vector3 center,int axis,float height,float radius){
            var c=volumes[n].shape;
            c.center=center;c.direction=axis;c.radius=radius;c.height=Max(2*radius,height);
        }
        // Distances are local to the 180.9 cm master skeleton. The root supplies uniform scale.
        void Fit(bool force){
            float kg=Clamp(form?form.weightKg:fallbackMass,40,175);
            float scale=Max(.1f,transform.localScale.y);
            int type=form&&form.bodyType==BodyType.Female?1:0;
            float bust=type==1?form.bust:0, glutes=form?form.glutes:.3f;
            if(!force&&kg==oldWeight&&scale==oldHeight&&bust==oldBust&&glutes==oldGlutes&&type==oldType)return;
            oldWeight=Mass=kg;oldHeight=scale;oldType=type;oldBust=bust;oldGlutes=glutes;
            float size=Clamp((kg-(type==1?69:76)*scale*scale)/64f,-.5f,1);
            float width=1+size*.22f;
            float sum=0;foreach(float m in fractions)sum+=m;
            for(int i=0;i<LinkCount;i++)links[i].mass=kg*fractions[i]/sum;
            Shape(0,new Vector3(0,-.013f,-glutes*.021f),0,(.342f+.013f*type)*width,(.118f+.019f*glutes)*width);
            Shape(1,new Vector3(0,.086f,-.002f),1,.241f,(.119f-.008f*type)*width);
            Shape(2,new Vector3(0,.002f,.01f+.024f*bust),0,.362f*width,(.141f+.023f*bust)*width);
            Shape(3,new Vector3(0,.093f,.006f),1,.253f,.103f);
            Shape(16,new Vector3(0,-.051f,-.013f),1,.151f,.058f*width);
            for(int side=0;side<2;side++){
                int sign=side==0?-1:1,arm=4+3*side,leg=10+3*side;
                Shape(17+side,new Vector3(sign*.148f,.104f,.006f),0,.145f,.067f*width);
                Shape(arm,new Vector3(sign*.161f,0,0),0,.314f,.061f*width);
                Shape(arm+1,new Vector3(sign*.122f,0,0),0,.283f,.05f*width);
                Shape(arm+2,new Vector3(sign*.076f,0,0),0,.19f,.043f);
                Shape(leg,new Vector3(0,-.214f,.004f),1,.464f,(.082f+.004f*type)*width);
                Shape(leg+1,new Vector3(0,-.211f,-.006f),1,.429f,.057f*width);
                Shape(leg+2,new Vector3(0,-.034f,.07f),2,.279f,.059f);
            }
            for(int i=0;i<LinkCount;i++){links[i].ResetCenterOfMass();links[i].ResetInertiaTensor();}
            sampleValid=false;
        }
        void Follow(float dt){
            for(int i=0;i<LinkCount;i++){
                var j=joints[i];var b=links[i];var pos=j.position;var rot=j.rotation;
                if(sampleValid&&dt>.00001f&&(pos-last[i]).sqrMagnitude<.36f){
                    float blend=1-Exp(-dt*38);
                    speed[i]=Vector3.Lerp(speed[i],Vector3.ClampMagnitude((pos-last[i])/dt,8),blend);
                    var q=rot*Quaternion.Inverse(lastRot[i]);q.ToAngleAxis(out float angle,out Vector3 axis);
                    if(angle>180)angle-=360;
                    var omega=Abs(angle)<.001f?Vector3.zero:axis*(angle*Deg2Rad/dt);
                    spin[i]=Vector3.Lerp(spin[i],Vector3.ClampMagnitude(omega,11),blend);
                }else{speed[i]=spin[i]=Vector3.zero;}
                last[i]=pos;lastRot[i]=rot;
                b.transform.SetPositionAndRotation(pos,rot);
            }
            sampleValid=true;
        }
        public void Sample(float dt){
            if(!Ready)Build();
            if(!float.IsFinite(dt)||dt<0)return;
            if(pendingCheck){pendingCheck=false;if(Life.Down&&!Falling)Collapse(BodyZone.Pelvis,Vector3.zero,0);}
            contactDelta=dt;
            SinceHit+=dt;
            if(GettingUp){StepRise(dt);return;}
            if(Falling){ReadPhysics();CheckRest(dt);return;}
            Fit(false);AnimateHit(dt);
            if(terrainContacts)FitStride(dt);
            Follow(dt);
        }
        void LateUpdate(){if(automatic)Sample(Time.deltaTime);}
        void OnDrawGizmos(){
            if(!drawVolumes||!Ready)return;
            var old=Gizmos.matrix;var color=Gizmos.color;
            foreach(var v in volumes){
                if(!v)continue;
                Gizmos.color=LastZone==v.zone&&SinceHit<.65f?new Color(1,.5f,.12f):new Color(.14f,.86f,.91f,.64f);
                var c=v.shape;Gizmos.matrix=c.transform.localToWorldMatrix;
                var axis=c.direction==0?Vector3.right:c.direction==1?Vector3.up:Vector3.forward;
                var d=axis*(c.height*.5f-c.radius);
                Gizmos.DrawWireSphere(c.center+d,c.radius);Gizmos.DrawWireSphere(c.center-d,c.radius);
                for(int i=0;i<3;i++)if(i!=c.direction){
                    Vector3 delta=Vector3.zero;delta[i]=c.radius;
                    Gizmos.DrawLine(c.center-d+delta,c.center+d+delta);Gizmos.DrawLine(c.center-d-delta,c.center+d-delta);
                }
            }
            Gizmos.color=color;Gizmos.matrix=old;
        }
    }
}
