using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75.Gameplay {
    public sealed partial class AxisImpactRig {
        struct Pulse {
            public float t,strength;
            public Vector3 direction,point;
            public int link;
            public BodyZone zone;
        }
        readonly Pulse[] responses=new Pulse[10];
        readonly Vector3[] response=new Vector3[75];
        readonly Quaternion[] original=new Quaternion[75],written=new Quaternion[75];
        readonly bool[] changed=new bool[75];
        int cursor;
        Vector3 pelvisBefore,pelvisAfter;
        bool offset;
        void Impact(HitReport hit){
            if(!Ready||Falling||GettingUp&&!hit.destroyed)return;
            if(!motion)motion=GetComponent<Axis75.Motion.WeaponMotion>();
            var z=hit.zone;
            if(!Volume(z)){
                float nearest=float.MaxValue;
                foreach(var v in volumes){
                    float distance=(v.Center-hit.point).sqrMagnitude;
                    if(distance<nearest){nearest=distance;z=v.zone;}
                }
            }
            Vector3 direction=hit.direction.sqrMagnitude>.0001f?hit.direction.normalized:-transform.forward;
            LastZone=z;SinceHit=0;
            float amount=Clamp((hit.health+.22f*hit.shield)/32f,.11f,1.52f);
            if(hit.destroyed){Drop(z,direction,amount,hit.point);return;}
            if(reaction<=0)return;
            var vol=Volume(z);
            responses[cursor]=new Pulse{
                strength=amount*reaction*Clamp(Sqrt(74/Mass),.72f,1.23f),link=vol.link,zone=z,
                point=transform.InverseTransformPoint(hit.point),direction=transform.InverseTransformDirection(direction)
            };
            cursor=(cursor+1)%responses.Length;
        }
        // Under-damped response split into a fast local reflex and a delayed balance correction.
        static float Spring(float t,float rate,float damp)=>t<=0?0:Sin(rate*t)*Exp(-damp*t)*1.95f;
        void Add(int bone,Vector3 delta){response[bone]+=delta;}
        void ClearOffsets(){
            System.Array.Clear(responses,0,responses.Length);cursor=0;offset=false;
            System.Array.Clear(changed,0,changed.Length);
        }
        void UndoOffsets(){
            if(!offset)return;
            if((Rig.Joint(0).localPosition-pelvisAfter).sqrMagnitude<1e-10f)Rig.Joint(0).localPosition=pelvisBefore;
            for(int i=0;i<75;i++)if(changed[i]){
                var b=Rig.Joint(i);if(Quaternion.Angle(b.localRotation,written[i])<.001f)b.localRotation=original[i];
                changed[i]=false;
            }
            offset=false;
        }
        void Update(){if(automatic&&Ready&&!Falling)UndoOffsets();}
        void Remember(int index){
            if(changed[index])return;
            changed[index]=true;original[index]=Rig.Joint(index).localRotation;
        }
        void Plant(int start,Vector3 position,Quaternion orientation,Vector3 pole){
            Remember(start);Remember(start+2);Remember(start+4);
            AxisRig.Solve(Rig.Joint(start),Rig.Joint(start+2),Rig.Joint(start+4),position,pole);
            Rig.Joint(start+4).rotation=orientation;
            for(int i=0;i<5;i+=2)written[start+i]=Rig.Joint(start+i).localRotation;
        }
        void AnimateHit(float dt){
            UndoOffsets();
            bool active=false;Vector3 shift=Vector3.zero;
            System.Array.Clear(response,0,response.Length);
            for(int k=0;k<responses.Length;k++){
                ref var p=ref responses[k];
                if(p.strength<=0)continue;
                p.t+=dt*Clamp(recovery,.4f,2);
                if(p.t>.91f){p.strength=0;continue;}
                active=true;
                float f=Spring(p.t,17,8.7f)*p.strength;
                float lag=Spring(p.t-.041f,11.8f,6.8f)*p.strength;
                int n=p.link;
                bool leg=n>=10,arm=n>=4&&n<10;
                int side=n==7||n==8||n==9||n>=13||p.zone==BodyZone.RightShoulder?1:-1;
                Vector3 v=p.direction;
                float yaw=Clamp(Vector3.Cross(p.point-new Vector3(0,1.2f,0),v).y*3.5f,-1,1);
                Vector3 bend=new Vector3(v.z,yaw,-v.x);
                float body=(leg?.43f:arm?.64f:1)*lag;
                shift+=new Vector3(v.x*.017f,-(leg?.039f:.012f),v.z*.014f)*lag;
                Add(0,bend*(body*1.6f));Add(1,bend*(body*4.4f));
                Add(2,bend*(body*4.7f));Add(3,bend*(body*3.6f));
                Add(4,bend*(-f*2.7f+lag*3.5f));
                Add(5,bend*(-f*3.4f+lag*4.5f));
                if(n==3){Add(4,bend*(4.4f*f));Add(5,bend*(7.2f*f));}
                if(n==0||n==1){Add(1,Vector3.right*(5.2f*f));}
                if(arm||p.zone==BodyZone.LeftShoulder||p.zone==BodyZone.RightShoulder){
                    int shoulder=side<0?9:43;
                    Add(shoulder,new Vector3(0,-side*v.z,side*.8f)*(6*f));
                    Add(shoulder+1,new Vector3(-v.z,side*v.x,v.x+side*.37f)*(13*f));
                    Add(shoulder+3,new Vector3(0,-side*(n==5||n==8?16:9),v.y*5)*f);
                    if(n==6||n==9)Add(shoulder+5,new Vector3(4,v.z*10,side*v.y*11)*f);
                }
                if(leg){
                    int thigh=side<0?34:68;
                    Add(thigh,new Vector3(-6-3*v.z,0,3*v.x)*f);
                    Add(thigh+2,Vector3.right*(12*f));
                    Add(thigh+4,Vector3.right*(-6*f));
                }
                Add(10,new Vector3(-4,1,-3)*lag);Add(44,new Vector3(-4,-1,3)*lag);
            }
            if(!active)return;
            var left=Rig.Joint(38);var right=Rig.Joint(72);
            Vector3 lp=left.position,rp=right.position;
            Quaternion lr=left.rotation,rr=right.rotation;
            bool plantL=transform.InverseTransformPoint(lp).y<.113f,plantR=transform.InverseTransformPoint(rp).y<.113f;
            Vector3 support=Rig.Joint(14).position;
            Quaternion grip=Rig.Joint(14).rotation;
            var hand=Rig.Joint(48);var oldPos=hand.position;var oldRot=hand.rotation;
            pelvisBefore=Rig.Joint(0).localPosition;offset=true;
            pelvisAfter=pelvisBefore+Vector3.ClampMagnitude(shift,.045f);Rig.Joint(0).localPosition=pelvisAfter;
            for(int i=0;i<75;i++)if(response[i].sqrMagnitude>.000001f){
                var t=Rig.Joint(i);original[i]=t.localRotation;changed[i]=true;
                var r=Quaternion.Euler(Vector3.ClampMagnitude(response[i],i<6?10:21));
                t.rotation=transform.rotation*r*Quaternion.Inverse(transform.rotation)*t.rotation;
                written[i]=t.localRotation;
            }
            if(plantL)Plant(34,lp,lr,transform.TransformDirection(new Vector3(-.14f,0,1)));
            if(plantR)Plant(68,rp,rr,transform.TransformDirection(new Vector3(.14f,0,1)));
            if(motion&&motion.isActiveAndEnabled&&motion.Model){
                var w=motion.Model;Quaternion turn=hand.rotation*Quaternion.Inverse(oldRot);
                w.SetPositionAndRotation(hand.position+turn*(w.position-oldPos),turn*w.rotation);
                if(!motion.Reloading)Plant(10,hand.position+turn*(support-oldPos),turn*grip,Rig.Joint(12).position-Rig.Joint(10).position);
            }
        }

        readonly CharacterJoint[] constraints=new CharacterJoint[LinkCount];
        readonly List<Behaviour> suspended=new List<Behaviour>();
        readonly List<Collider> disabledShapes=new List<Collider>();
        readonly Quaternion[] frozen=new Quaternion[75];
        readonly Vector3[] frozenPos=new Vector3[75];
        Rigidbody rootBody;
        bool wasDynamic;
        void Pause(Behaviour b){
            if(b&&b!=this&&b!=Life&&b!=armed&&b.enabled){suspended.Add(b);b.enabled=false;}
        }
        void Suspend(){
            armed=GetComponent<ArsenalPlayer>();motion=GetComponent<Axis75.Motion.WeaponMotion>();
            for(int i=0;i<75;i++){frozen[i]=Rig.Joint(i).localRotation;frozenPos[i]=Rig.Joint(i).localPosition;}
            if(armed)armed.SetIncapacitated(true);
            Pause(GetComponent<AxisMotor>());Pause(GetComponent<AxisActionPlayer>());
            Pause(GetComponent<Animator>());Pause(GetComponent<AxisRetarget>());Pause(motion);Pause(Rig);
            if(pauseOnFall!=null)foreach(var b in pauseOnFall)Pause(b);
            foreach(var c in GetComponents<Collider>())if(c.enabled){c.enabled=false;disabledShapes.Add(c);}
            rootBody=GetComponent<Rigidbody>();wasDynamic=rootBody&&!rootBody.isKinematic;
            if(wasDynamic)rootBody.isKinematic=true;
            for(int i=0;i<75;i++)Rig.Joint(i).SetLocalPositionAndRotation(frozenPos[i],frozen[i]);
        }
        static SoftJointLimit Limit(float degrees)=>new SoftJointLimit{limit=degrees,contactDistance=1.5f,bounciness=0};
        void Constrain(int i){
            var b=links[i];int up=parent[i];
            var j=constraints[i]=b.gameObject.AddComponent<CharacterJoint>();
            j.autoConfigureConnectedAnchor=false;j.connectedBody=links[up];j.anchor=Vector3.zero;
            j.connectedAnchor=links[up].transform.InverseTransformPoint(b.transform.position);
            bool knee=i==11||i==14,elbow=i==5||i==8,hip=i==10||i==13,arm=i==4||i==7;
            int sign=i==5?-1:1;
            j.axis=elbow?Vector3.up*(-sign):Vector3.right;
            j.swingAxis=elbow?Vector3.right:Vector3.up;
            float lo=-24,hi=25,sy=20,sz=22;
            // CharacterJoint limits twist of the connected frame relative to the child.
            // Project the relative quaternion onto the hinge, including already folded knees.
            var q=Quaternion.Inverse(joints[up].rotation)*joints[i].rotation;
            float theta=DeltaAngle(0,2*Atan2(elbow?-sign*q.y:q.x,q.w)*Rad2Deg);
            if(knee||elbow){
                float angle=Clamp(theta,0,135);
                lo=-Max(3,(knee?131:139)-angle);hi=Max(2,angle+1);sy=knee?5:12;sz=knee?6:14;
            }else if(hip){
                float angle=Clamp(theta,-97,28);
                lo=-Max(3,26-angle);hi=Max(3,94+angle);sy=24;sz=23;
            }
            else if(arm){lo=-63;hi=61;sy=66;sz=58;}
            else if(i==1||i==2){lo=-14;hi=19;sy=14;sz=13;}
            else if(i==3){lo=-27;hi=31;sy=38;sz=23;}
            else if(i==12||i==15){lo=-25;hi=25;sy=10;sz=13;}
            j.lowTwistLimit=Limit(lo);j.highTwistLimit=Limit(hi);
            j.swing1Limit=Limit(sy);j.swing2Limit=Limit(sz);
            j.enableProjection=true;j.projectionDistance=.005f;j.projectionAngle=8;
            j.enableCollision=false;j.enablePreprocessing=false;
        }
        // A scripted fall can be entered independently of hit points.
        public void Collapse(BodyZone zone,Vector3 direction,float strength=1){
            if(!Ready)Build();
            var v=Volume(zone);if(!v)v=Volume(BodyZone.Pelvis);
            Drop(v.zone,direction,Clamp(strength,0,2),v.Center);
        }
        // Small contact pads follow the released finger curl and feet. They are never hit zones.
        readonly List<SphereCollider> pads=new List<SphereCollider>(18);
        void Support(int body,Vector3 position,float radius){
            var pad=links[body].gameObject.AddComponent<SphereCollider>();
            pad.center=position;pad.radius=radius;
            pad.contactOffset=.006f;
            pads.Add(pad);
        }
        void AddContacts(){
            Support(3,new Vector3(0,.087f,.087f),.076f);
            Support(3,new Vector3(0,.123f,-.044f),.102f);
            for(int side=0;side<2;side++){
                int hand=6+side*3,sign=side==0?-1:1;
                Vector3 Tip(int id,float extra){
                    var finger=Rig.Joint(id+34*side);
                    return joints[hand].InverseTransformPoint(finger.TransformPoint(sign*extra,0,0));
                }
                Support(hand,Tip(17,.011f),.023f);
                Support(hand,Tip(21,.014f),.023f);
                Support(hand,Tip(25,.015f),.023f);
                Support(hand,Tip(33,.012f),.021f);
                Support(hand,Tip(24,0),.031f);
                Support(10+3*side,new Vector3(0,-.416f,.016f),.067f);
                Support(12+3*side,new Vector3(0,-.043f,.182f),.056f);
            }
            foreach(var pad in pads){
                foreach(var v in volumes)if(v.shape.attachedRigidbody!=pad.attachedRigidbody)Physics.IgnoreCollision(pad,v.shape);
                foreach(var other in pads)if(pad.attachedRigidbody!=other.attachedRigidbody)Physics.IgnoreCollision(pad,other);
            }
        }
        void Drop(BodyZone z,Vector3 direction,float amount,Vector3 point){
            if(Falling||!float.IsFinite(direction.sqrMagnitude+amount+point.sqrMagnitude))return;
            bool interrupted=GettingUp;GettingUp=false;settled=0;
            ReleaseGround();Falling=true;LastZone=z;SinceHit=0;if(!interrupted)Suspend();ClearOffsets();
            for(int i=0;i<LinkCount;i++){
                var b=links[i];b.transform.SetPositionAndRotation(joints[i].position,joints[i].rotation);
            }
            foreach(var v in volumes)v.shape.isTrigger=false;
            AddContacts();
            Physics.SyncTransforms();
            for(int i=0;i<LinkCount;i++){
                var b=links[i];b.isKinematic=false;b.ResetCenterOfMass();b.ResetInertiaTensor();
                b.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                b.interpolation=automatic?RigidbodyInterpolation.Interpolate:RigidbodyInterpolation.None;
                if(i>0)Constrain(i);
            }
            // Avoid an explosive separation when the release pose contains overlapping proxies.
            for(int i=0;i<ZoneCount;i++)for(int k=0;k<i;k++){
                var a=volumes[i];var b=volumes[k];
                if(a.link==b.link)continue;
                bool ignore=parent[a.link]==b.link||parent[b.link]==a.link||
                    Physics.ComputePenetration(a.shape,a.transform.position,a.transform.rotation,b.shape,b.transform.position,b.transform.rotation,out _,out _);
                Physics.IgnoreCollision(a.shape,b.shape,ignore);
            }
            for(int i=0;i<LinkCount;i++){
                var b=links[i];
                var v=Vector3.Lerp(speed[0],speed[i],.67f)+Vector3.Cross(spin[i],b.worldCenterOfMass-b.position);
                b.linearVelocity=Vector3.ClampMagnitude(v*inheritMotion,8);
                b.angularVelocity=Vector3.ClampMagnitude(spin[i]*inheritMotion,9);
            }
            var part=links[Volume(z).link];
            float push=Min(9f,part.mass*2.25f)*impulse*amount;
            var at=part.worldCenterOfMass+Vector3.ClampMagnitude(point-part.worldCenterOfMass,.15f);
            part.AddForceAtPosition(direction.normalized*push,at,ForceMode.Impulse);
            PhysicsChanged?.Invoke(true);
        }
        [Tooltip("Keep the rendered sole above a supporting surface while joint constraints settle.")]
        public bool footContacts=true;
        public LayerMask environment=~0;
        readonly RaycastHit[] surfaces=new RaycastHit[18];
        float Clearance(Vector3 probe,float radius,float size){
            float lift=.18f*size;
            int n=Physics.SphereCastNonAlloc(probe+Vector3.up*lift,radius*size,Vector3.down,surfaces,lift,environment,QueryTriggerInteraction.Ignore);
            float raise=0;
            for(int i=0;i<n;i++){
                var h=surfaces[i];
                if(h.distance<.0001f||h.normal.y<.56f||h.collider.transform.IsChildOf(transform))continue;
                raise=Max(raise,lift-h.distance);
            }
            return Min(.095f*size,raise);
        }
        void CorrectFoot(int i){
            var foot=joints[i];float size=Abs(transform.lossyScale.y);
            var heel=foot.TransformPoint(0,-.033f,-.004f);
            var toe=foot.TransformPoint(0,-.043f,.18f);
            var ankle=foot.TransformPoint(0,-.034f,.096f);
            float lift=Max(Clearance(heel,.062f,size),Max(Clearance(ankle,.062f,size),Clearance(toe,.058f,size)));
            if(lift<.0002f)return;
            var thigh=joints[i-2];var knee=joints[i-1];
            var orientation=foot.rotation;
            Vector3 pole=knee.position-thigh.position;
            if(Vector3.ProjectOnPlane(pole,foot.position-thigh.position).sqrMagnitude<.00001f)pole=thigh.forward;
            AxisRig.Solve(thigh,knee,foot,foot.position+Vector3.up*lift,pole);
            foot.rotation=orientation;
        }
        void ReadPhysics(){
            joints[0].position=links[0].transform.position;
            for(int i=0;i<LinkCount;i++)joints[i].rotation=links[i].transform.rotation;
            if(footContacts){CorrectFoot(12);CorrectFoot(15);}
        }
        public void Restore(){
            ReleaseGround();
            pendingCheck=false;
            SinceHit=100;LastZone=BodyZone.None;
            if(!Busy){UndoOffsets();ClearOffsets();return;}
            GettingUp=false;
            Falling=false;
            StopPhysics();
            if(Rig){
                for(int i=0;i<75;i++)Rig.Joint(i).SetLocalPositionAndRotation(frozenPos[i],frozen[i]);
                Rig.Sample(0,0,0,Rig.crouch);
                sampleValid=false;Follow(0);
            }
            ResumeWriters();
        }
        void StopPhysics(){
            for(int i=0;i<LinkCount;i++){
                if(constraints[i])Dispose(constraints[i]);
                var b=links[i];if(!b)continue;
                b.interpolation=RigidbodyInterpolation.None;
                b.collisionDetectionMode=CollisionDetectionMode.Discrete;b.isKinematic=true;
            }
            foreach(var pad in pads)if(pad){pad.enabled=false;Dispose(pad);}
            pads.Clear();
            foreach(var v in volumes)if(v)v.shape.isTrigger=true;
        }
        void ResumeWriters(){
            if(rootBody&&wasDynamic)rootBody.isKinematic=false;
            foreach(var c in disabledShapes)if(c)c.enabled=true;
            disabledShapes.Clear();
            foreach(var item in suspended)if(item)item.enabled=true;
            suspended.Clear();
            if(armed)armed.SetIncapacitated(false);
            if(form)form.ResetDynamics();
            PhysicsChanged?.Invoke(false);
        }
    }
}
