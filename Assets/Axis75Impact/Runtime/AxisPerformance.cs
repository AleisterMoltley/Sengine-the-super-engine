using UnityEngine;
using static UnityEngine.Mathf;
namespace Axis75.Gameplay {
    // Derived from the CMU Graphics Lab database, NSF EIA-0196217.
    [DefaultExecutionOrder(91),RequireComponent(typeof(AxisRig)),DisallowMultipleComponent]
    public sealed class AxisPerformance: MonoBehaviour {
        public enum Take { None,Handshake,Stumble,Salsa,Turn,Breaking,Slip,ForwardFall,Limp,GuardAbdomen }
        public Take take;
        [Tooltip("Place both roots at the same origin and orientation. Only the leader needs this component.")]
        public AxisRig partner;
        [Range(.05f,2)] public float speed=1;
        public bool loop;
        public float Seconds{get;private set;}
        public bool Active{get;private set;}
        public int Frames=>first?.frames??0;
        public float Duration=>Max(0,Frames-1)/120f;
        static readonly string[] Lead={"","18_01","22_12","60_01","05_02","90_28","90_18","90_16","77_19","91_26"};
        static readonly string[] Follow={"","19_01","23_12","61_01","","","","","",""};
        static readonly int[] keys={0,1,2,3,4,5,10,12,14,34,36,38,44,46,48,68,70,72};
        sealed class Track {
            public AxisRig rig;
            public AxisImpactRig impact;
            public float scale;
            public int frames;
            readonly float[] pose,ground;
            readonly bool secondShape;
            const int Stride=75;
            public Track(AxisRig actor,string id){
                rig=actor;var profile=actor.GetComponent<BodyProfile>();secondShape=profile&&profile.bodyType==BodyType.Female;impact=rig.GetComponent<AxisImpactRig>();
                var bytes=Resources.Load<TextAsset>("AxisCapture/"+id).bytes;
                frames=bytes.Length/(4*Stride);
                pose=new float[frames*Stride];System.Buffer.BlockCopy(bytes,0,pose,0,bytes.Length);
                var contact=Resources.Load<TextAsset>("AxisCapture/"+id+"_floor");
                if(contact){ground=new float[frames*2];System.Buffer.BlockCopy(contact.bytes,0,ground,0,contact.bytes.Length);}
                scale=(rig.Joint(36).localPosition.magnitude+rig.Joint(38).localPosition.magnitude)/.883f;
            }
            Quaternion Q(int i)=>new Quaternion(pose[i],pose[i+1],pose[i+2],pose[i+3]);
            public void Set(float frame,bool floor){
                rig.ResetPose();
                int i=(int)frame,j=Min(frames-1,i+1),a=i*Stride,b=j*Stride;
                float f=frame-i;
                float At(int k)=>Lerp(pose[a+k],pose[b+k],f);
                float y=At(1)*scale;
                if(floor&&ground!=null){
                    int offset=secondShape?frames:0;
                    y+=scale*Lerp(ground[offset+i],ground[offset+j],f);
                }
                rig.Joint(0).localPosition=new Vector3(At(0)*.93f,y,At(2)*.93f);
                for(int k=0;k<keys.Length;k++){
                    int d=3+4*k;
                    rig.Joint(keys[k]).rotation=rig.transform.rotation*Quaternion.Slerp(Q(a+d),Q(b+d),f);
                }
            }
        }
        Track first,second;
        Take current;
        public void Play(Take next){
            take=next;Seconds=0;Bind();
        }
        void OnDisable(){first=second=null;Active=false;current=Take.None;}
        public bool PlayGuarded(AxisActivity load){
            if(!load)return false;
            if(load.right.Leg>.15f&&load.right.Leg<.8f&&load.left.Leg<.15f){
                load.Play(AxisActivity.Move.Off);
                Play(Take.Limp);
                return true;
            }
            Play(Take.None);
            load.Play(AxisActivity.Move.GuardedWalk);
            return false;
        }
        void Bind(){
            Active=false;first=second=null;current=take;
            if(take==Take.None)return;
            int k=(int)take;var actor=GetComponent<AxisRig>();
            if(Follow[k]!=""&&(!partner||partner==actor))return;
            first=new Track(actor,Lead[k]);
            if(Follow[k]!="")second=new Track(partner,Follow[k]);
            Active=true;
        }
        void LateUpdate(){
            if(current!=take||second!=null&&second.rig!=partner||!Active&&take!=Take.None&&partner)Play(take);
            if(!Active)return;
            if(second!=null&&!second.rig){Play(Take.None);return;}
            if(first.impact&&first.impact.Busy||second!=null&&second.impact&&second.impact.Busy){Play(Take.None);return;}
            Sample(Seconds);
            Seconds+=Time.deltaTime*speed;
            Seconds=loop?Repeat(Seconds,Duration):Min(Duration,Seconds);
        }
        public float PalmGap{get;private set;}
        public void Sample(float time,bool floor=true){
            if(!Active||!float.IsFinite(time))return;
            float frame=Clamp(time*120,0,Frames-1);
            first.Set(frame,floor);second?.Set(frame,floor);
            PalmGap=0;
            if(take==Take.Handshake){
                float w=SmoothStep(0,1,InverseLerp(49,92,frame))*(1-SmoothStep(0,1,InverseLerp(155,194,frame)));
                if(w>0)Join(first,second,48,48,w);
            }
            if(take==Take.Salsa){
                float w=1-SmoothStep(0,1,InverseLerp(.21f,.31f,Vector3.Distance(first.rig.Joint(48).position,second.rig.Joint(14).position)));
                if(w>0)Join(first,second,48,14,w);
            }
        }
        void Join(Track a,Track b,int left,int right,float w){
            Transform x=a.rig.Joint(left),y=b.rig.Joint(right);
            Vector3 axis=(b.rig.Joint(right-4).position-a.rig.Joint(left-4).position).normalized;
            Vector3 mid=(x.position+y.position)*.5f;
            // The common palm centre lies on two spheres set by captured shoulder-to-wrist reach.
            // Project onto their intersection circle, keeping the point nearest the recorded hands.
            Vector3 shoulderA=a.rig.Joint(left-4).position,shoulderB=b.rig.Joint(right-4).position;
            Vector3 origin=shoulderA+axis*(.074f*a.scale*a.rig.transform.lossyScale.x);
            Vector3 end=shoulderB-axis*(.074f*b.scale*b.rig.transform.lossyScale.x);
            float ra=Vector3.Distance(shoulderA,x.position),rb=Vector3.Distance(shoulderB,y.position);
            float span=Vector3.Distance(origin,end);
            if(span>.04f&&Vector3.Dot(end-origin,axis)>0){
                float along=Clamp((ra*ra-rb*rb+span*span)/(2*span),0,span);
                var radial=Vector3.ProjectOnPlane(mid-origin,axis);
                float radius=Sqrt(Max(0,ra*ra-along*along));
                var point=origin+axis*along+radial.normalized*radius;
                mid=Vector3.Lerp(mid,point,SmoothStep(0,1,InverseLerp(.015f,.075f,radial.magnitude)));
            }
            if(take==Take.Salsa){
                // Ease out of contact if either performer would have to overextend.
                float miss=Max(Abs(Vector3.Distance(mid,origin)-ra),Abs(Vector3.Distance(mid,end)-rb));
                w*=1-SmoothStep(0,1,InverseLerp(.00025f,.003f,miss));
                if(w<=0)return;
            }
            void Reach(Track tr,int k,Vector3 dir){
                var r=tr.rig;var wrist=r.Joint(k);int sign=k==48?1:-1;
                float d=.074f*tr.scale*r.transform.lossyScale.x;
                var rot=Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up,dir).normalized,Vector3.Cross(Vector3.up,dir)*sign);
                var target=mid-dir*d;
                var q=wrist.rotation;
                var shoulder=r.Joint(k-4);var elbow=r.Joint(k-2);
                var source=wrist.position-shoulder.position;
                var aim=Vector3.Slerp(source,target-shoulder.position,w);
                var pole=Quaternion.FromToRotation(source,aim)*(elbow.position-shoulder.position);
                AxisRig.Solve(shoulder,elbow,wrist,shoulder.position+aim,pole);
                wrist.rotation=Quaternion.Slerp(q,rot,w);
                for(int n=k+5;n<=k+17;n+=4)for(int j=0;j<3;j++)
                    r.Joint(n+j).localRotation=Quaternion.AngleAxis(-sign*w*(j==1?50:26),Vector3.forward);
            }
            Reach(a,left,axis);Reach(b,right,-axis);
            PalmGap=Vector3.Distance(x.TransformPoint(Vector3.right*(.074f*a.scale)),y.TransformPoint(Vector3.right*((right==48?1:-1)*.074f*b.scale)));
        }
    }
}
