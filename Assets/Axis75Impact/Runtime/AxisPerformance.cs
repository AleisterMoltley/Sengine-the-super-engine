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
        [Tooltip("Fit imported STG2 follower proportions to the captured shoulder span and midpoint. Disable for fixed stock proportions.")]
        public bool fitTangoFollower=true;
        [Tooltip("Fit the imported STG2 leader to the recorded torso and shoulder line.")]
        public bool fitTangoLeader=true;
        [Tooltip("Adapt arm offsets within a limited range on fitted STG2 tracks.")]
        public bool fitTangoArms=true;

        // Always start from ResetPose. A constant segment ratio avoids breathing
        // artefacts and leaves the pelvis, leg lengths and floor anchors intact.
        static void FitTorso(AxisRig rig,float ratio){
            for(int j=1;j<=3;j++)rig.Joint(j).localPosition*=ratio;
        }
        internal sealed class Track {
            public AxisRig rig;
            public AxisImpactRig impact;
            public float scale;
            public int frames;
            readonly float[] pose,ground,body;
            readonly bool secondShape,slip,follow;
            readonly int Stride;
            public bool HasTargets=>Stride==93;
            public Vector3 gripPole;
            // Keep the neck base at a consistent height above the fitted
            // shoulder line. Use a constant offset per clip, not frame noise.
            float? neckOffset;
            public void AlignNeck(){
                if(!HasTargets)return;
                var neck=rig.Joint(4);
                if(!neckOffset.HasValue){
                    // Estimate trunk length across the clip, including turns.
                    double total=0;
                    for(int i=0;i<frames;i++){
                        int t=i*Stride+75;
                        total+=new Vector3(pose[t]+pose[t+9],pose[t+1]+pose[t+10],pose[t+2]+pose[t+11]).magnitude*.5;
                    }
                    float leg=rig.Joint(36).localPosition.magnitude+rig.Joint(38).localPosition.magnitude;
                    float rest=-rig.Joint(34).localPosition.y;
                    for(int i=1;i<=4;i++)rest+=rig.Joint(i).localPosition.y;
                    float rise=leg*((float)(total/frames)+.14f)-rest;
                    neckOffset=Clamp(rise,-.2f*neck.localPosition.y,.08f*neck.localPosition.y);
                }
                neck.localPosition+=Vector3.up*neckOffset.Value;
            }
            public static int Header(byte[] b)=>b.Length>=4&&b[0]=='S'&&b[1]=='T'&&b[2]=='G'&&b[3]=='2'?4:0;
            public static int Count(byte[] b){
                int h=Header(b),step=h==4?372:300;
                return (b.Length-h)%step==0?(b.Length-h)/step:0;
            }
            public Track(AxisRig actor,string id,TextAsset source=null){
                follow=id=="follow";slip=id=="90_18";rig=actor;var profile=actor.GetComponent<BodyProfile>();secondShape=profile&&profile.bodyType==BodyType.Female;impact=rig.GetComponent<AxisImpactRig>();
                var bytes=(source?source:Resources.Load<TextAsset>("AxisCapture/"+id)).bytes;
                int h=source?Header(bytes):0;Stride=h==4?93:75;frames=(bytes.Length-h)/(4*Stride);
                pose=new float[frames*Stride];System.Buffer.BlockCopy(bytes,h,pose,0,bytes.Length-h);
                var calibration=source?null:Resources.Load<TextAsset>("AxisCapture/"+id+"_body");
                if(calibration){
                    body=new float[calibration.bytes.Length/4];
                    System.Buffer.BlockCopy(calibration.bytes,0,body,0,calibration.bytes.Length);
                }
                var contact=source?null:Resources.Load<TextAsset>("AxisCapture/"+id+"_floor");
                if(contact){ground=new float[frames*2];System.Buffer.BlockCopy(contact.bytes,0,ground,0,contact.bytes.Length);}
                scale=(rig.Joint(36).localPosition.magnitude+rig.Joint(38).localPosition.magnitude)/.883f;
            }
            Quaternion Q(int i)=>new Quaternion(pose[i],pose[i+1],pose[i+2],pose[i+3]);
            // Fitting changes translations, so the bind-space arm coordinates
            // must contract by the same ratio on both sides of each twist link.
            bool triedSkin;
            SkinnedMeshRenderer skin;
            Mesh original, fitted;
            public void Release(){
                if(skin&&skin.sharedMesh==fitted)skin.sharedMesh=original;
                if(fitted){
                    if(Application.isPlaying)UnityEngine.Object.Destroy(fitted);
                    else UnityEngine.Object.DestroyImmediate(fitted);
                }
                skin=null;original=null;fitted=null;triedSkin=false;
            }
            void ArmSkin(int joint,float ratio){
                if(!triedSkin){
                    triedSkin=true;
                    foreach(var sk in rig.GetComponentsInChildren<SkinnedMeshRenderer>()){
                        if(sk.name!="Body"||!sk.sharedMesh||!sk.sharedMesh.isReadable)continue;
                        skin=sk;original=sk.sharedMesh;
                        fitted=UnityEngine.Object.Instantiate(original);
                        fitted.hideFlags=HideFlags.DontSave;
                        sk.sharedMesh=fitted;
                        break;
                    }
                }
                if(!skin)return;
                var bind=fitted.bindposes;
                var bones=skin.bones;
                for(int n=joint;n<=joint+1;n++){
                    int i=System.Array.IndexOf(bones,rig.Joint(n));
                    if(i>=0)bind[i]=Matrix4x4.Scale(new Vector3(ratio,1,1))*bind[i];
                }
                fitted.bindposes=bind;
            }
            // Detect support in the uncorrected 100 Hz recording. Work in rig
            // space so seeking and moving the whole pair do not invalidate pins.
            struct Pin {
                public Vector3 point,anchor;
                public float weight;
            }
            Pin[] pins;
            public void BindFeet(){
                if(!HasTargets||frames<10)return;
                pins=new Pin[2*frames];
                var path=new Vector3[frames*4];
                var height=new float[frames*2];
                var marks=new[]{new Vector3(0,-.078f,-.036f),new Vector3(0,-.087f,.151f)};
                for(int side=0;side<2;side++){
                    int hip=34+34*side;
                    var thigh=rig.Joint(hip).localPosition;
                    var knee=rig.Joint(hip+2).localPosition;
                    var ankle=rig.Joint(hip+4).localPosition;
                    for(int i=0;i<frames;i++){
                        int a=i*Stride,b=a+39+side*24;
                        var root=new Vector3(pose[a]*.93f,pose[a+1]*scale,pose[a+2]*.93f);
                        var foot=root+Q(a+3)*thigh+Q(b)*knee+Q(b+4)*ankle;
                        var rot=Q(b+8);
                        int idx=side*frames+i;
                        var heel=path[2*idx]=foot+rot*marks[0];
                        var toe=path[2*idx+1]=foot+rot*marks[1];
                        height[idx]=Min(heel.y,toe.y);
                    }
                }
                for(int side=0;side<2;side++){
                    int start=-1,stop=-1,offset=side*frames;
                    float total=0;
                    for(int i=0;i<frames+4;i++){
                        if(i<frames){
                            int index=offset+i;
                            int a=2*(offset+Max(0,i-3)),b=2*(offset+Min(frames-1,i+3));
                            float Score(int m)=>(path[b+m]-path[a+m]).magnitude/(.5f*(b-a))
                                +.09f*(path[2*index+m].y-height[index]);
                            float heel=Score(0),toe=Score(1);
                            if(height[index]<height[(1-side)*frames+i]+.021f&&Min(heel,toe)<.0035f){
                                if(start<0)start=i;
                                stop=i;total+=heel-toe;
                            }
                        }
                        if(start<0||i-stop<4)continue;
                        if(stop-start>=8){
                            int mark=total>0?1:0;
                            Vector3 centre=Vector3.zero;
                            for(int j=start;j<=stop;j++)centre+=path[2*(offset+j)+mark];
                            centre/=stop-start+1;
                            for(int j=Max(0,start-7);j<=Min(frames-1,stop+7);j++){
                                float w=SmoothStep(0,1,1-Max(0,Max(start-j,j-stop))/8f);
                                if(w>pins[offset+j].weight)
                                    pins[offset+j]=new Pin{point=marks[mark],anchor=centre,weight=w};
                            }
                        }
                        start=-1;total=0;
                    }
                }
            }
            public float Support(int side,float frame,out Vector3 point,out Vector3 anchor){
                point=anchor=Vector3.zero;
                if(pins==null)return 0;
                int a=(int)frame;
                var p=pins[side*frames+a];var q=pins[side*frames+Min(frames-1,a+1)];
                if(p.weight==0){p.point=q.point;p.anchor=q.anchor;}
                if(q.weight==0){q.point=p.point;q.anchor=p.anchor;}
                point=Vector3.Lerp(p.point,q.point,frame-a);
                anchor=Vector3.Lerp(p.anchor,q.anchor,frame-a);
                return Lerp(p.weight,q.weight,frame-a);
            }
            public Vector2 PinFeet(float frame){
                var up=rig.transform.up;
                float drop=0;
                Vector3 Target(int side,out float weight){
                    weight=Support(side,frame,out var point,out var anchor);
                    int i=34+34*side;
                    var thigh=rig.Joint(i);var knee=rig.Joint(i+2);var foot=rig.Joint(i+4);
                    if(weight<=0)return foot.position;
                    var delta=rig.transform.TransformPoint(anchor)-foot.TransformPoint(point);
                    var local=rig.transform.worldToLocalMatrix*foot.localToWorldMatrix;
                    float low=float.MaxValue;
                    foreach(var sample in sole){
                        var v=sample;if(side==1)v.x=-v.x;
                        low=Min(low,local.MultiplyPoint3x4(v).y);
                    }
                    var target=foot.position+(Vector3.ProjectOnPlane(delta,up)+up*((.004f-low)*rig.transform.lossyScale.y))*weight;
                    float reach=Vector3.Distance(thigh.position,knee.position)+Vector3.Distance(knee.position,foot.position)-.00012f;
                    var leg=thigh.position-target;
                    float planar=Vector3.ProjectOnPlane(leg,up).sqrMagnitude;
                    drop=Max(drop,Vector3.Dot(leg,up)-Sqrt(Max(0,reach*reach-planar)));
                    return target;
                }
                var left=Target(0,out var a);var right=Target(1,out var b);
                // Lower the pelvis only enough for both support points to be reachable.
                drop=Min(drop,.08f*rig.transform.lossyScale.y);
                rig.Joint(0).position-=up*drop;
                void Reach(int i,Vector3 target){
                    var thigh=rig.Joint(i);var knee=rig.Joint(i+2);var foot=rig.Joint(i+4);
                    var rotation=foot.rotation;
                    var leg=target-thigh.position;
                    float length=leg.magnitude;
                    if(length<1e-5f)return;
                    var axis=leg/length;
                    var femur=knee.position-thigh.position;
                    var pole=Vector3.ProjectOnPlane(femur,axis);
                    if(pole.sqrMagnitude<1e-9f)pole=Vector3.ProjectOnPlane(thigh.forward,axis);
                    float lower=(foot.position-knee.position).sqrMagnitude;
                    float along=(length*length+femur.sqrMagnitude-lower)/(2*length);
                    var aim=axis*along+pole.normalized*Sqrt(Max(0,femur.sqrMagnitude-along*along));
                    Vector3 u=femur.normalized,v=aim.normalized,c=Vector3.Cross(u,v);
                    thigh.rotation=new Quaternion(c.x,c.y,c.z,1+Vector3.Dot(u,v)).normalized*thigh.rotation;
                    // Preserve small swings that FromToRotation rounds to identity.
                    var from=(foot.position-knee.position).normalized;
                    var to=(target-knee.position).normalized;
                    var cross=Vector3.Cross(from,to);
                    if(Vector3.Dot(from,to)>-.9999f)
                        knee.rotation=new Quaternion(cross.x,cross.y,cross.z,1+Vector3.Dot(from,to)).normalized*knee.rotation;
                    foot.rotation=rotation;
                }
                if(a>0||drop>0)Reach(34,left);
                if(b>0||drop>0)Reach(68,right);
                return new Vector2(a,b);
            }
            public void Set(float frame,bool floor,bool solo,bool fit=false,bool arms=false){
                rig.ResetPose();
                if(triedSkin&&(!fit||!arms))Release();
                bool bindArm=fit&&arms&&HasTargets&&!triedSkin;
                if(Stride==93&&fit){
                    // Calibrate once from the source, in units of leg length.
                    var midpoint=new Vector3(pose[75]+pose[84],pose[76]+pose[85],pose[77]+pose[86])*.5f;
                    FitTorso(rig,Clamp(1+(midpoint.magnitude-(follow?.48f:.54f))*2.35f,.72f,1));
                }
                int i=(int)frame,j=Min(frames-1,i+1),a=i*Stride,b=j*Stride;
                float f=frame-i;
                float At(int k)=>Lerp(pose[a+k],pose[b+k],f);
                float y=At(1)*scale;
                if(floor&&ground!=null){
                    int offset=secondShape?frames:0;
                    y+=scale*Lerp(ground[offset+i],ground[offset+j],f);
                }
                rig.Joint(0).localPosition=new Vector3(At(0)*.93f,y,At(2)*.93f);
                int fields=body==null?0:body.Length/frames;
                float Metric(int k)=>Lerp(body[fields*i+k],body[fields*j+k],f);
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
                    if(k==16 && slip){
                        // Ease calf contact as the right leg settles on its back.
                        var thigh=rig.Joint(68);
                        float weight=SmoothStep(0,1,InverseLerp(135,184,frame));
                        thigh.rotation=Quaternion.FromToRotation(thigh.up,thigh.up-rig.transform.up*(weight*.021f))*thigh.rotation;
                    }
                    rig.Joint(keys[k]).rotation=rig.transform.rotation*Quaternion.Slerp(Q(a+d),Q(b+d),f);
                }
                if(Stride==93||slip&&fields==23){
                    var hips=(rig.Joint(34).position+rig.Joint(68).position)*.5f;
                    float length=Vector3.Distance(rig.Joint(34).position,rig.Joint(36).position)+Vector3.Distance(rig.Joint(36).position,rig.Joint(38).position);
                    float Value(int t)=>slip?Metric(t-70):At(t);
                    Vector3 Goal(int t)=>hips+rig.transform.rotation*new Vector3(Value(t),Value(t+1),Value(t+2))*length;
                    var left=rig.Joint(10).position;
                    var right=rig.Joint(44).position;
                    var centre=(left+right)*.5f;
                    Vector3 line=right-left;
                    if(fit&&Stride==93){
                        centre=(Goal(75)+Goal(84))*.5f;
                        line=Goal(84)-Goal(75);
                    }else if(follow){
                        // Transport the captured shoulder line as one segment. Keep
                        // the actor's span even when the source has a shorter torso.
                        var chest=rig.Joint(3);
                        var lateral=(Goal(84)-Goal(75)).normalized;
                        if(Vector3.Dot(lateral,line)>0)line=lateral*line.magnitude;
                        var d=(Goal(75)+Goal(84))*.5f-centre;
                        var slide=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(d,chest.up),length*.038f);
                        centre+=slide+chest.up*Clamp(Vector3.Dot(d,chest.up)*.42f,-.084f*length,.025f*length);
                    }
                    for(int side=0;side<2;side++){
                        int k=10+34*side,t=75+9*side;
                        var collar=rig.Joint(k-1);var shoulder=rig.Joint(k);
                        var elbow=rig.Joint(k+2);var wrist=rig.Joint(k+4);
                        var hand=wrist.rotation;var arm=shoulder.rotation;var originalWrist=wrist.position;
                        var clavicle=shoulder.position-collar.position;
                        var offset=Goal(t)-shoulder.position;
                        if(slip){
                            // Keep the shoulder blade off the ground in the supine phase.
                            var up=rig.transform.up;
                            offset-=up*Min(0,Vector3.Dot(offset,up)+.011f*length);
                        }
                        if(follow||fit&&Stride==93){
                            // Intersect the two reach spheres. Project the bind collar
                            // onto the feasible circle without stretching either link.
                            var anchor=collar.parent.position;
                            var delta=centre+line*(side==0?-.5f:.5f)-anchor;
                            float aLen=Vector3.Distance(anchor,collar.position),bLen=clavicle.magnitude;
                            float span=Clamp(delta.magnitude,Abs(aLen-bLen)+.0001f,aLen+bLen-.0001f);
                            float along=(aLen*aLen-bLen*bLen+span*span)/(2*span);
                            var axis=delta.normalized;
                            var pole=Vector3.ProjectOnPlane(collar.position-anchor,axis).normalized;
                            if(pole.sqrMagnitude<.5f)pole=Vector3.ProjectOnPlane(rig.Joint(3).up,axis).normalized;
                            collar.position=anchor+axis*along+pole*Sqrt(Max(0,aLen*aLen-along*along));
                            collar.rotation=Quaternion.FromToRotation(clavicle,anchor+axis*span-collar.position)*collar.rotation;
                        }else{
                            var target=Quaternion.FromToRotation(clavicle,clavicle+offset);
                            collar.rotation=Quaternion.RotateTowards(Quaternion.identity,target,slip?17:30)*collar.rotation;
                        }
                        shoulder.rotation=arm;
                        var goal=Goal(t+6);
                        if(slip){
                            var up=rig.transform.up;
                            float brace=SmoothStep(0,1,InverseLerp(99,114,frame))*(1-SmoothStep(0,1,InverseLerp(129,146,frame)));
                            goal=Vector3.Lerp(originalWrist,goal,.77f*(1-brace));
                            goal+=up*Max(0,Vector3.Dot(originalWrist-goal,up)-.035f*length);
                        }
                        var bend=Goal(t+3)-shoulder.position;
                        if(fit&&arms&&Stride==93){
                            // Use the rest lengths from one sample, never the changing
                            // reach of the grip. Include the intermediate twist joints.
                            Vector3 Rest(int n)=>new Vector3(pose[n],pose[n+1],pose[n+2]);
                            void FitLink(int j,Transform a,Transform b,float size){
                                // Allow a shorter humerus while retaining forearm reach.
                                float minimum=j==k?.655f:.69f;
                                float ratio=Clamp(size/Max(.001f,Vector3.Distance(a.position,b.position)),minimum,1.08f);
                                rig.Joint(j+1).localPosition*=ratio;
                                b.localPosition*=ratio;
                                if(bindArm)ArmSkin(j,ratio);
                            }
                            FitLink(k,shoulder,elbow,Vector3.Distance(Rest(t),Rest(t+3))*length);
                            FitLink(k+2,elbow,wrist,Vector3.Distance(Rest(t+3),Rest(t+6))*length);
                            if(side==(follow?1:0))gripPole=bend;
                            // Resolve the bend from the captured arm plane.
                            AxisRig.Solve(shoulder,elbow,wrist,goal,bend);
                            wrist.rotation=hand;
                            continue;
                        }
                        // Keep the elbow on the outside as a nearly straight arm folds.
                        var outside=rig.Joint(3).right*(side==0?-1:1);
                        if(slip){
                            bend=Vector3.Lerp(elbow.position-shoulder.position,bend,.45f);
                            var up=rig.transform.up;
                            bend+=up*Max(0,Vector3.Dot(elbow.position-shoulder.position-bend,up));
                        }else bend+=outside*.051f-rig.transform.up*.043f;
                        AxisRig.Solve(shoulder,elbow,wrist,goal,bend);
                        wrist.rotation=hand;
                    }
                }
            }
        }
        // A per-instance corrective for the stock long hair. Compress the back layers
        // in head space instead of treating the ends as rigid floor supports.
        Mesh originalHair,softHair;
        SkinnedMeshRenderer hair;
        int pad;
        void BindHair(){
            if(softHair)return;
            foreach(var sk in GetComponentsInChildren<SkinnedMeshRenderer>()){
                if(sk.name!="Hair"||!sk.sharedMesh||!sk.sharedMesh.isReadable)continue;
                int index=System.Array.IndexOf(sk.bones,leader.Joint(5));
                if(index<0)continue;
                var bind=sk.sharedMesh.bindposes[index];
                var inverse=bind.inverse;
                var delta=sk.sharedMesh.vertices;
                for(int i=0;i<delta.Length;i++){
                    var local=bind.MultiplyPoint3x4(delta[i]);
                    float amount=SmoothStep(0,1,InverseLerp(-.087f,-.163f,local.z));
                    delta[i]=inverse.MultiplyVector(new Vector3(Sign(local.x)*.012f,0,.056f)*amount);
                }
                hair=sk;originalHair=sk.sharedMesh;
                softHair=Instantiate(originalHair);
                softHair.hideFlags=HideFlags.DontSave;
                pad=softHair.blendShapeCount;
                softHair.AddBlendShapeFrame("SupineCompression",100,delta,null,null);
                hair.sharedMesh=softHair;
                return;
            }
        }
        void ClearHair(){
            if(hair&&hair.sharedMesh==softHair)hair.sharedMesh=originalHair;
            if(softHair){if(Application.isPlaying)Destroy(softHair);else DestroyImmediate(softHair);}
            softHair=null;originalHair=null;hair=null;
        }
        Track first,second;
        float[] spacing;
        int roleOffset;
        public Vector3 PairAdjustment{get;private set;}
        void BindSpacing(){
            var a=leader.GetComponent<BodyProfile>();
            var b=partner.GetComponent<BodyProfile>();
            if(!a||!b||a.bodyType==b.bodyType)return;
            // The contact tracks are fitted to the two default skeletons in metres.
            bool Stock(AxisRig rig,BodyProfile profile){
                float reach=Vector3.Distance(rig.Joint(34).position,rig.Joint(36).position)
                    +Vector3.Distance(rig.Joint(36).position,rig.Joint(38).position);
                return Abs(reach-(profile.bodyType==BodyType.Female?.7909f:.8526f))<.003f;
            }
            if(!Stock(leader,a)||!Stock(partner,b))return;
            var asset=Resources.Load<TextAsset>("AxisCapture/SalsaSpacing");
            if(!asset)return;
            var bytes=asset.bytes;
            if(bytes.Length!=sizeof(float)*4*PoseSize*Frames)return;
            spacing=new float[4*PoseSize*Frames];
            System.Buffer.BlockCopy(bytes,0,spacing,0,bytes.Length);
            roleOffset=a.bodyType==BodyType.Female?2*PoseSize*Frames:0;
        }
        // Per actor: root, two ankle targets with orientation, six arm rotations.
        const int PoseSize=3+2*7+6*4;
        static readonly int[] salsaArm={10,12,14,44,46,48};
        void ApplySpacing(float frame){
            int lo=(int)frame,hi=Min(lo+1,Frames-1);
            float blend=frame-lo;
            Vector3 Move(AxisRig rig,int actor){
                int a=roleOffset+(2*lo+actor)*PoseSize,b=roleOffset+(2*hi+actor)*PoseSize;
                Vector3 Point(int i)=>new Vector3(spacing[i],spacing[i+1],spacing[i+2]);
                Quaternion Q(int i)=>new Quaternion(spacing[i],spacing[i+1],spacing[i+2],spacing[i+3]);
                Vector3 Read(int k)=>rig.transform.position+rig.transform.rotation*Vector3.Lerp(Point(a+k),Point(b+k),blend);
                Quaternion Turn(int k)=>rig.transform.rotation*Quaternion.Slerp(Q(a+k),Q(b+k),blend);
                var root=rig.Joint(0);
                var previous=root.position;
                root.position=Read(0);
                // CMU 60/61 use shorter hip-to-neck offsets per unit leg length.
                FitTorso(rig,.80f);
                for(int side=0;side<2;side++){
                    int k=side==0?34:68;
                    var thigh=rig.Joint(k);var knee=rig.Joint(k+2);var foot=rig.Joint(k+4);
                    var pole=knee.position-thigh.position;
                    var ankle=Read(3+side*7);
                    AxisRig.Solve(thigh,knee,foot,ankle,pole);
                    // FromToRotation can round a small residual to identity. Rebuild
                    // the final swing using the half-angle form, preserving twist.
                    Vector3 from=(foot.position-knee.position).normalized;
                    Vector3 to=(ankle-knee.position).normalized;
                    var cross=Vector3.Cross(from,to);
                    if(Vector3.Dot(from,to)>.99f)
                        knee.rotation=new Quaternion(cross.x,cross.y,cross.z,1+Vector3.Dot(from,to)).normalized*knee.rotation;
                    foot.rotation=Turn(6+side*7);
                }
                for(int j=0;j<salsaArm.Length;j++)rig.Joint(salsaArm[j]).rotation=Turn(17+4*j);
                return root.position-previous;
            }
            var da=Move(leader,roleOffset==0?0:1);
            var db=Move(partner,roleOffset==0?1:0);
            PairAdjustment=db-da;
        }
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
        void OnDisable(){first?.Release();second?.Release();ClearHair();first=second=null;Active=false;current=Take.None;}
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
            first?.Release();second?.Release();
            if(take!=Take.Slip)ClearHair();
            Active=false;first=second=null;current=take;spacing=null;
            if(take==Take.None)return;
            int k=(int)take;var actor=leader=GetComponent<AxisRig>();
            injury=GetComponent<AxisActivity>();
            ownerImpact=GetComponent<AxisImpactRig>();
            boundPartner=partner;partnerInjury=partner?partner.GetComponent<AxisActivity>():null;
            otherImpact=partner?partner.GetComponent<AxisImpactRig>():null;
            if(take==Take.Tango){
                if(!partner||actor==partner)return;
                if((bool)tangoLead!=(bool)tangoFollow)return;
                if(tangoLead&&tangoFollow){
                    if(Track.Count(tangoLead.bytes)<2||Track.Count(tangoLead.bytes)!=Track.Count(tangoFollow.bytes))return;
                    first=new Track(actor,"",tangoLead);second=new Track(partner,"follow",tangoFollow);
                    first.BindFeet();second.BindFeet();
                }
                Active=true;return;
            }
            if(Follow[k]!=""&&(!partner||partner==actor))return;
            if(take==Take.Slip){
                var profile=actor.GetComponent<BodyProfile>();
                if(profile&&profile.bodyType==BodyType.Female)BindHair();
            }
            first=new Track(actor,Lead[k]);
            if(take==Take.Salsa)BindSpacing();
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
            PairAdjustment=Vector3.zero;
            PalmGap=OverlapBefore=OverlapAfter=Correction=0;
            if(take==Take.Tango&&!partner)return;
            if(take==Take.Tango&&!ImportedTango){Dance(Clamp(time,0,8));return;}
            float frame=Clamp(time*Rate,0,Frames-1);
            first.Set(frame,floor,second==null,ImportedTango&&fitTangoLeader,fitTangoArms);
            second?.Set(frame,floor,false,fitTangoFollower,fitTangoArms);
            if(take==Take.Slip&&hair&&hair.sharedMesh==softHair)
                hair.SetBlendShapeWeight(pad,floor?100*SmoothStep(0,1,InverseLerp(121,149,frame)):0);
            if(take==Take.Limp&&mirrorLimp)Reflect();
            if(take==Take.Tango&&floor){Plant(leader);Plant(partner);}
            if(take==Take.Salsa&&partnerContacts&&spacing!=null){
                ApplySpacing(frame);
                return;
            }
            if(second!=null)Separate();
            if(ImportedTango&&partnerContacts){
                if(floor&&first.HasTargets&&second.HasTargets)ClearToes(frame);
                if(fitTangoLeader)first.AlignNeck();
                if(fitTangoFollower)second.AlignNeck();
                ImportedHold();
            }
            if(take==Take.Handshake){
                float w=SmoothStep(0,1,InverseLerp(21,44,frame))*(1-SmoothStep(0,1,InverseLerp(168,196,frame)));
                if(w>0)Join(first,second,48,48,w);
            }
            if(take==Take.Salsa){
                if(partnerContacts){
                    GuardHand(leader,44,partner);GuardHand(partner,10,leader);
                    GuardHand(leader,10,partner);GuardHand(partner,44,leader);
                }
                float w=1-SmoothStep(0,1,InverseLerp(.21f,.31f,Vector3.Distance(first.rig.Joint(48).position,second.rig.Joint(14).position)));
                if(w>0)Join(first,second,48,14,w);
                if(partnerContacts){ResolveFingers();}
            }
        }
        const int SamplesPerHand=40;
        readonly Vector4[] handA=new Vector4[SamplesPerHand],handB=new Vector4[SamplesPerHand];
        static void FingerPoints(AxisRig rig,int id,Vector4[] dst){
            float scale=rig.transform.lossyScale.x;
            int n=0;
            void Add(Vector3 p,float radius){dst[n++]=new Vector4(p.x,p.y,p.z,radius*scale);}
            var wrist=rig.Joint(id);
            Vector3 Local(float d,float z)=>wrist.TransformPoint(new Vector3(id==14?-d:d,0,z));
            for(int j=0;j<6;j++)
                Add(Vector3.Lerp(wrist.position,rig.Joint(id-2).position,j*.16f),.037f+j*.003f);
            for(int j=0;j<3;j++)for(int k=-1;k<=1;k++)Add(Local(.013f+j*.031f,k*.022f),.022f);
            for(int i=1;i<=19;i+=4){
                var root=rig.Joint(id+i);var mid=rig.Joint(id+i+1);var tip=rig.Joint(id+i+2);
                Add(root.position,.014f);Add((mid.position+root.position)*.5f,.013f);
                Add(tip.position,.016f);Add(mid.position,.012f);Add((tip.position+mid.position)*.5f,.011f);
            }
        }
        static void ShiftWrist(AxisRig actor,int hand,Vector3 shift){
            var wrist=actor.Joint(hand);var elbow=actor.Joint(hand-2);var arm=actor.Joint(hand-4);
            var rot=wrist.rotation;
            AxisRig.Solve(arm,elbow,wrist,wrist.position+shift,elbow.position-arm.position);
            wrist.rotation=rot;
        }
        void ResolveFingers(){
            for(int a=14;a<=48;a+=34)for(int b=14;b<=48;b+=34){
                var x=leader.Joint(a);var y=partner.Joint(b);
                if((x.position-y.position).sqrMagnitude>.28f)continue;
                FingerPoints(leader,a,handA);FingerPoints(partner,b,handB);
                var axis=(x.position-y.position).normalized;
                Vector3 shift=Vector3.zero;
                for(int pass=0;pass<6;pass++){
                    Vector3 correction=Vector3.zero;
                    foreach(var u in handA)foreach(var v in handB){
                        Vector3 d=(Vector3)u-(Vector3)v+shift;
                        float r=u.w+v.w;
                        if(d.sqrMagnitude>=r*r)continue;
                        var resolve=(d.normalized+axis*.38f).normalized*(r-d.magnitude);
                        if(resolve.sqrMagnitude>correction.sqrMagnitude)correction=resolve;
                    }
                    if(correction.sqrMagnitude<1e-8f)break;
                    shift=Vector3.ClampMagnitude(shift+correction,.106f);
                }
                if(shift.sqrMagnitude>0){ShiftWrist(leader,a,shift*.5f);ShiftWrist(partner,b,-shift*.5f);}
            }
        }
        // Report the inferred support weight and pivot in ankle-local space.
        // The weight is independent of whether the runtime correction is enabled.
        public float TangoSupport(bool follower,bool right,float time,out Vector3 localPoint){
            localPoint=Vector3.zero;
            if(!ImportedTango||!float.IsFinite(time))return 0;
            return (follower?second:first).Support(right?1:0,Clamp(time*Rate,0,Frames-1),out localPoint,out _);
        }
        void ClearToes(float frame){
            var aLock=first.PinFeet(frame);
            var bLock=second.PinFeet(frame);
            var up=leader.transform.up;
            for(int i=38;i<=72;i+=34)for(int j=38;j<=72;j+=34){
                var a=leader.Joint(i);var b=partner.Joint(j);
                var local=new Vector3(0,-.061f,.161f);
                var delta=a.TransformPoint(local)-b.TransformPoint(local);
                float unit=(a.lossyScale.x+b.lossyScale.x)*.5f;
                float height=Vector3.Dot(delta,up)/unit;
                float distance=Vector3.ProjectOnPlane(delta,up).magnitude/unit;
                if(distance>=.163f||Abs(height)>=.089f)continue;
                var across=Vector3.ProjectOnPlane(delta,up);
                var direction=across.normalized;
                if(distance<.025f)direction=Vector3.ProjectOnPlane(a.position-b.position,up).normalized;
                // Separate adjacent planted feet in the floor plane. Transfer
                // clearance to the higher foot as it enters its swing phase.
                float swing=SmoothStep(0,1,InverseLerp(.008f,.034f,Abs(height)));
                float lift=SmoothStep(0,1,InverseLerp(.163f,.078f,distance))*(.089f-Abs(height))*swing;
                var step=direction*(.5f*Max(0,.141f-distance)*(1-swing));
                void Shift(AxisRig rig,int id,Vector3 offset){
                    if(offset.sqrMagnitude<1e-10f)return;
                    var thigh=rig.Joint(id-4);var knee=rig.Joint(id-2);var foot=rig.Joint(id);
                    var held=foot.rotation;
                    AxisRig.Solve(thigh,knee,foot,foot.position+offset*unit,knee.position-thigh.position);
                    foot.rotation=held;
                }
                // Assign clearance to the moving leg, including while its
                // support weight is fading. A fixed pivot must not slide.
                float freeA=1-(i==38?aLock.x:aLock.y);
                float freeB=1-(j==38?bLock.x:bLock.y);
                float share=freeA+freeB>1e-5f?freeB/(freeA+freeB):.5f;
                Shift(leader,i,step*(2*(1-share))+up*(height>0?lift:0));
                Shift(partner,j,-step*(2*share)+up*(height<0?lift:0));
            }
        }
        void ImportedHold(){
            var up=leader.transform.up;
            var a=leader.Joint(14);var b=partner.Joint(48);
            Vector3 axis=Vector3.ProjectOnPlane(partner.Joint(44).position-leader.Joint(10).position,up).normalized;
            if(axis.sqrMagnitude<.5f)return;
            var across=Vector3.Cross(up,axis);
            float strength=1-SmoothStep(0,1,InverseLerp(.38f,.54f,Vector3.Distance(a.position,b.position)));
            var centre=(a.position+b.position)*.5f;
            Vector3 off=axis*.0315f+up*.064f;
            Vector3 otherOffset=axis*.0315f+across*.050f;
            float sa=leader.transform.lossyScale.x,sb=partner.transform.lossyScale.x;
            bool adapted=fitTangoArms&&fitTangoLeader&&fitTangoFollower&&first.HasTargets&&second.HasTargets;
            var gripRotation=Quaternion.identity;
            var roll=Quaternion.identity;
            float pivot=0;
            if(adapted){
                // As the palms roll apart, move each contact patch inward by
                // up to 2.25 mm. Fade the correction with the grip.
                var span=b.position-a.position;
                strength=1-SmoothStep(0,1,InverseLerp(.27f,.455f,span.magnitude));
                pivot=SmoothStep(0,1,InverseLerp(.11f,.21f,span.magnitude));
                float seat=.00225f*SmoothStep(0,1,InverseLerp(.32f,.64f,pivot));
                // Retain clearance for the fingertips while opening.
                float release=.0045f*(1-SmoothStep(0,1,InverseLerp(.72f,.98f,strength)));
                var inset=axis*(strength*(seat-release));
                off-=inset;
                otherOffset-=inset;
                // Let the two palms pivot around the shared contact as the
                // wrists separate, without changing either local grip anchor.
                roll=Quaternion.AngleAxis(-17*pivot,axis);
                off=roll*off;
                otherOffset=Quaternion.Inverse(roll)*otherOffset;
                var rest=off*sa+otherOffset*sb;
                gripRotation=Quaternion.FromToRotation(rest,Vector3.RotateTowards(rest,span,1.55f,0));
                off=gripRotation*off;
                otherOffset=gripRotation*otherOffset;
                // Share residual reach according to actor size. Keep the
                // smaller dancer closer to the captured wrist path.
                float Leg(AxisRig rig)=>Vector3.Distance(rig.Joint(34).position,rig.Joint(36).position)
                    +Vector3.Distance(rig.Joint(36).position,rig.Joint(38).position);
                var bias=Clamp((Leg(partner)-Leg(leader))/(sa+sb)*.59f,-.03f,.03f);
                centre=Vector3.Lerp(a.position+off*sa,b.position-otherOffset*sb,.5f-bias);
            }
            float Reach(AxisRig rig,int id){
                return Vector3.Distance(rig.Joint(id).position,rig.Joint(id+2).position)
                    +Vector3.Distance(rig.Joint(id+2).position,rig.Joint(id+4).position)-.002f;
            }
            float ra=adapted?Reach(leader,10):.548f*sa;
            float rb=adapted?Reach(partner,44):.548f*sb;
            // Keep the contact point in both reachable workspaces.
            for(int j=0;j<3;j++){
                var ca=leader.Joint(10).position+off*sa;
                var cb=partner.Joint(44).position-otherOffset*sb;
                centre=ca+Vector3.ClampMagnitude(centre-ca,ra);
                centre=cb+Vector3.ClampMagnitude(centre-cb,rb);
            }
            void Grip(AxisRig rig,int i,float scale,float sign){
                var shoulder=rig.Joint(i);var elbow=rig.Joint(i+2);var hand=rig.Joint(i+4);
                var rotation=hand.rotation;
                var goal=Vector3.Lerp(hand.position,centre+(sign<0?off:otherOffset)*(scale*sign),strength);
                // Project the original elbow onto the feasible bend circle
                // instead of using an elbow already displaced by the wrist IK.
                var bend=elbow.position-shoulder.position-up*.035f;
                if(adapted)bend=Vector3.Lerp(bend,sign<0?first.gripPole:second.gripPole,.85f);
                AxisRig.Solve(shoulder,elbow,hand,goal,bend);
                // Turn the palms to face each other before the fingers meet.
                // Keep the captured wrist blend and finger timing independent.
                float remaining=1-strength;
                float turn=adapted?1-remaining*remaining*remaining:strength;
                hand.rotation=Quaternion.Slerp(rotation,gripRotation*(sign<0?roll:Quaternion.Inverse(roll))*Quaternion.LookRotation(sign<0?across:up,axis*sign),turn);
                // Curl around the opposite palm only after the wrist turns.
                // The leading little finger shares space with the other thumb.
                Vector4 curl=default;
                if(adapted){
                    // Blend the two grasp shapes by relative hand scale.
                    float size=InverseLerp(-.04f,.04f,(sb-sa)/(sa+sb));
                    curl=sign<0
                        ?new Vector4(14,28-4*pivot*pivot*pivot-9*size,
                            Max(0,5+15*pivot-7*size),Max(0,18*pivot-10-5*size))
                        :new Vector4(28+11*pivot+5*size,31+5*size,25-3*pivot+5*size,24-20*pivot+2*size);
                    curl*=SmoothStep(0,1,InverseLerp(.89f,1,strength));
                }
                Wrap(rig,i+4,strength,curl);
                if(adapted&&sign>0){
                    // Let the thumb open as the opposite little finger curls in.
                    var thumb=rig.Joint(i+5);
                    float angle=Quaternion.Angle(Quaternion.identity,roll);
                    float opening=Lerp(Min(angle*.82f,8),Min(angle*.76f,6.2f),SmoothStep(0,1,InverseLerp(.70f,1,strength)));
                    thumb.localRotation=Quaternion.AngleAxis(opening*strength,Vector3.forward)*thumb.localRotation;
                }
            }
            if(adapted){
                float miss=Max(Vector3.Distance(centre-off*sa,leader.Joint(10).position)-ra,
                               Vector3.Distance(centre+otherOffset*sb,partner.Joint(44).position)-rb);
                strength*=1-SmoothStep(0,1,InverseLerp(0,.026f,miss));
            }
            if(strength>0){Grip(leader,10,sa,-1);Grip(partner,44,sb,1);}
            GuardHand(leader,44,partner,fitTangoFollower&&second.HasTargets,adapted);
            GuardHand(partner,10,leader,false,adapted);
            if(strength>.999f)PalmGap=Vector3.Distance(a.position+off*sa,b.position-otherOffset*sb);
        }
        // Project the hand and distal forearm away from the torso before solving the arm.
        static void GuardHand(AxisRig actor,int arm,AxisRig other,bool guardShoulder=false,bool adapted=false){
            var hand=actor.Joint(arm+4);var elbow=actor.Joint(arm+2);var shoulder=actor.Joint(arm);
            var held=hand.rotation;
            float scale=other.transform.lossyScale.x;
            var right=other.Joint(3).right;var up=other.Joint(3).up;
            var front=other.Joint(3).forward;
            var goal=hand.position;
            for(int pass=0;pass<3;pass++)for(int k=-1;k<=3;k++){
                var tip=k<0?Vector3.Lerp(goal,elbow.position,.27f):goal+hand.right*((arm==44?1:-1)*k*.055f*actor.transform.lossyScale.x);
                var centre=other.Joint(2).position;
                centre+=up*Clamp(Vector3.Dot(tip-centre,up),-.27f*scale,.18f*scale);
                if(Vector3.Dot(tip-centre,up)>.10f){
                    var skull=other.Joint(5).position+up*(.078f*scale);
                    var separation=tip-skull;
                    var safe=.112f*scale+.043f*actor.transform.lossyScale.x;
                    if(separation.magnitude<safe)goal+=separation.normalized*(safe-separation.magnitude);
                }
                var d=tip-centre;
                float r=(k<=1?.05f:.036f)*actor.transform.lossyScale.x;
                if(adapted&&!guardShoulder)r*=.87f;
                var n=right*(Vector3.Dot(d,right)/(.162f*scale+r))+front*(Vector3.Dot(d,front)/(.136f*scale+r))+up*(Vector3.Dot(d,up)/(.108f*scale+r));
                if(n.sqrMagnitude<1){
                    float distance=n.magnitude;
                    // At the centre line the nearest exit can flip across the torso.
                    // Keep the forearm on the side from which it entered.
                    Vector3 entry=Vector3.ProjectOnPlane(elbow.position-centre,up).normalized;
                    var direction=Vector3.Lerp(entry,n.normalized,SmoothStep(0,1,InverseLerp(.08f,.50f,distance)));
                    goal+=direction*((1-distance)*(.17f*scale+r));
                }
            }
            if(guardShoulder){
                // The free hand can wrap past the torso onto the deltoid.
                var start=other.Joint(10).position;
                var segment=other.Joint(12).position-start;
                float radius=.079f*scale+.019f*actor.transform.lossyScale.x;
                for(int pass=0;pass<3;pass++)for(int j=49;j<=67;j++){
                    var point=goal+(actor.Joint(j).position-hand.position);
                    var t=Clamp01(Vector3.Dot(point-start,segment)/Max(segment.sqrMagnitude,1e-8f));
                    var delta=point-start-segment*t;
                    goal+=delta.normalized*Max(0,radius-delta.magnitude);
                    var trunk=other.Joint(2).position;
                    if(adapted){
                        // Check the pelvis as the open hand passes below the ribs.
                        var hip=other.Joint(68).position;
                        var thigh=other.Joint(70).position-hip;
                        var closest=hip+thigh*Clamp(Vector3.Dot(point-hip,thigh)/Max(1e-8f,thigh.sqrMagnitude),0,.55f);
                        var away=point-closest;
                        goal+=away.normalized*Max(0,.122f*scale-away.magnitude);
                    }
                    var radial=point-trunk-up*Clamp(Vector3.Dot(point-trunk,up),-.27f*scale,.18f*scale);
                    goal+=radial.normalized*Max(0,(adapted?.181f:.202f)*scale-radial.magnitude);
                }
            }
            if(adapted){
                // Deflect the fingers before shifting the wrist away from the head.
                var tip=hand.right*((guardShoulder?.135f:-.135f)*actor.transform.lossyScale.x);
                var turn=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(tip,tip+goal-hand.position),guardShoulder?23:20);
                goal-=turn*tip-tip;
                held=turn*held;
                // The thumb and outer fingers follow different arcs when the
                // wrist turns. Recheck them against the partner's upper arm.
                if(guardShoulder){
                    var origin=other.Joint(10).position;
                    var axis=other.Joint(12).position-origin;
                    for(int j=49;j<=67;j++){
                        var d=goal+turn*(actor.Joint(j).position-hand.position)-origin;
                        d-=axis*Clamp01(Vector3.Dot(d,axis)/Max(1e-8f,axis.sqrMagnitude));
                        goal+=d.normalized*Max(0,.085f*scale+.019f*actor.transform.lossyScale.x-d.magnitude);
                    }
                }
            }
            if(!guardShoulder&&(goal-hand.position).sqrMagnitude<1e-10f)return;
            var pole=actor.Joint(3).right*(arm==44?1:-1)-actor.transform.up*.72f;
            // Keep a consistent pole even as contact begins or ends.
            var bend=elbow.position-shoulder.position+pole*.145f;
            if(guardShoulder){
                var chest=actor.Joint(3);
                var reach=(goal-shoulder.position).normalized;
                var transported=Quaternion.FromToRotation(chest.forward,reach)*(chest.right-chest.up*.85f);
                bend=transported*(adapted?.09f:.34f)+(elbow.position-shoulder.position);
            }
            AxisRig.Solve(shoulder,elbow,hand,goal,bend);
            hand.rotation=held;
        }
        void Join(Track a,Track b,int left,int right,float w){
            Transform x=a.rig.Joint(left),y=b.rig.Joint(right);
            Vector3 axis=(b.rig.Joint(right-4).position-a.rig.Joint(left-4).position).normalized;
            Vector3 mid=(x.position+y.position)*.5f;
            // The common palm centre lies on two spheres set by captured shoulder-to-wrist reach.
            // Project onto their intersection circle, keeping the point nearest the recorded hands.
            Vector3 shoulderA=a.rig.Joint(left-4).position,shoulderB=b.rig.Joint(right-4).position;
            Vector3 side=Vector3.Cross(Vector3.up,axis).normalized;
            Vector3 grip=axis*.074f-side*.0325f;
            Vector3 origin=shoulderA+grip*(a.scale*a.rig.transform.lossyScale.x);
            Vector3 end=shoulderB-grip*(b.scale*b.rig.transform.lossyScale.x);
            var baseline=(end-origin).normalized;
            float ra=Vector3.Distance(shoulderA,x.position),rb=Vector3.Distance(shoulderB,y.position);
            float span=Vector3.Distance(origin,end);
            if(span>.04f&&Vector3.Dot(end-origin,axis)>0){
                float along=Clamp((ra*ra-rb*rb+span*span)/(2*span),0,span);
                var radial=Vector3.ProjectOnPlane(mid-origin,baseline);
                float radius=Sqrt(Max(0,ra*ra-along*along));
                var point=origin+baseline*along+radial.normalized*radius;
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
                var target=mid-grip*(d/.074f)*(tr==a?1:-1);
                var q=wrist.rotation;
                var shoulder=r.Joint(k-4);var elbow=r.Joint(k-2);
                var source=wrist.position-shoulder.position;
                var aim=Vector3.Slerp(source,target-shoulder.position,w);
                // Let go along the palm normal and withdraw before rolling the wrist.
                if(take==Take.Handshake&&w<1){
                    float release=4*w*(1-w)*(tr==a?1:-1);
                    aim+=(side*.049f-axis*.069f)*release;
                }
                var pole=Quaternion.FromToRotation(source,aim)*(elbow.position-shoulder.position);
                AxisRig.Solve(shoulder,elbow,wrist,shoulder.position+aim,pole);
                wrist.rotation=Quaternion.Slerp(q,rot,w);
                for(int n=k+5;n<=k+17;n+=4)for(int j=0;j<3;j++)
                    r.Joint(n+j).localRotation=Quaternion.AngleAxis(-sign*w*(j==1?9:2),Vector3.forward);
            }
            Reach(a,left,axis);Reach(b,right,-axis);
            PalmGap=Vector3.Distance(x.position+grip*(a.scale*a.rig.transform.lossyScale.x),y.position-grip*(b.scale*b.rig.transform.lossyScale.x));
        }
    }
}
