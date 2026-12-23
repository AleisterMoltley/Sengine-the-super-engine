using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75.Animals {
    public enum AnimalRestPose { Chest, LeftSide, RightSide, Back }
    public sealed partial class AnimalRig {
        [Header("Fall and recovery")]
        public bool autoGetUp=true;
        [Range(.1f,2)] public float restDelay=.48f;
        [Range(.5f,1.6f)] public float riseSpeed=1;
        [Range(0,1.5f)] public float inheritVelocity=.86f;
        [Tooltip("Optional movement or animation scripts suspended during a fall.")]
        public Behaviour[] pauseOnFall;
        public bool Falling{get;private set;}
        public bool GettingUp{get;private set;}
        public bool Busy=>Falling||GettingUp||Jumping;
        public AnimalRestPose RiseFrom{get;private set;}
        public event Action Fell,StoodUp;
        public event Action<AnimalRestPose> StartedRising;
        public const int LinkCount=20;
        // The indices refer to AnimalFrame, not to the render-only contact transforms.
        static readonly int[] ids={0,2,3,4,6,25,26,27,30,31,32,34,35,36,39,40,41,14,17,20};
        static readonly int[] parents={-1,0,1,2,3,2,5,6,2,8,9,0,11,12,0,14,15,0,17,18};
        static readonly float[] fractions={19,15,23,6,9,4,2,1.2f,4,2,1.2f,5,2.4f,1.4f,5,2.4f,1.4f,1,.75f,.5f};
        readonly Rigidbody[] links=new Rigidbody[LinkCount];
        readonly Vector3[] oldPos=new Vector3[LinkCount],linear=new Vector3[LinkCount],angular=new Vector3[LinkCount];
        readonly Quaternion[] oldRot=new Quaternion[LinkCount];
        readonly List<Collider> shapes=new List<Collider>(32),disabledShapes=new List<Collider>();
        readonly List<Behaviour> paused=new List<Behaviour>();
        Transform cage;
        Rigidbody host;
        bool dynamicHost,history;
        float fallTime,quiet;
        PhysicsMaterial grip;
        public Rigidbody Link(int i)=>links[i];
        void RememberMotion(float dt){
            bool valid=history&&dt>.00001f&&dt<=.15f&&(bones[0].position-oldPos[0]).magnitude<Withers;
            for(int i=0;i<LinkCount;i++){
                var b=bones[ids[i]];
                if(valid){
                    float blend=1-Exp(-dt*30);
                    var v=Vector3.ClampMagnitude((b.position-oldPos[i])/dt,Withers*12);
                    linear[i]=Vector3.Lerp(linear[i],v,blend);
                    var q=b.rotation*Quaternion.Inverse(oldRot[i]);
                    q.ToAngleAxis(out float angle,out Vector3 axis);
                    if(angle>180)angle-=360;
                    var omega=Abs(angle)<.001f?Vector3.zero:axis*(angle*Deg2Rad/dt);
                    angular[i]=Vector3.Lerp(angular[i],Vector3.ClampMagnitude(omega,14),blend);
                }else{linear[i]=angular[i]=Vector3.zero;}
                oldPos[i]=b.position;oldRot[i]=b.rotation;
            }
            history=true;
        }
        void PauseWriter(Behaviour component){
            if(component&&component!=this&&component!=pass&&component.enabled){
                paused.Add(component);component.enabled=false;
            }
        }
        void Suspend(){
            PauseWriter(GetComponent<Animator>());
            if(pauseOnFall!=null)foreach(var writer in pauseOnFall)PauseWriter(writer);
            foreach(var shape in GetComponents<Collider>())if(shape.enabled){
                disabledShapes.Add(shape);shape.enabled=false;
            }
            host=GetComponent<Rigidbody>();dynamicHost=host&&!host.isKinematic;
            if(dynamicHost)host.isKinematic=true;
        }
        void Resume(){
            if(host&&dynamicHost)host.isKinematic=false;
            foreach(var shape in disabledShapes)if(shape)shape.enabled=true;
            foreach(var writer in paused)if(writer)writer.enabled=true;
            paused.Clear();disabledShapes.Clear();host=null;history=false;
        }
        // Capsules follow the current world segment. The proxy origin stays at the anatomical joint.
        void Capsule(int i,Vector3 a,Vector3 b,float radius){
            var obj=new GameObject("Contact");obj.layer=gameObject.layer;
            obj.transform.SetParent(links[i].transform,false);
            var delta=b-a;
            obj.transform.SetPositionAndRotation((a+b)*.5f,delta.sqrMagnitude>1e-10f?
                Quaternion.FromToRotation(Vector3.up,delta.normalized):links[i].rotation);
            float scale=Abs(obj.transform.lossyScale.y);
            var c=obj.AddComponent<CapsuleCollider>();
            c.direction=1;c.radius=Max(.003f,radius*Unit)/scale;
            c.height=2*c.radius+delta.magnitude/scale;
            c.contactOffset=Min(.004f,c.radius*scale*.14f);
            c.sharedMaterial=grip;shapes.Add(c);
        }
        void Geometry(){
            var f=Frame;float w=Clamp(f.a.build*.87f+.22f*f.a.fluff,.72f,1.28f);
            Vector3 P(int k)=>bones[k].position;
            Vector3 Local(int k,float y,float z)=>bones[k].TransformPoint(0,f.unit*y,f.unit*z);
            float depth=Min(f.h*.345f,.247f*f.a.chest+.018f*f.a.fluff);
            Capsule(0,Local(0,-.031f,-.044f),Local(0,-.031f,.089f),Max(.135f,f.bodyR*.98f));
            Capsule(1,Local(2,-.038f,-.105f),Local(2,-.038f,.106f),f.bodyR*.84f);
            Capsule(2,Local(3,.003f,-.13f),Local(3,.003f,.12f),f.bodyR*1.01f);
            Capsule(2,Local(3,.18f-depth*2+.145f,-.11f),Local(3,.18f-depth*2+.145f,.079f),.143f);
            Capsule(3,P(4),Vector3.Lerp(P(4),P(6),.74f),.118f*f.a.head);
            Capsule(4,P(6),Local(6,.008f,.034f),Max(f.rx,f.ry)*1.03f);
            Capsule(4,Local(6,-.035f,.055f),Local(6,-.04f,f.snout-.054f),.072f*f.a.head);
            for(int j=0;j<4;j++){
                int i=5+3*j,k=ids[i];bool hind=j>=2;
                Capsule(i,P(k),Vector3.Lerp(P(k),P(k+1),.87f),w*(hind?.096f:.077f));
                Capsule(i+1,P(k+1),P(k+2),w*(hind?.06f:.055f));
                Capsule(i+2,P(k+2),P(k+3),w*.043f);
                Capsule(i+2,P(k+3),Local(k+3,-.004f,f.paw*1.33f),f.paw*.975f);
            }
            for(int i=17;i<20;i++)Capsule(i,P(ids[i]),P(ids[i]+3),(.042f-(i-17)*.007f)*f.a.tailWidth);
        }
        static SoftJointLimit Limit(float angle)=>new SoftJointLimit{limit=angle,contactDistance=1.2f};
        void Connect(int i){
            var parent=links[parents[i]];var b=links[i];
            var j=b.gameObject.AddComponent<CharacterJoint>();
            j.autoConfigureConnectedAnchor=false;j.connectedBody=parent;j.anchor=Vector3.zero;
            j.connectedAnchor=parent.transform.InverseTransformPoint(b.transform.position);
            j.axis=Vector3.right;j.swingAxis=Vector3.up;
            float lo=-15,hi=16,y=16,z=13;
            if(i==3||i==4){lo=-30;hi=32;y=28;z=22;}
            if(i>=17){lo=-32;hi=32;y=32;z=22;}
            if(i>=5&&i<17){
                int segment=(i-5)%3;bool rear=i>=11;
                var q=Quaternion.Inverse(parent.rotation)*b.rotation;
                float angle=DeltaAngle(0,2*Atan2(q.x,q.w)*Rad2Deg);
                // Opposite hinge directions at the fore elbow and hind stifle.
                float min=segment==0?-80:segment==1?(rear?-51:-97):(rear?-96:-38);
                float max=segment==0?77:segment==1?(rear?104:47):(rear?35:88);
                lo=-Clamp(max-angle,4,145);hi=Clamp(angle-min,4,145);
                y=segment==0?28:8;z=segment==0?37:10;
            }
            j.lowTwistLimit=Limit(lo);j.highTwistLimit=Limit(hi);
            j.swing1Limit=Limit(y);j.swing2Limit=Limit(z);
            j.enableProjection=true;j.projectionDistance=Withers*.008f;j.projectionAngle=9;
            j.enableCollision=false;j.enablePreprocessing=false;
        }
        // All velocities are additive, world-space m/s and radians/s.
        public bool Collapse(Vector3 velocityChange,Vector3 spin=default){
            if(!body||Busy||!isActiveAndEnabled||!float.IsFinite(velocityChange.sqrMagnitude+spin.sqrMagnitude))return false;
            if(!pass){pass=GetComponent<PawGroundPass>();if(!pass)pass=gameObject.AddComponent<PawGroundPass>();pass.Bind(this);}
            Suspend();ReleaseGround();Falling=true;fallTime=quiet=0;
            cage=new GameObject("Quadruped physics").transform;cage.SetParent(transform,false);
            grip=new PhysicsMaterial("Paw traction"){staticFriction=.83f,dynamicFriction=.69f,bounciness=0};
            float kg=Clamp((Frame.cat?4.6f:25)*Pow(Withers/(Frame.cat?.25f:.60f),2.65f)*Frame.a.build,.8f,105);
            float sum=0;foreach(float weight in fractions)sum+=weight;
            for(int i=0;i<LinkCount;i++){
                Transform bone=bones[ids[i]];
                var obj=new GameObject(bone.name);obj.layer=gameObject.layer;
                obj.transform.SetParent(cage,false);obj.transform.SetPositionAndRotation(bone.position,bone.rotation);
                var b=links[i]=obj.AddComponent<Rigidbody>();
                b.isKinematic=true;b.mass=kg*fractions[i]/sum;
                b.solverIterations=28;b.solverVelocityIterations=10;b.linearDamping=.16f;b.angularDamping=1.85f;
                b.maxAngularVelocity=19;b.maxDepenetrationVelocity=Max(.7f,Withers*3);
            }
            Geometry();Physics.SyncTransforms();
            for(int i=0;i<LinkCount;i++){
                var b=links[i];b.isKinematic=false;b.ResetCenterOfMass();b.ResetInertiaTensor();
                b.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                b.interpolation=automatic?RigidbodyInterpolation.Interpolate:RigidbodyInterpolation.None;
                if(i>0)Connect(i);
            }
            for(int a=0;a<shapes.Count;a++)for(int b=0;b<a;b++){
                var u=shapes[a];var v=shapes[b];
                if(u.attachedRigidbody==v.attachedRigidbody)continue;
                int x=Array.IndexOf(links,u.attachedRigidbody),y=Array.IndexOf(links,v.attachedRigidbody);
                if(parents[x]==y||parents[y]==x||x>=17&&y>=17||
                    Physics.ComputePenetration(u,u.transform.position,u.transform.rotation,v,v.transform.position,v.transform.rotation,out _,out _))
                    Physics.IgnoreCollision(u,v);
            }
            Vector3 pivot=(links[0].worldCenterOfMass+links[2].worldCenterOfMass)*.5f;
            var omega=Vector3.ClampMagnitude(spin,11);
            for(int i=14;i<24;i++)landed[i]=bones[i].localRotation;
            for(int i=0;i<LinkCount;i++){
                var b=links[i];
                Vector3 inherited=history?Vector3.Lerp(linear[0],linear[i],.53f)*inheritVelocity:Vector3.zero;
                b.linearVelocity=Vector3.ClampMagnitude(inherited+velocityChange+Vector3.Cross(omega,b.worldCenterOfMass-pivot),12);
                b.angularVelocity=Vector3.ClampMagnitude((history?angular[i]*.38f:Vector3.zero)+omega,15);
            }
            Fell?.Invoke();return true;
        }
        void RemoveProxies(){
            if(cage){cage.gameObject.SetActive(false);Release(cage.gameObject);cage=null;}
            if(grip){Release(grip);grip=null;}
            shapes.Clear();Array.Clear(links,0,LinkCount);
        }
        public void CancelFall(){
            if(Jumping){CancelJump();return;}
            if(!Busy)return;
            RemoveProxies();Falling=GettingUp=false;Resume();RestartGait();
            if(body)ResetPose();
        }
        void StepFall(float dt){
            sampleDt=dt;
            if(GettingUp){StepRise(dt);return;}
            fallTime+=dt;
            for(int i=14;i<24;i++)bones[i].localRotation=landed[i];
            bones[0].position=links[0].transform.position;
            for(int i=0;i<LinkCount;i++)bones[ids[i]].rotation=links[i].transform.rotation;
            SupportTail();
            bool slow=Resting();
            quiet=slow?quiet+dt:0;
            if(autoGetUp&&quiet>=restDelay&&fallTime>.66f)TryGetUp();
        }
        bool Resting(){
            float speed=Withers*.46f;
            return links[0].linearVelocity.magnitude<speed&&links[2].linearVelocity.magnitude<speed&&
                   links[0].angularVelocity.magnitude<1.28f&&links[2].angularVelocity.magnitude<1.28f;
        }
    }
}
