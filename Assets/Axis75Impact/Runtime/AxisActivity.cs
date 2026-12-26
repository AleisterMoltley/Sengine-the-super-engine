using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75.Gameplay {
    // All procedural targets are in rig space. External contacts are world-space wrist/ankle frames.
    [DefaultExecutionOrder(90),RequireComponent(typeof(AxisRig)),DisallowMultipleComponent]
    public sealed partial class AxisActivity : MonoBehaviour {
        public enum Move { Off, Golf, Forehand, Drive, Motorcycle, Cycle, Jump, DolphinDive, FreeFall,
            Scratch, HighFive, Tango, Breaking, JabCross, BowStance, Reach, GuardedWalk }
        public enum BreakStyle { Rotation, Helicopter, HandstandKicks, Footwork, SupportDrill }
        [Tooltip("One-shot floor sequences. SupportDrill retains the original looping exercise and wrist/ankle targets.")]
        public BreakStyle breakingStyle;
        static readonly string[] BreakClips={"90_28","85_08","85_05","85_04"};
        AxisPerformance.Track breakTrack;
        BreakStyle loadedStyle;
        bool UsesDrill=>breakingStyle==BreakStyle.SupportDrill||leftWrist||rightWrist||leftAnkle||rightAnkle;
        public float ClipDuration(Move move){
            if(move!=Move.Breaking)return Duration(move);
            if(UsesDrill)return 2.4f;
            return (BreakFrames-1)/120f;
        }
        public int BreakFrames{
            get{
                if(UsesDrill)return 289;
                if(!rig)rig=GetComponent<AxisRig>();
                if(breakTrack==null||loadedStyle!=breakingStyle){
                    breakTrack=new AxisPerformance.Track(rig,BreakClips[(int)breakingStyle]);
                    loadedStyle=breakingStyle;
                }
                return breakTrack.frames;
            }
        }
        void Floorwork(float u){
            int count=BreakFrames;
            breakTrack.Set(u*(count-1),true,true);
        }
        public Move action;
        public Transform leftWrist,rightWrist,leftAnkle,rightAnkle;
        public bool loop=false, reactToDamage=true;
        [Range(0,2)] public float speed=1;
        [System.Serializable] public struct Load {
            [Range(0,1)] public float shoulder,grip,knee,ankle;
            public float Leg=>Max(knee,ankle);
            public float Arm=>Max(shoulder,grip);
        }
        public Load left,right;
        [Range(0,1)] public float abdomen;
        public float Mobility=>Max(abdomen,Max(left.Leg,right.Leg));
        public bool ShouldInterrupt(AxisPerformance.Take motion){
            if(motion==AxisPerformance.Take.ForwardFall||motion==AxisPerformance.Take.Slip)return false;
            if(Mobility>=.8f)return true;
            if(motion==AxisPerformance.Take.Limp||motion==AxisPerformance.Take.GuardAbdomen)return false;
            return Mobility>.35f||Max(left.Arm,right.Arm)>.45f;
        }
        // The game decides when treatment or rest restores function.
        public void RestoreCapacity(float amount){
            if(!float.IsFinite(amount)||amount<=0)return;
            Load Reduce(Load l){
                l.grip=Max(0,l.grip-amount);l.knee=Max(0,l.knee-amount);
                l.shoulder=Max(0,l.shoulder-amount);l.ankle=Max(0,l.ankle-amount);return l;
            }
            left=Reduce(left);right=Reduce(right);abdomen=Max(0,abdomen-amount);
        }
        // Flexion landmarks in degrees. CMU 64_01, 16_01, 141_22, 13_17.
        static readonly float[] lead={28,28,28,28,27,25,35,39,30,14,76,91,64};
        static readonly float[] trail={20,20,20,21,32,77,106,110,99,26,59,83,68};
        static readonly float[] hopL={26,26,30,37,26,30,32,36,22,24,31,34,30};
        static readonly float[] hopR={31,31,37,45,40,32,33,34,26,30,35,36,32};
        static readonly float[] slap={33,32,32,43,65,112,134,44,71,70,50,15,44};
        static float Curve(float[] a,float phase){
            float q=Clamp01(phase)*(a.Length-1);
            int i=Min((int)q,a.Length-2);
            return Lerp(a[i],a[i+1],q-i);
        }
        float Radius(int b,float degrees){
            float x=Vector3.Distance(Local(b),Local(b+2)),y=Vector3.Distance(Local(b+2),Local(b+4));
            return Sqrt(x*x+y*y+2*x*y*Cos(Deg2Rad*degrees));
        }
        // Intersect two reach spheres to keep both wrists on one handle.
        Vector3 Club(Vector3 goal,Vector3 offset,float phase){
            var l=Local(10)+offset;var r=Local(44)-offset;var axis=(r-l).normalized;
            float d=Max(.001f,(r-l).magnitude),a=Radius(10,Curve(lead,phase)),b=Radius(44,Curve(trail,phase));
            float k=Clamp((a*a-b*b+d*d)/(2*d),-a,a);
            var centre=l+axis*k;
            return centre+Vector3.ProjectOnPlane(goal-centre,axis).normalized*Sqrt(Max(0,a*a-k*k));
        }
        // World-space handle frames. Local +Z follows the shaft, +Y points out of the palm.
        public Pose LeftGrip{get;private set;}
        public Pose RightGrip{get;private set;}
        public bool HasLeftGrip{get;private set;}
        public bool HasRightGrip{get;private set;}
        public float GripRadius{get;private set;}
        public float GripError{get;private set;}
        public Transform leftHandle,rightHandle;
        [Range(.012f,.02f)] public float handleRadius=.016f;
        Vector3 Palm(int s,float h)=>new Vector3(.071f*s,-.018f-handleRadius,0)*(h/.966f);
        SkinnedMeshRenderer body;
        Mesh original,padded;
        int pad;
        void ClearPads(){
            if(!body||!padded||body.sharedMesh!=padded)return;
            body.SetBlendShapeWeight(pad,0);body.SetBlendShapeWeight(pad+1,0);
        }
        // Compress only the palm pad. Keep the original mesh and every authored shape intact.
        void Compress(int side){
            if(!padded){
                var profile=GetComponent<BodyProfile>();
                body=profile?profile.Skin:null;
                if(!body||!body.sharedMesh||!body.sharedMesh.isReadable)return;
                original=body.sharedMesh;pad=original.blendShapeCount;
                padded=Instantiate(original);padded.name=original.name+" (grip)";
                var positions=original.vertices;var weights=original.boneWeights;var bones=body.bones;
                for(int s=-1;s<=1;s+=2){
                    int j=System.Array.IndexOf(bones,B(s<0?14:48));
                    var delta=new Vector3[positions.Length];
                    if(j>=0){
                        var bind=original.bindposes[j];var inverse=bind.inverse;
                        for(int v=0;v<delta.Length;v++){
                            if(weights[v].boneIndex0!=j)continue;
                            Vector3 point=bind.MultiplyPoint3x4(positions[v]);
                            float dx=point.x*s-.071f;
                            if(Abs(dx)>.026f||Abs(point.z)>.058f)continue;
                            float surface=-.034f+Sqrt(Max(0,.017f*.017f-dx*dx));
                            if(point.y<surface)delta[v]=inverse.MultiplyVector(Vector3.up*(surface-point.y)/Max(.5f,weights[v].weight0));
                        }
                    }
                    padded.AddBlendShapeFrame(s<0?"PalmContactL":"PalmContactR",100,delta,null,null);
                }
                body.sharedMesh=padded;
            }
            if(body&&body.sharedMesh==padded)body.SetBlendShapeWeight(pad+(side<0?0:1),100);
        }
        void OnDestroy(){
            if(body&&body.sharedMesh==padded)body.sharedMesh=original;
            if(padded){if(Application.isPlaying)Destroy(padded);else DestroyImmediate(padded);}
        }
        void Close(int b,int s,float h,Quaternion rotation,Vector3 centre){
            Compress(s);
            var wrist=B(b+4);
            wrist.rotation=transform.rotation*rotation;
            var grip=new Pose(transform.TransformPoint(centre),wrist.rotation);
            GripError=Max(GripError,Vector3.Distance(wrist.TransformPoint(Palm(s,h)),grip.position));
            if(s<0){LeftGrip=grip;HasLeftGrip=true;}else{RightGrip=grip;HasRightGrip=true;}
            GripRadius=handleRadius*h/.966f*transform.lossyScale.x;
            float size=InverseLerp(.012f,.02f,handleRadius);
            for(int f=0;f<4;f++){
                int k=b+9+4*f;
                Vector3 compact=f switch {0=>new(82,67,47),1=>new(93,64,65),2=>new(85,64,57),_=>new(68,57,50)};
                Vector3 regular=f switch {0=>new(75,56,42),1=>new(85,54,58),2=>new(78,53,50),_=>new(61,46,45)};
                Vector3 wide=f switch {0=>new(69,48,38),1=>new(78,46,52),2=>new(71,45,46),_=>new(56,37,40)};
                var curl=size<.5f?Vector3.Lerp(compact,regular,2*size):Vector3.Lerp(regular,wide,2*size-1);
                for(int j=0;j<3;j++)B(k+j).localRotation=Quaternion.AngleAxis(-s*curl[j],Vector3.forward);
            }
            // Oppose the thumb across the index side of the handle.
            var thumb=B(b+5);var middle=B(b+6);var tip=B(b+7);
            var target=wrist.TransformPoint(new Vector3(.031f*s,-.057f,.042f)*(h/.966f));
            thumb.rotation=Quaternion.FromToRotation(middle.position-thumb.position,target-thumb.position)*thumb.rotation;
            target=wrist.TransformPoint(new Vector3(.063f*s,-.068f,.032f)*(h/.966f));
            middle.rotation=Quaternion.FromToRotation(tip.position-middle.position,target-middle.position)*middle.rotation;
            tip.localRotation=Quaternion.Euler(0,s*36,-s*12);
        }
        static readonly Vector3 PedalOffset=new(0,-.093f,.122f);
        // World-space shoe contacts after a successful Cycle sample.
        public Vector3 LeftPedal=>B(38).TransformPoint(PedalOffset*stanceHeight);
        public Vector3 RightPedal=>B(72).TransformPoint(PedalOffset*stanceHeight);
        float stanceHeight;
        public float Seconds{get;private set;}
        public bool Blocked{get;private set;}
        public int WorstJoint{get;private set;}
        public float MaxReachError{get;private set;}
        public float TravelSpeed=>Blocked||action!=Move.GuardedWalk?0:1.35f*(1-.8f*Mobility)*speed;
        AxisRig rig;
        AxisImpactRig impact;
        Damageable life;
        Move previous;
        const float Tau=2*PI;
        Transform B(int n)=>rig.Joint(n);
        Vector3 Local(int n)=>transform.InverseTransformPoint(B(n).position);
        static float E(float u,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,u));
        static float Pulse(float u,float a,float b,float c)=>E(u,a,b)*(1-E(u,b,c));
        public static float Duration(Move m)=>m switch {
            Move.Golf=>3.7f, Move.Forehand=>1.48f, Move.Cycle=>.8f, Move.Jump=>2.65f,
            Move.JabCross=>1.28f, Move.Tango=>3.2f, Move.Breaking=>769f/120, Move.GuardedWalk=>1f,
            Move.DolphinDive=>.86f,Move.Drive or Move.Motorcycle=>4f,_=>2f
        };
        void OnEnable(){
            rig=GetComponent<AxisRig>();impact=GetComponent<AxisImpactRig>();life=GetComponent<Damageable>();
            if(life){life.Damaged+=Hit;life.LifeReset+=Clear;}
        }
        void OnDisable(){
            HasLeftGrip=HasRightGrip=false;ClearPads();
            if(life){life.Damaged-=Hit;life.LifeReset-=Clear;}
            if(previous!=Move.Off&&rig&&(!impact||!impact.Busy))rig.StandAfterFall();
            previous=Move.Off;
        }
        public void Clear(){left=right=default;abdomen=0;Blocked=false;}
        public void Play(Move next){action=next;Seconds=0;Blocked=false;}
        void Hit(HitReport h){
            if(!reactToDamage||h.health<=0)return;
            ApplyRestriction(h.zone,h.health/45);
        }
        public void ApplyRestriction(BodyZone zone,float amount){
            if(!float.IsFinite(amount)||amount<=0)return;
            float v=Clamp01(amount);
            switch(zone){
                case BodyZone.Abdomen:case BodyZone.Pelvis:abdomen=Clamp01(abdomen+v);break;
                case BodyZone.LeftShoulder:case BodyZone.LeftUpperArm:left.shoulder=Clamp01(left.shoulder+v);break;
                case BodyZone.RightShoulder:case BodyZone.RightUpperArm:right.shoulder=Clamp01(right.shoulder+v);break;
                case BodyZone.LeftHand:case BodyZone.LeftForearm:left.grip=Clamp01(left.grip+v);break;
                case BodyZone.RightHand:case BodyZone.RightForearm:right.grip=Clamp01(right.grip+v);break;
                case BodyZone.LeftThigh:case BodyZone.LeftShin:left.knee=Clamp01(left.knee+v);break;
                case BodyZone.RightThigh:case BodyZone.RightShin:right.knee=Clamp01(right.knee+v);break;
                case BodyZone.LeftFoot:left.ankle=Clamp01(left.ankle+v);break;
                case BodyZone.RightFoot:right.ankle=Clamp01(right.ankle+v);break;
                default:return;
            }
            if(action==Move.Off&&(!impact||!impact.Busy))Play(Move.GuardedWalk);
        }
        void LateUpdate(){
            if(impact&&impact.Busy){HasLeftGrip=HasRightGrip=false;ClearPads();previous=action=Move.Off;return;}
            if(action!=previous){Seconds=0;previous=action;Blocked=false;}
            if(action==Move.Off){ClearPads();HasLeftGrip=HasRightGrip=false;Blocked=false;return;}
            float d=ClipDuration(action);
            Sample(action,Seconds/d);
            Seconds+=Time.deltaTime*speed*(action==Move.GuardedWalk?AxisRig.Frequency(1.35f*(1-.8f*Mobility)):1);
            Seconds=(loop&&(action!=Move.Breaking||UsesDrill))||action==Move.GuardedWalk?Repeat(Seconds,d):Min(d,Seconds);
        }
        public void ReleaseToGravity(Vector3 worldVelocity){
            if(!impact||impact.Busy||!float.IsFinite(worldVelocity.sqrMagnitude))return;
            if(action!=Move.Off)Sample(action,Seconds/ClipDuration(action));
            action=previous=Move.Off;
            impact.Collapse(BodyZone.Pelvis,Vector3.zero,0);
            if(impact.Falling)for(int i=0;i<AxisImpactRig.LinkCount;i++)
                impact.Link(i).linearVelocity=worldVelocity;
        }
        public void Sample(Move m,float phase){
            if(!rig)rig=GetComponent<AxisRig>();
            ClearPads();HasLeftGrip=HasRightGrip=false;GripError=0;
            if(m==Move.Off||impact&&impact.Busy)return;
            float u=Clamp01(phase),t=Tau*u,w=Sin(t),legs=Mobility,arms=Max(left.Arm,right.Arm);
            bool both=m is Move.Golf or Move.Breaking or Move.JabCross or Move.BowStance or Move.Drive or Move.Motorcycle or Move.Cycle or Move.Tango;
            Blocked=m!=Move.FreeFall&&m!=Move.DolphinDive&&
                (legs>=.8f || abdomen>.4f&&m!=Move.GuardedWalk || legs>.55f&&m is Move.Cycle or Move.Tango or Move.Forehand or Move.Golf or Move.JabCross || legs>.35f&&m is Move.Jump or Move.Breaking or Move.BowStance ||
                both&&arms>.55f || right.Arm>.55f&&m is Move.Forehand or Move.HighFive or Move.Scratch or Move.Reach);
            MaxReachError=0;
            rig.ResetPose();
            float h=Local(0).y;stanceHeight=h;
            WorstJoint=-1;
            float ankleL=Local(38).y/h, ankleR=Local(72).y/h;
            if(Blocked||m==Move.GuardedWalk){
                float v=Blocked?0:1.35f*(1-.8f*legs);
                // Shorten stance on the painful side, preserving a continuous cyclic phase.
                float gait=u+(left.Leg-right.Leg)*.046f*(Sin(Tau*(u-.3f))+Sin(Tau*.3f));
                rig.Sample(gait,u,v,Blocked?0:.45f*legs);
                Vector3 lfoot=Local(38),rfoot=Local(72);
                B(0).localPosition+=Vector3.right*((left.Leg-right.Leg)*.05f*h);
                Solve(34,lfoot,null,new Vector3(-.12f,0,1),145-65*left.knee);
                Solve(68,rfoot,null,new Vector3(.12f,0,1),145-65*right.knee);
                B(38).rotation=transform.rotation*Quaternion.Euler(0,-5,0);
                B(72).rotation=transform.rotation*Quaternion.Euler(0,5,0);
                for(int s=-1;s<=1;s+=2){
                    int a=s<0?10:44;
                    float k=Max((s<0?left:right).Arm,legs*1.04f);
                    B(a).localRotation=Quaternion.Slerp(B(a).localRotation,Quaternion.Euler(0,0,-s*83),k);
                    B(a+2).localRotation=Quaternion.Slerp(B(a+2).localRotation,Quaternion.Euler(0,-s*88,0),k);
                }
                if(abdomen>0){
                    B(1).localRotation*=Quaternion.Euler(17*abdomen,0,0);
                    B(2).localRotation*=Quaternion.Euler(10*abdomen,0,0);
                    int arm=right.Arm<=left.Arm?44:10;
                    float side=arm==44?1:-1;
                    var contact=B(1).TransformPoint(side*.044f,.018f,.17f);
                    Solve(arm,Vector3.Lerp(Local(arm+4),transform.InverseTransformPoint(contact),SmoothStep(0,1,abdomen*1.65f)),null,new Vector3(side,-1,-.28f),148);
                }
                return;
            }
            if(m==Move.Breaking&&!UsesDrill){
                Floorwork(u);
                return;
            }
            float hip=0,turn=0,bend=5,roll=0,drop=.04f,shift=(left.Leg-right.Leg)*.055f,z=0;
            float lift=Pulse(u,0,.35f,1),jab=Pulse(u,.12f,.36f,.59f),cross=Pulse(u,.43f,.61f,.93f);
            float steer=25*w,spin=0;
            float backswing=Pulse(u,.245f,.56f,.75f),follow=E(u,.735f,.91f);
            Stroke stroke=m==Move.Forehand?ShapeReturn(Forehand(u)):default;
            switch(m){
                case Move.Golf:
                    hip=34*Pulse(u,.24f,.5f,.72f)-45*E(u,.65f,.865f);
                    turn=45*backswing-44*follow;bend=30-23*follow;drop=.038f-.021f*follow;shift+=.045f*(backswing-follow);break;
                case Move.Forehand:
                    hip=stroke.body.x;turn=stroke.body.y-hip;shift+=stroke.body.z;
                    drop=stroke.bends.z;bend=8;
                    roll=-10*Pulse(u,.37f,.61f,.88f);break;
                case Move.Drive:drop=.45f;bend=-12;break;
                case Move.Motorcycle:drop=.22f;bend=24;roll=-12*w;break;
                case Move.Cycle:drop=-.008f;bend=35;roll=3*w;break;
                case Move.Jump:
                    float f=InverseLerp(.43f,.58f,u);
                    drop=.017f+.207f*Pulse(u,.135f,.306f,.43f)+.1f*Pulse(u,.58f,.61f,.72f)-.5f*9.81f*.3975f*.3975f*f*(1-f)/h;
                    bend=5+85*Max(0,drop-.04f);lift=Pulse(u,.16f,.42f,.86f);break;
                case Move.DolphinDive:spin=90;bend=7*w;drop=0;break;
                case Move.FreeFall:spin=65+12*w;roll=14*Cos(t);drop=0;break;
                case Move.HighFive:drop=.016f+.014f*Pulse(u,.25f,.42f,.6f);break;
                case Move.Reach:drop=.014f+.005f*Pulse(u,.56f,.76f,.94f);break;
                case Move.Tango:drop=.085f;shift+=.075f*Cos(2*t);turn=12*w;z=.15f*(E(u,0,.25f)+E(u,.25f,.5f)-E(u,.5f,.75f)-E(u,.75f,1));break;
                case Move.Breaking:drop=.67f;bend=76;shift+=.16f*Cos(t);hip=24*w;turn=-15*w;break;
                case Move.JabCross:hip=12*jab-22*cross;turn=18*jab-21*cross;drop=.102f+.047f*Pulse(u,.3f,.58f,.81f);shift-=.054f*cross;break;
                case Move.BowStance:drop=.09f+.12f*lift;z=.105f*lift;turn=-21*lift;break;
            }
            B(0).localPosition+=new Vector3(shift,-drop,z)*h;
            B(0).localRotation=Quaternion.Euler(spin+bend*.55f,hip,roll);
            for(int i=1;i<=3;i++)B(i).localRotation=Quaternion.Euler(bend*.15f,turn/3,0);
            B(4).localRotation=Quaternion.Euler(-bend*.65f,-.35f*(hip+turn),-roll*.5f);
            Vector3 handle=default,spacing=new Vector3(.021f,-.031f,.014f)*h;
            Quaternion clubL=Quaternion.identity,clubR=Quaternion.identity;

            if(m==Move.Golf){
                var turnFrame=Quaternion.Euler(0,hip+turn,0);
                var shaft=turnFrame*(Quaternion.AngleAxis(94*backswing-102*follow,Vector3.forward)*new Vector3(0,-.995f,.1f));
                var normal=Quaternion.AngleAxis(-32*backswing+38*follow,shaft)*Vector3.Cross(turnFrame*Vector3.forward,shaft).normalized;
                clubL=Quaternion.LookRotation(-shaft,-normal);clubR=Quaternion.LookRotation(-shaft,normal);
                var l=clubL*Palm(-1,h);var r=clubR*Palm(1,h);
                spacing=shaft*(.054f*h)-(r-l)*.5f;
                var goal=turnFrame*new Vector3(.14f*(backswing-follow),1.04f+.52f*backswing+.61f*follow,.67f);
                handle=Club(goal*h,spacing,u);
            }
            for(int s=-1;s<=1;s+=2){
                int a=s<0?34:68,b=s<0?10:44;
                Load l=s<0?left:right;
                float ankle=s<0?ankleL:ankleR;
                Vector3 foot=new(s*.16f,ankle,0),hand=new(s*.26f,.94f,.15f);
                float grip=0,pitch=0;
                switch(m){
                    case Move.Golf:
                        hand=(handle+spacing*s)/h;
                        grip=.84f;foot.x=s*.21f;
                        if(s>0){float pivot=E(u,.7f,.79f);foot.y+=.024f*pivot;pitch=8*pivot;}
                        break;
                    case Move.Forehand:
                        // Load the outside leg, then roll over the ball of the
                        // rear foot and recover. Leave the support foot planted.
                        hand=s>0?stroke.hit:stroke.guide;
                        hand.y+=(s>0?.13f:.093f)*Pulse(u,0,.49f,.81f);
                        foot.x=s*.241f;foot.z=-s*.093f;
                        if(s>0&&forehandStyle!=ForehandStyle.Volley){
                            float returnStep=E(u,.64f,.87f)-E(u,.87f,1);
                            pitch=19*Pulse(u,.56f,.76f,.98f);
                            float toe=Sin(pitch*Deg2Rad),rise=1-Cos(pitch*Deg2Rad);
                            foot.y+=.198f*toe-.085f*rise+.026f*returnStep;
                            foot.z+=.198f*rise+.086f*toe;
                            foot.z+=.165f*returnStep;
                        }
                        break;
                    case Move.Drive:
                        hand=new Vector3(0,1.04f,.398f)+Quaternion.Euler(0,0,steer)*Vector3.right*(s*.19f);
                        foot=new(s*.14f,.15f,.754f);pitch=-24;grip=.65f;break;
                    case Move.Motorcycle:case Move.Cycle:
                        hand=new(s*.31f,m==Move.Cycle?1.258f:1.11f,.64f-s*w*.035f);grip=.7f;
                        // Both pedals share a horizontal axle and stay half a turn apart.
                        float crank=t-.18f;
                        foot=m==Move.Cycle?new(s*.12f,.31f+s*.165f*Cos(crank),.13f+s*.165f*Sin(crank)):new(s*.23f,.23f,-.12f);
                        pitch=m==Move.Cycle?8*s*w:5;
                        if(m==Move.Cycle){
                            // Compensate ankle rotation about the shoe contact, not the axle.
                            var offset=PedalOffset;
                            foot+=offset-Quaternion.Euler(pitch*(1-l.ankle),s*6,0)*offset;
                        }
                        break;
                    case Move.Jump:
                        foot.y+=Max(0,.017f-drop)+.009f*Sin(PI*InverseLerp(.43f,.58f,u));
                        hand=new(s*.265f,.86f-drop,.05f+.095f*Pulse(u,.12f,.31f,.43f));break;
                    case Move.Scratch:case Move.HighFive:case Move.Reach:
                        if(s>0){
                            Vector3 end=m==Move.Scratch?Local(5)/h+new Vector3(.15f,.116f+.016f*Sin(5*t),.045f):
                                m==Move.HighFive?new(.27f,1.84f,.37f):new(.23f,1.37f,.6f);
                            float r=E(u,0,.28f)*(1-E(u,.73f,1));
                            hand=Vector3.Lerp(hand,end,r);
                            if(m==Move.Scratch)hand+=new Vector3(.21f,0,.13f)*Sin(PI*r);
                        }break;
                    case Move.Tango:
                        hand=new(s*.38f, s<0?1.52f:1.36f,.42f+z);
                        float start=s<0?0:.25f;
                        float step=E(u,start,start+.25f)-E(u,start+.5f,start+.75f);
                        foot=new(s*.11f,ankle+.035f*Sin(PI*step),.30f*step);break;
                    case Move.Breaking:
                        float reach=Max(0,s*Cos(t));
                        hand=new(s*.315f,.1f+.28f*Max(0,-s*Cos(t)),.48f);
                        foot=new(s*(.29f+.3f*reach),ankle+.09f*Max(0,s*w),-.21f+s*.48f*w);break;
                    case Move.JabCross:case Move.BowStance:
                        foot.z=-s*(m==Move.BowStance?.312f:.22f);
                        float punch=m==Move.BowStance?(s>0?lift:0):s<0?jab:cross;
                        hand=Vector3.Lerp(m==Move.BowStance?new(s*.22f,1.09f,.1f):new(s*.16f,1.51f,.28f),new(s*.09f,1.44f,.666f+z),punch);grip=.92f;break;
                    case Move.DolphinDive:case Move.FreeFall:
                        bool swim=m==Move.DolphinDive;
                        B(a).localRotation=Quaternion.Euler(swim?19*w:-15+s*12*w,0,swim?s*3:s*24);
                        B(a+2).localRotation=Quaternion.Euler(swim?17+15*Sin(t-.95f):42+s*14*w,0,0);
                        B(a+4).localRotation=Quaternion.Euler(swim?36:14,0,0);
                        B(b).localRotation=Quaternion.Euler(0,0,s*(swim?81:18+15*w));
                        B(b+2).localRotation=Quaternion.Euler(0,-s*(swim?6:42),0);continue;
                }
                var ft=s<0?leftAnkle:rightAnkle;
                var ht=s<0?leftWrist:rightWrist;
                Solve(a,foot*h,ft,new Vector3(.13f*s,0,1),145-65*l.knee);
                B(a+4).rotation=ft?ft.rotation:transform.rotation*Quaternion.Euler(pitch*(1-l.ankle),s*6,0);
                bool locked=m is Move.Golf or Move.Drive or Move.Cycle or Move.Motorcycle || (m==Move.Forehand&&s>0);
                var socket=s<0?leftHandle:rightHandle;
                Quaternion gripRot=Quaternion.identity;
                Vector3 centre=hand*h;
                if(locked&&!ht){
                    if(m==Move.Drive){
                        gripRot=Quaternion.Euler(0,0,steer)*Quaternion.LookRotation(Vector3.up,Vector3.right*s)
                            *Quaternion.AngleAxis(-s*(22+s*w*11),Vector3.forward);
                        centre+=Vector3.forward*(.071f*h);
                    }else if(m==Move.Cycle||m==Move.Motorcycle){
                        gripRot=Quaternion.Euler(0,6.45f*w,0)*Quaternion.LookRotation(-Vector3.right*s,Vector3.up)
                            *Quaternion.AngleAxis(s*(m==Move.Cycle?14:15+12*s*w),Vector3.forward);
                        centre+=Vector3.forward*.07f*h;
                    }else if(m==Move.Golf){
                        gripRot=s<0?clubL:clubR;
                        centre=hand*h+gripRot*Palm(s,h);
                    }else{
                        // The procedural racquet follows the solved wrist below.
                        gripRot=Quaternion.identity;
                        centre+=Palm(s,h);
                    }
                    if(socket){
                        centre=transform.InverseTransformPoint(socket.position);
                        gripRot=Quaternion.Inverse(transform.rotation)*socket.rotation;
                    }
                    hand=(centre-gripRot*Palm(s,h))/h;
                }
                // Set the shoulder before measuring the target radius.
                if(m==Move.Forehand&&!ht)B(b-1).localRotation=Quaternion.Euler(0,-s*6,0);
                if(m==Move.Forehand&&!ht&&(s<0||!socket)){
                    float bendTarget=s<0?stroke.bends.x:stroke.bends.y;
                    if(s>0){
                        // Flex the elbow during the unit turn and carry the shorter
                        // radius through the finish. Both styles share a ready pose.
                        float mix=Clamp01(compactForehand)*E(u,.02f,.3f)*(1-E(u,.84f,1));
                        if(swingFit.enabled)bendTarget=swingFit.Elbow(stroke.time);
                        else bendTarget=Lerp(bendTarget,104-15*Pulse(u,.45f,.6f,.71f),mix);
                    }
                    hand=(Local(b)+hand.normalized*Radius(b,bendTarget))/h;
                }
                if(ht)hand=transform.InverseTransformPoint(ht.position)/h;
                hand=Vector3.Lerp(hand,new(s*.24f,1.04f,.21f),l.shoulder);
                if(m!=Move.Golf&&(m!=Move.Forehand||ht))B(b-1).localRotation=Quaternion.Euler(0,-s*9,s*18*E(hand.y,1.3f,1.9f));
                if(!ht&&l.shoulder==0){
                    float angle=m switch {
                        Move.Jump=>Curve(s<0?hopL:hopR,u),
                        Move.HighFive=>s>0?Curve(slap,u):34+19*Pulse(u,.31f,.62f,.84f),
                        Move.JabCross=>s<0?Lerp(143-32*Pulse(u,.35f,.64f,1),60,jab):Lerp(141-27*Pulse(u,.1f,.53f,1),28,cross),
                        Move.Reach=>(s<0?28:25)+20*Pulse(u,.14f,.37f,.55f)+35*Pulse(u,.6f,.81f,1),
                        _=>-1
                    };
                    if(angle>0)hand=(Local(b)+(hand*h-Local(b)).normalized*Radius(b,angle))/h;
                }
                var elbowPole=m==Move.Forehand?(s>0?stroke.pole:stroke.freePole):
                    m==Move.Drive?new Vector3(s*1.1f,-.52f+.28f*s*w,-.46f):new Vector3(s*.53f,-1,-.48f);
                if(m==Move.Golf&&!socket&&!ht){
                    var line=(hand*h-Local(b)).normalized;
                    var aim=Vector3.ProjectOnPlane(gripRot*Vector3.left*s,line);
                    if(aim.sqrMagnitude>.0001f)elbowPole=Vector3.Lerp(elbowPole,aim.normalized,.43f);
                }
                Solve(b,hand*h,null,elbowPole,148);
                if(m==Move.Forehand&&s>0&&!socket&&!ht){
                    var fore=(Local(b+4)-Local(b+2)).normalized;
                    // Keep the shaft clear of the forearm while allowing wrist lag.
                    var axis=Vector3.ProjectOnPlane(stroke.shaft,fore).normalized;
                    var shaft=Vector3.RotateTowards(axis,stroke.shaft.normalized,26*Deg2Rad,0);
                    gripRot=Quaternion.LookRotation(shaft,Vector3.Cross(shaft,fore));
                    centre=Local(b+4)+gripRot*Palm(s,h);
                }
                if(locked&&!ht){
                    if(Vector3.Distance(Local(b+4),centre-gripRot*Palm(s,h))<.001f){
                        Close(b,s,h,gripRot,centre);
                        if(m==Move.Forehand){
                            // Slight index separation toward the throat.
                            var index=B(b+9);
                            index.localRotation=Quaternion.AngleAxis(-5,Vector3.up)*index.localRotation;
                        }
                    }else{
                        HasLeftGrip=HasRightGrip=false;
                        Blocked=true;
                        ClearPads();
                        return;
                    }
                    continue;
                }
                if(ht&&l.shoulder==0)B(b+4).rotation=ht.rotation;
                else if(m==Move.Breaking){
                    // Palm faces down. Fingers point slightly outward.
                    B(b+4).rotation=transform.rotation*Quaternion.Euler(0,-s*65,0);
                }
                else if(m==Move.HighFive&&s>0)B(b+4).rotation=Quaternion.Slerp(B(b+4).rotation,transform.rotation*Quaternion.Euler(0,-90,90),E(hand.y,1.35f,1.8f));
                float curl=grip*(1-l.grip);
                for(int j=b+9;j<=b+21;j+=4)
                    for(int k=0;k<3;k++)B(j+k).localRotation=Quaternion.Euler(0,0,-s*curl*(k==1?83:62));
                B(b+5).localRotation=Quaternion.Euler(0,35*s*curl,-20*s*curl);
            }
        }
        void Solve(int i,Vector3 goal,Transform anchor,Vector3 pole,float flex){
            var a=B(i);var b=B(i+2);var c=B(i+4);
            Vector3 p=anchor?anchor.position:transform.TransformPoint(goal),v=p-a.position;
            float x=Vector3.Distance(a.position,b.position),y=Vector3.Distance(b.position,c.position);
            float min=Sqrt(x*x+y*y+2*x*y*Cos(flex*Deg2Rad));
            var target=a.position+(v.sqrMagnitude<1e-10f?-transform.up:v.normalized)*Clamp(v.magnitude,min,(x+y)*.999f);
            AxisRig.Solve(a,b,c,target,transform.TransformDirection(pole));
            // Align the hinge with the bend plane while preserving both endpoints.
            Vector3 upper=b.position-a.position, lower=c.position-b.position;
            Vector3 normal=Vector3.Cross(upper,lower);
            if(normal.sqrMagnitude>1e-10f){
                Vector3 hinge=i==10?Vector3.up:i==44?Vector3.down:Vector3.right;
                var before=b.rotation;
                a.rotation=Quaternion.AngleAxis(Vector3.SignedAngle(a.TransformDirection(hinge),normal,upper),upper)*a.rotation;
                b.rotation=before;
                b.rotation=Quaternion.AngleAxis(Vector3.SignedAngle(b.TransformDirection(hinge),normal,lower),lower)*b.rotation;
            }
            float err=Vector3.Distance(p,c.position);
            if(err>MaxReachError){WorstJoint=i+4;MaxReachError=err;}
        }
    }
}
