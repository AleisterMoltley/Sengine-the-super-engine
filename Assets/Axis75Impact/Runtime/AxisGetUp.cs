using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75.Gameplay {
    public enum RestPose { Prone, Supine, LeftSide, RightSide }

    public sealed partial class AxisImpactRig {
        [Header("Get up")]
        [Tooltip("Only applies while the actor still has health.")] public bool autoGetUp=true;
        [Range(.12f,3)] public float restDelay=.62f;
        [Range(.55f,1.5f)] public float riseSpeed=1;
        public bool GettingUp{get;private set;}
        public bool Busy=>Falling||GettingUp;
        public RestPose RiseFrom{get;private set;}
        public float RiseProgress=>RiseDuration>0?Clamp01(riseTime/RiseDuration):0;
        public float RiseDuration=>join+rollTime+3.1f;
        public event Action<RestPose> StartedRising;
        public event Action StoodUp;
        readonly Quaternion[] pronePose=new Quaternion[75];
        Vector3 proneHip;
        readonly Quaternion[] startPose=new Quaternion[75],endPose=new Quaternion[75];
        readonly Collider[] space=new Collider[32];
        Vector3 startHip,idleHip;
        Quaternion floorBasis;
        float riseTime,rollTime,settled,join,sideSign;
        bool reviving;
        const float FinishZ=.328f;
        void LifeChanged(){if(!reviving)Restore();}
        public RestPose DetectPose(){
            var chest=joints[2];
            Vector3 n=SupportBelow(joints[0].position,out var pad)?pad.normal:Vector3.up;
            float face=Vector3.Dot(chest.forward,n)*.72f+Vector3.Dot(joints[0].forward,n)*.28f;
            float flank=Vector3.Dot(chest.right,n);
            if(Abs(flank)>Abs(face))return flank>0?RestPose.LeftSide:RestPose.RightSide;
            return face>0?RestPose.Supine:RestPose.Prone;
        }
        void CheckRest(float dt){
            if(!autoGetUp||Life.Down)return;
            bool slow=links[0].linearVelocity.sqrMagnitude<.045f&&links[2].linearVelocity.sqrMagnitude<.065f&&links[2].angularVelocity.sqrMagnitude<.35f;
            settled=slow?settled+dt:0;
            if(settled>=restDelay&&SinceHit>.65f)TryGetUp();
        }
        bool SpaceToStand(Vector3 root,float size){
            float radius=.231f*size;
            int n=Physics.OverlapCapsuleNonAlloc(root+Vector3.up*.39f*size,root+Vector3.up*1.615f*size,radius,space,environment,QueryTriggerInteraction.Ignore);
            if(n>=space.Length)return false;
            for(int i=0;i<n;i++)if(!space[i].transform.IsChildOf(transform))return false;
            return true;
        }
        // Find the closest stable pair of footholds, searching laterally on narrow stairs.
        bool Landing(Vector3 origin,Quaternion yaw,float size,out RaycastHit pad){
            pad=default;
            for(int i=0;i<33;i++){
                float theta=(i-1)%8*PI/4;
                float radius=i==0?0:((i-1)/8+1)*.067f*size;
                var p=origin+yaw*V(Sin(theta),0,Cos(theta))*radius;
                if(!Pad(p,out var h)||h.normal.y<.91f||Abs(p.y-h.point.y)>size*.32f)continue;
                if(!SpaceToStand(h.point,size))continue;
                bool ok=true;
                for(int s=-1;s<=1;s+=2){
                    Vector3 foot=h.point+yaw*V(s*.103f,0,0)*size;
                    var heading=yaw*Y(s*5);
                    if(!Level(h,foot,size)||!Level(h,foot+heading*V(0,0,.24f)*size,size)||
                       !Level(h,foot+heading*V(s*.049f,0,.158f)*size,size)||
                       !Level(h,foot-heading*Vector3.forward*.085f*size,size)){ok=false;break;}
                }
                if(ok){pad=h;return true;}
            }
            return false;
        }
        // Explicit recovery never changes health unless the caller asks to revive a downed actor.
        public bool TryGetUp(bool revive=false){
            if(!Ready||!Falling||Life.Down&&!revive||!SupportBelow(joints[0].position,out var floor))return false;
            float size=Abs(transform.lossyScale.y);
            if(floor.normal.y<.91f||joints[0].position.y-floor.point.y>.63f*size||
                links[0].linearVelocity.sqrMagnitude>1||links[2].linearVelocity.sqrMagnitude>1.5f)return false;
            var pose=DetectPose();
            var along=Vector3.ProjectOnPlane(joints[2].position-joints[0].position,Vector3.up);
            if(along.sqrMagnitude<.01f)along=Vector3.ProjectOnPlane(joints[3].position-joints[0].position,Vector3.up);
            if(along.sqrMagnitude<.004f)along=transform.forward;
            var direction=Quaternion.LookRotation(along.normalized,Vector3.up);
            float sign=pose==RestPose.RightSide?-1:pose==RestPose.LeftSide?1:Vector3.Dot(joints[2].right,Vector3.up)>=0?1:-1;
            var root=floor.point+direction*new Vector3(sign*Travel(pose),0,FinishZ)*size;
            RaycastHit end;
            if(terrainContacts){
                if(!Landing(root,direction,size,out end)){
                    if(Landing(root,direction*Y(18),size,out end))direction*=Y(18);
                    else if(Landing(root,direction*Y(-18),size,out end))direction*=Y(-18);
                    else return false;
                }
                root=end.point;
            }else if(!SupportBelow(root+Vector3.up*.2f*size,out end)||end.normal.y<.91f||Abs(end.point.y-root.y)>.19f*size)return false;
            root.y=end.point.y;
            if(!SpaceToStand(root,size))return false;
            if(Life.Down){reviving=true;try{Life.ResetLife();}finally{reviving=false;}}
            var hip=joints[0];var world=hip.position;var angle=hip.rotation;
            StopPhysics();Falling=false;
            transform.SetPositionAndRotation(root,direction);
            hip.SetPositionAndRotation(world,angle);
            BeginRise(pose,sign,.59f,terrainContacts?RestNormal(root,end.normal,size):end.normal);
            return true;
        }
        // The effective pitch under a whole body differs from the normal of a single tread.
        Vector3 RestNormal(Vector3 p,Vector3 fallback,float size){
            float d=.43f*size;
            if(!Pad(p+Vector3.right*d,out var right)||!Pad(p-Vector3.right*d,out var left)||
               !Pad(p+Vector3.forward*d,out var front)||!Pad(p-Vector3.forward*d,out var back))return fallback;
            var up=V(left.point.y-right.point.y,2*d,back.point.y-front.point.y).normalized;
            return up.y>.88f?up:fallback;
        }
        // For previews and scripted starting poses, before a physical fall has occurred.
        public bool PreviewGetUp(RestPose pose){
            if(!Ready)Build();
            if(Busy||Life.Down||!SupportBelow(transform.position+Vector3.up*.17f,out var floor))return false;
            Suspend();BeginRise(pose,pose==RestPose.RightSide?-1:1,0,floor.normal);
            return true;
        }
        static float Travel(RestPose pose)=>pose==RestPose.Supine?.418f:pose==RestPose.Prone?0:.213f;
        void BeginRise(RestPose pose,float side,float blend,Vector3 normal){
            RiseFrom=pose;riseTime=0;join=blend;sideSign=side;
            rollTime=pose==RestPose.Prone?0:pose==RestPose.Supine?1.52f:1.04f;
            GettingUp=true;pendingCheck=false;sampleValid=false;ClearOffsets();
            floorBasis=Quaternion.Inverse(transform.rotation)*Quaternion.FromToRotation(Vector3.up,normal)*transform.rotation;
            startHip=joints[0].localPosition;
            for(int i=0;i<75;i++)startPose[i]=Rig.Joint(i).localRotation;
            Rig.ResetPose();Rig.StandAfterFall();idleHip=joints[0].localPosition;
            for(int i=0;i<75;i++)endPose[i]=Rig.Joint(i).localRotation;
            Rig.ResetPose();Push(0);
            proneHip=joints[0].localPosition;
            for(int i=0;i<75;i++)pronePose[i]=Rig.Joint(i).localRotation;
            havePose=false;StepRise(0);
            StartedRising?.Invoke(pose);
        }
        static float S(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
        static float Arc(float a,float b,float t)=>Sin(PI*S(a,b,t));
        static Quaternion X(float a)=>Quaternion.AngleAxis(a,Vector3.right);
        static Quaternion Y(float a)=>Quaternion.AngleAxis(a,Vector3.up);
        static Quaternion Z(float a)=>Quaternion.AngleAxis(a,Vector3.forward);
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static Vector3 Mix(Vector3 a,Vector3 b,float t)=>Vector3.Lerp(a,b,t);
        readonly Quaternion[] previousRise=new Quaternion[75];
        bool havePose;
        // Correct a penetrating endpoint by swinging around its proximal joint, preserving length.
        void Unfold(int at,Vector3 tip,float radius,Vector3 up,float amount){
            var joint=Rig.Joint(at);
            Vector3 start=joint.position;
            float size=Abs(transform.lossyScale.y);
            Vector3 plane=transform.position;
            if(terrainContacts){
                if(!Pad(tip,out var local))return;
                plane=local.point;up=local.normal;
            }
            float signed=Vector3.Dot(tip-plane,up);
            float lift=radius*size-signed;
            if(lift<=0)return;
            var arm=tip-start;
            float length=arm.magnitude;
            if(length<.0001f)return;
            float y=Clamp(Vector3.Dot(arm,up)+lift*amount,-length*.999f,length*.999f);
            var flat=Vector3.ProjectOnPlane(arm,up);
            if(flat.sqrMagnitude<.000001f)flat=transform.forward;
            var target=flat.normalized*Sqrt(Max(0,length*length-y*y))+up*y;
            joint.rotation=Quaternion.FromToRotation(arm,target)*joint.rotation;
        }
        void ClearFloor(float weight){
            var up=transform.rotation*floorBasis*Vector3.up;
            Unfold(1,Rig.Joint(3).position,.149f,up,weight);
            Unfold(4,Rig.Joint(5).TransformPoint(0,.105f,0),.122f,up,weight);
            for(int side=0;side<2;side++){
                int arm=10+side*34,leg=34+side*34;
                Unfold(arm,Rig.Joint(arm+2).position,.053f,up,weight);
                Unfold(arm+2,Rig.Joint(arm+4).position,.053f,up,weight);
                var hand=Rig.Joint(arm+4);
                Unfold(arm+4,hand.TransformPoint(side==0?-.176f:.176f,0,.038f),.020f,up,weight);
                Unfold(arm+4,hand.TransformPoint(side==0?-.16f:.16f,0,-.045f),.023f,up,weight);
                Unfold(leg,Rig.Joint(leg+2).position,.077f,up,weight);
                Unfold(leg+2,Rig.Joint(leg+4).position,.092f,up,weight);
                Unfold(leg+4,Rig.Joint(leg+4).TransformPoint(0,-.045f,.177f),.055f,up,weight);
            }
        }
        void StepRise(float dt){
            riseTime=Min(RiseDuration,riseTime+dt*Clamp(riseSpeed,.55f,1.5f));
            float clock=Max(0,riseTime-join);
            Rig.ResetPose();
            if(clock<rollTime){
                Roll(clock);float toHands=S(rollTime-.35f,rollTime,clock);
                joints[0].localPosition=Mix(joints[0].localPosition,proneHip,toHands);
                for(int i=0;i<75;i++){
                    var b=Rig.Joint(i);b.localRotation=Quaternion.Slerp(b.localRotation,pronePose[i],toHands);
                }
            }else Push(clock-rollTime);
            var hip=joints[0];
            hip.localPosition=floorBasis*(hip.localPosition-Vector3.forward*FinishZ);
            hip.localRotation=floorBasis*hip.localRotation;
            if(riseTime<join){
                float a=S(0,join,riseTime);
                hip.localPosition=Mix(startHip,hip.localPosition,a);
                for(int i=0;i<75;i++){
                    var t=Rig.Joint(i);
                    t.localRotation=Quaternion.Slerp(startPose[i],t.localRotation,a);
                }
            }
            float stop=S(rollTime+2.56f,rollTime+3.1f,clock);
            if(stop>0){
                hip.localPosition=Mix(hip.localPosition,idleHip,stop);
                for(int i=0;i<75;i++){
                    var t=Rig.Joint(i);t.localRotation=Quaternion.Slerp(t.localRotation,endPose[i],stop);
                }
            }
            if(terrainContacts)ClearFloor(S(0,.14f,riseTime)*(1-stop));
            if(havePose&&dt>0&&stop<.97f){
                float limit=dt*riseSpeed;
                for(int i=0;i<75;i++){
                    var b=Rig.Joint(i);
                    b.localRotation=Quaternion.RotateTowards(previousRise[i],b.localRotation,limit*(i==0?300:terrainContacts&&clock>0?420:510));
                }
            }
            
            for(int i=0;i<75;i++)previousRise[i]=Rig.Joint(i).localRotation;
            if(!terrainContacts&&riseTime<join+.28f&&join>0)ClearFloor(S(0,.045f,riseTime)*(1-S(join+.04f,join+.28f,riseTime)));
            if(terrainContacts){
                // Transition to gravity-aligned standing with both ankles on the selected tread.
                if(stop>0){
                    for(int s=-1;s<=1;s+=2){
                        int leg=s<0?34:68;
                        var ankle=Rig.Joint(leg+4);
                        if(!Pad(ankle.position,out var pad))continue;
                        var aim=Mix(ankle.position,pad.point+pad.normal*.094f*Unit,stop);
                        var turn=Quaternion.FromToRotation(Vector3.up,pad.normal)*transform.rotation*Y(s*5);
                        var rot=Quaternion.Slerp(ankle.rotation,turn,stop);
                        AxisRig.Solve(Rig.Joint(leg),Rig.Joint(leg+2),ankle,aim,transform.forward+transform.right*(s*.09f));
                        ankle.rotation=rot;
                    }
                }
            }
            havePose=true;
            Follow(dt);
            if(riseTime>=RiseDuration){
                GettingUp=false;settled=0;SinceHit=100;LastZone=BodyZone.None;
                ResumeWriters();StoodUp?.Invoke();
            }
        }
        Vector3 Pos(int bone)=>transform.InverseTransformPoint(Rig.Joint(bone).position);
        void Set(int bone,Quaternion q)=>Rig.Joint(bone).rotation=transform.rotation*q;
        void Bend(int index,Vector3 goal,Vector3 hint){
            AxisRig.Solve(Rig.Joint(index),Rig.Joint(index+2),Rig.Joint(index+4),
                transform.TransformPoint(goal),transform.TransformDirection(hint));
        }
        // The elbow's local hinge turns toward +Z in the original T pose.
        static Quaternion ArmFrame(Vector3 v,Vector3 normal,int side){
            Vector3 x=v.normalized*side,y=-normal*side;
            return Quaternion.LookRotation(Vector3.Cross(x,y),y);
        }
        void Reach(int side,Vector3 wrist,Vector3 pole,Quaternion palm,float weight){
            int i=side<0?10:44;
            var shoulder=Pos(i);
            Bend(i,wrist,pole);
            Vector3 first=Pos(i+2)-shoulder,second=Pos(i+4)-Pos(i+2);
            var normal=Vector3.Cross(first,second).normalized;
            if(normal.sqrMagnitude<.001f)normal=Vector3.Cross(pole,first).normalized;
            var fore=ArmFrame(second,normal,side);
            Set(i,ArmFrame(first,normal,side));Set(i+2,fore);
            Set(i+4,Quaternion.Slerp(fore,palm,weight));
            var twist=Quaternion.Inverse(fore)*palm;
            float curl=DeltaAngle(0,2*Atan2(twist.x,twist.w)*Rad2Deg);
            Rig.Joint(i+3).localRotation=X(Clamp(curl,-93,93)*weight*.55f);
            Rig.Joint(i+5).localRotation=Y(side*21);
            for(int digit=0;digit<4;digit++){
                int m=i+8+4*digit;
                Rig.Joint(m+1).localRotation=Z(-side*(1-weight)*15);
                Rig.Joint(m+2).localRotation=Z(-side*(1-weight)*20);
            }
        }
        void Roll(float clock){
            float k=clock/rollTime;
            bool back=RiseFrom==RestPose.Supine;
            float a=back?180:90;
            float turn=a*(1-S(.075f,.96f,k)),top=a*(1-S(.14f,1,k));
            float x=-sideSign*Travel(RiseFrom)*(1-S(.08f,.96f,k));
            float height=.148f+.045f*Sin(turn*Deg2Rad)+.017f*(1-S(.15f,.84f,k));
            var hip=joints[0];
            hip.localPosition=V(x,height,0);
            hip.localRotation=X(90)*Y(sideSign*turn);
            Rig.Joint(1).localRotation=Y((top-turn)*sideSign*.48f);
            Rig.Joint(2).localRotation=Y((top-turn)*sideSign*.52f);
            Rig.Joint(4).localRotation=X(10*Arc(0,.72f,k))*Y(-sideSign*12*Arc(0,1,k));
            Rig.Joint(5).localRotation=X(14*Arc(0,.69f,k)-11*S(.77f,1,k))*Y(20*sideSign*S(.74f,1,k));
            for(int s=-1;s<=1;s+=2){
                int leg=s<0?34:68;
                bool upper=s==sideSign;
                float fold=(upper?1:.065f)*(back?S(0,.30f,k):1)*(1-S(.33f,.98f,k));
                float curl=(upper?26:14)*(1-S(.36f,.97f,k));
                Rig.Joint(leg).localRotation=X(-4-51*fold+4*S(.45f,1,k))*Z(s*(upper?5:1));
                Rig.Joint(leg+2).localRotation=X(15+87*fold);
                Rig.Joint(leg+4).localRotation=X(35-curl-29*fold);
                float r=top*Deg2Rad;
                float swing=back?S(.015f,.56f,k):1;
                float plant=S(back?.54f:.14f,1,k);
                Vector3 goal;
                if(!upper){
                    float angle=PI*swing;
                    goal=V(x+sideSign*(.47f+.25f*Sin(angle)),.052f,.015f+.84f*swing);
                }else{
                    goal=V(x+sideSign*(.46f*Cos(r)),.066f+.273f*Sin(r),.018f+.39f*swing);
                }
                goal=Mix(goal,V(s*.298f,.033f,.495f),plant);
                goal.y+=.13f*Arc(back?.53f:.12f,1,k);
                // Sweep the resting palm parallel to the floor before it takes weight.
                goal.y+=.022f*(1-plant);
                Vector3 hint=Mix(V(s*Cos(r),.45f,-.5f),V(s*.72f,.42f,-1),plant);
                Reach(s,goal,hint,Y(-s*88),plant);
                var palm=Rig.Joint(s<0?14:48);
                Vector3 fingers=transform.InverseTransformDirection(palm.right*s);
                float horizontal=Vector3.ProjectOnPlane(fingers,Vector3.up).magnitude;
                if(fingers.y<-.12f&&horizontal>.01f){
                    var tangent=Vector3.ProjectOnPlane(fingers,Vector3.up).normalized;
                    var aim=Vector3.Slerp(fingers,tangent,S(-.12f,-.41f,fingers.y));
                    palm.rotation=Quaternion.FromToRotation(transform.TransformDirection(fingers),transform.TransformDirection(aim))*palm.rotation;
                }
            }
        }
        void Push(float t){
            float press=S(.09f,.84f,t),tuck=S(.34f,1.13f,t),plant=S(1.11f,1.84f,t);
            float rise=S(1.82f,2.77f,t),step=S(2.23f,2.85f,t);
            float upper=82-86*tuck;
            float tilt=90-10*press-6*tuck-45*plant-23*rise;
            float go=S(1.67f,2.66f,t);
            float px=-sideSign*(.058f*Arc(.82f,1.81f,t)-.056f*Arc(1.57f,2.83f,t));
            float pz=-.095f*tuck+.12f*plant+.303f*go;
            float py=.084f+.43f*Cos(upper*Deg2Rad)+.021f*Cos(tilt*Deg2Rad);
            py=Lerp(py,.902f,rise);
            var hip=joints[0];
            hip.localPosition=V(px,py,pz);hip.localRotation=X(tilt)*Y(-sideSign*8*Arc(.77f,2.34f,t));
            float arch=-16*press+13*tuck+4*plant+8*Arc(1.64f,2.48f,t);
            Rig.Joint(1).localRotation=X(arch*.39f);
            Rig.Joint(2).localRotation=X(arch*.31f);
            Rig.Joint(3).localRotation=X(arch*.3f)*Z(-sideSign*6*Arc(.85f,1.82f,t));
            Rig.Joint(4).localRotation=X(-5-11*press+10*plant+5*rise);
            Rig.Joint(5).localRotation=X(-11-10*press+11*plant+9*rise)*Y(20*sideSign*(1-S(0,.41f,t)));
            for(int s=-1;s<=1;s+=2){
                bool front=s==sideSign;
                int leg=s<0?34:68;
                float knee=upper;
                var hipPos=Pos(leg);
                Vector3 shin=hipPos+V(s*.044f,-.426f*Cos(knee*Deg2Rad),-.426f*Sin(knee*Deg2Rad));
                float ankleY=.178f+.042f*tuck+.052f*Arc(.17f,1.04f,t);
                float dz=Sqrt(Max(.01f,.421f*.421f-(ankleY-shin.y)*(ankleY-shin.y)));
                var ankle=V(s*.143f,ankleY,shin.z-dz);
                float foot=151-90*S(.25f,.99f,t);
                if(front){
                    ankle=Mix(ankle,V(s*.135f,.094f,FinishZ),plant);
                    ankle.x+=s*.171f*Sin(plant*PI);
                    ankle.y+=.133f*Sin(plant*PI);
                    foot*=1-plant;
                }else{
                    ankle=Mix(ankle,V(s*.14f,.213f,-.431f),S(1.17f,1.96f,t));
                    ankle=Mix(ankle,V(s*.104f,.094f,FinishZ),step);
                    ankle.y+=.119f*Sin(step*PI);
                    foot+=8*plant;foot*=1-step;
                }
                Vector3 pole=V(s*(.154f+(front?.48f*Sin(plant*PI):0)),-(1-tuck),.17f+tuck);
                Bend(leg,ankle,pole);
                Set(leg+4,Y(s*6)*X(foot));
                float release=front?S(1.12f,1.73f,t):S(1.43f,2.05f,t);
                var palm=V(s*.298f,.033f,.495f);
                var reach=front?V(s*.215f,.56f,.324f):V(s*.355f,.545f,.17f);
                var goal=Mix(palm,reach,release);
                goal.x+=s*.078f*Sin(PI*release);
                goal=Mix(goal,V(s*.306f,py-.028f,pz+.142f),S(1.8f,2.78f,t));
                var hint=Mix(V(s*.72f,.42f,-1),V(s*.64f,-.77f,-1),release);
                Reach(s,goal,hint,Y(-s*88),1-release);
            }
        }
    }
}
