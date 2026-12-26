using UnityEngine;
using static UnityEngine.Mathf;
namespace Axis75.Gameplay {
    // Derived from the CMU Graphics Lab database, NSF EIA-0196217.
    [DefaultExecutionOrder(91),RequireComponent(typeof(AxisRig)),DisallowMultipleComponent]
    public sealed partial class AxisPerformance: MonoBehaviour {
        public enum Take { None,Handshake,Stumble,Salsa,Turn,Breaking,Slip,ForwardFall,Limp,GuardAbdomen,Tango }
        public Take take;
        [Tooltip("Place both roots at the same origin and orientation. Only the leader needs this component.")]
        public AxisRig partner;
        [Range(.05f,2)] public float speed=1;
        public bool loop;
        public float Seconds{get;private set;}
        public bool Active{get;private set;}
        public bool ImportedTango=>take==Take.Tango&&first!=null;
        public float Rate=>ImportedTango?100:120;
        public int Frames=>first?.frames??(Active&&take==Take.Tango?961:0);
        public float Duration=>Max(0,Frames-1)/Rate;
        static readonly string[] Lead={"","18_01","22_12","60_01","05_02","90_28","90_18","90_16","77_19","91_26"};
        static readonly string[] Follow={"","19_01","23_12","61_01","","","","","",""};
        static readonly int[] keys={0,1,2,3,4,5,10,12,14,34,36,38,44,46,48,68,70,72};
        sealed class Track {
            public AxisRig rig;
            public AxisImpactRig impact;
            public float scale;
            public int frames;
            readonly float[] pose,ground,body;
            readonly bool secondShape;
            const int Stride=75;
            public Track(AxisRig actor,string id,TextAsset source=null){
                rig=actor;var profile=actor.GetComponent<BodyProfile>();secondShape=profile&&profile.bodyType==BodyType.Female;impact=rig.GetComponent<AxisImpactRig>();
                var bytes=(source?source:Resources.Load<TextAsset>("AxisCapture/"+id)).bytes;
                frames=bytes.Length/(4*Stride);
                pose=new float[frames*Stride];System.Buffer.BlockCopy(bytes,0,pose,0,bytes.Length);
                var calibration=source?null:Resources.Load<TextAsset>("AxisCapture/"+id+"_body");
                if(calibration){
                    body=new float[frames*5];
                    System.Buffer.BlockCopy(calibration.bytes,0,body,0,calibration.bytes.Length);
                }
                var contact=source?null:Resources.Load<TextAsset>("AxisCapture/"+id+"_floor");
                if(contact){ground=new float[frames*2];System.Buffer.BlockCopy(contact.bytes,0,ground,0,contact.bytes.Length);}
                scale=(rig.Joint(36).localPosition.magnitude+rig.Joint(38).localPosition.magnitude)/.883f;
            }
            Quaternion Q(int i)=>new Quaternion(pose[i],pose[i+1],pose[i+2],pose[i+3]);
            public void Set(float frame,bool floor,bool solo){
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
                float Metric(int k)=>Lerp(body[5*i+k],body[5*j+k],f);
                if(body!=null&&solo)rig.Joint(0).localPosition=new Vector3(Metric(3),y,Metric(4));
                for(int k=0;k<keys.Length;k++){
                    int d=3+4*k;
                    if(k==6&&body!=null){
                        var hips=(rig.Joint(34).position+rig.Joint(68).position)*.5f;
                        var target=rig.transform.TransformDirection(new Vector3(Metric(0),Metric(1),Metric(2)));
                        var spine=rig.Joint(1);
                        var head=rig.Joint(5).rotation;
                        for(int pass=0;pass<2;pass++){
                            var axis=rig.Joint(4).position-hips;
                            spine.rotation=Quaternion.FromToRotation(axis,target)*spine.rotation;
                        }
                        rig.Joint(5).rotation=head;
                    }
                    rig.Joint(keys[k]).rotation=rig.transform.rotation*Quaternion.Slerp(Q(a+d),Q(b+d),f);
                }
            }
        }
        Track first,second;
        AxisRig leader,boundPartner;
        AxisImpactRig ownerImpact,otherImpact;
        public TextAsset tangoLead,tangoFollow;
        public bool mirrorLimp;
        AxisActivity injury,partnerInjury;
        void Reflect(){
            var root=leader.Joint(0);
            var position=root.localPosition;position.x=-position.x;root.localPosition=position;
            Quaternion Flip(Quaternion q)=>new Quaternion(q.x,-q.y,-q.z,q.w);
            for(int i=0;i<7;i++)leader.Joint(i).localRotation=Flip(leader.Joint(i).localRotation);
            for(int i=7;i<=40;i++){
                var a=leader.Joint(i);var b=leader.Joint(i+34);
                var rotation=a.localRotation;
                a.localRotation=Flip(b.localRotation);b.localRotation=Flip(rotation);
            }
        }
        Take current;
        public void Play(Take next){
            take=next;Seconds=0;Bind();
        }
        void OnDisable(){first=second=null;Active=false;current=Take.None;}
        public bool PlayGuarded(AxisActivity load){
            if(!load)return false;
            if(load.abdomen>.15f&&load.abdomen<.8f&&Max(load.left.Leg,load.right.Leg)<.15f){load.Play(AxisActivity.Move.Off);Play(Take.GuardAbdomen);return true;}
            if(Max(load.left.Leg,load.right.Leg)>.15f&&Max(load.left.Leg,load.right.Leg)<.8f&&Min(load.left.Leg,load.right.Leg)<.15f){
                mirrorLimp=load.left.Leg>load.right.Leg;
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
            int k=(int)take;var actor=leader=GetComponent<AxisRig>();
            injury=GetComponent<AxisActivity>();
            ownerImpact=GetComponent<AxisImpactRig>();
            boundPartner=partner;partnerInjury=partner?partner.GetComponent<AxisActivity>():null;
            otherImpact=partner?partner.GetComponent<AxisImpactRig>():null;
            if(take==Take.Tango){
                if(!partner||actor==partner)return;
                if(tangoLead&&tangoFollow){
                    if(tangoLead.bytes.Length!=tangoFollow.bytes.Length||tangoLead.bytes.Length%300!=0||tangoLead.bytes.Length<600)return;
                    first=new Track(actor,"",tangoLead);second=new Track(partner,"",tangoFollow);
                }
                Active=true;return;
            }
            if(Follow[k]!=""&&(!partner||partner==actor))return;
            first=new Track(actor,Lead[k]);
            if(Follow[k]!="")second=new Track(partner,Follow[k]);
            Active=true;
        }
        void LateUpdate(){
            if(current!=take||take!=Take.None&&boundPartner!=partner)Play(take);
            if(!Active)return;
            if(second!=null&&!second.rig){Play(Take.None);return;}
            if(ownerImpact&&ownerImpact.Busy||(second!=null||take==Take.Tango)&&otherImpact&&otherImpact.Busy){Play(Take.None);return;}
            bool interrupt=injury&&injury.enabled&&injury.reactToDamage&&injury.ShouldInterrupt(take);
            bool partnerStop=(second!=null||take==Take.Tango)&&partnerInjury&&partnerInjury.enabled&&partnerInjury.reactToDamage&&partnerInjury.ShouldInterrupt(take);
            if(interrupt||partnerStop){
                Play(Take.None);
                if(interrupt)injury.Play(AxisActivity.Move.GuardedWalk);
                if(partnerStop)partnerInjury.Play(AxisActivity.Move.GuardedWalk);
                return;
            }
            Sample(Seconds);
            Seconds+=Time.deltaTime*speed;
            Seconds=loop?Repeat(Seconds,Duration):Min(Duration,Seconds);
        }
        public float PalmGap{get;private set;}
        public void Sample(float time,bool floor=true){
            if(!Active||!float.IsFinite(time))return;
            PalmGap=OverlapBefore=OverlapAfter=Correction=0;
            if(take==Take.Tango&&!partner)return;
            if(take==Take.Tango&&!ImportedTango){Dance(Clamp(time,0,8));return;}
            float frame=Clamp(time*Rate,0,Frames-1);
            first.Set(frame,floor,second==null);second?.Set(frame,floor,false);
            if(take==Take.Limp&&mirrorLimp)Reflect();
            if(take==Take.Tango&&floor){Plant(leader);Plant(partner);}
            if(second!=null)Separate();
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
