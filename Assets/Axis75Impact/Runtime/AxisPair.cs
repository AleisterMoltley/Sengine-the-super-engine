using UnityEngine;
using static UnityEngine.Mathf;
namespace Axis75.Gameplay {
    public sealed partial class AxisPerformance {
        public bool partnerContacts=true;
        public float OverlapBefore{get;private set;}
        public float OverlapAfter{get;private set;}
        public float Correction{get;private set;}
        // Conservative inner volumes. Allow finger and palm contact.
        static readonly int[] ends={0,0,0,2,2,3,3,5,5,5,10,12,44,46,34,36,68,70,36,38,70,72,10,10,44,44,34,34,68,68,36,36,70,70,38,38,72,72,12,12,46,46};
        static readonly float[] radius={.119f,.112f,.135f,.092f,.099f,.053f,.053f,.068f,.068f,.056f,.056f,.059f,.059f,.075f,.075f,.055f,.055f,.057f,.057f,.04f,.04f};
        readonly Vector3[] one=new Vector3[radius.Length],two=new Vector3[radius.Length];
        static void Points(AxisRig actor,Vector3[] into){
            for(int i=0;i<into.Length;i++){
                into[i]=(actor.Joint(ends[i*2]).position+actor.Joint(ends[i*2+1]).position)*.5f;
                if(i==4)into[i]+=actor.Joint(5).up*.072f*actor.transform.lossyScale.x;
            }
        }
        void Separate(){
            Points(leader,one);Points(partner,two);
            float a=leader.transform.lossyScale.x,b=partner.transform.lossyScale.x;
            var up=leader.transform.up;
            var dir=Vector3.ProjectOnPlane(two[0]-one[0],up).normalized;
            if(dir.sqrMagnitude<.5f)dir=leader.transform.forward;
            float depth=0,shift=0;
            for(int i=0;i<one.Length;i++)for(int j=0;j<two.Length;j++){
                var d=two[j]-one[i];float r=radius[i]*a+radius[j]*b;
                if(d.sqrMagnitude>=r*r)continue;
                depth=Max(depth,r-d.magnitude);
                float dot=Vector3.Dot(dir,d);
                shift=Max(shift,Sqrt(Max(0,r*r-d.sqrMagnitude+dot*dot))-dot);
            }
            OverlapBefore=OverlapAfter=depth;
            if(!partnerContacts||depth==0)return;
            Correction=Min(shift,.18f*Min(a,b));
            var delta=dir*Correction;
            leader.Joint(0).position-=delta*.5f;partner.Joint(0).position+=delta*.5f;
            OverlapAfter=0;
            for(int i=0;i<one.Length;i++)for(int j=0;j<two.Length;j++)
                OverlapAfter=Max(OverlapAfter,radius[i]*a+radius[j]*b-(two[j]+delta-one[i]).magnitude);
        }
        static void Plant(AxisRig actor){
            float bottom=float.MaxValue;
            for(int side=0;side<2;side++){
                var foot=actor.Joint(side==0?38:72);
                var local=actor.transform.worldToLocalMatrix*foot.localToWorldMatrix;
                foreach(var pt in sole){
                    var v=pt;if(side==1)v.x=-v.x;
                    bottom=Min(bottom,local.MultiplyPoint3x4(v).y);
                }
            }
            actor.Joint(0).localPosition-=Vector3.up*Clamp(bottom-.004f,-.35f,.35f);
        }
        // Support vertices sampled from the default Axis75 sole in ankle space.
        static readonly Vector3[] sole={
            new(-0.01041f,-0.06438f,-0.05123f),
            new(-0.00416f,-0.06562f,-0.05222f),
            new(0.00316f,-0.06579f,-0.05220f),
            new(0.01011f,-0.06477f,-0.05108f),
            new(0.01406f,-0.06336f,-0.05010f),
            new(-0.01727f,-0.05629f,-0.05043f),
            new(-0.01231f,-0.05849f,-0.05249f),
            new(-0.00558f,-0.05943f,-0.05431f),
            new(0.00172f,-0.05969f,-0.05466f),
            new(0.00887f,-0.05960f,-0.05337f),
            new(0.01421f,-0.05932f,-0.05133f),
            new(-0.01705f,-0.07108f,-0.04283f),
            new(-0.00451f,-0.07428f,-0.04602f),
            new(0.00305f,-0.07439f,-0.04613f),
            new(0.01500f,-0.07187f,-0.04367f),
            new(-0.01893f,-0.06599f,-0.04475f),
            new(-0.01366f,-0.06777f,-0.04757f),
            new(-0.00714f,-0.06964f,-0.04919f),
            new(0.00016f,-0.07035f,-0.04971f),
            new(0.00770f,-0.06946f,-0.04897f),
            new(0.02174f,-0.06421f,-0.04311f),
            new(-0.02482f,-0.05641f,-0.04324f),
            new(-0.02065f,-0.05936f,-0.04649f),
            new(-0.01588f,-0.06208f,-0.04934f),
            new(0.01813f,-0.05951f,-0.04849f),
            new(0.02219f,-0.05968f,-0.04463f),
            new(-0.01100f,-0.08156f,-0.03679f),
            new(-0.00436f,-0.08253f,-0.03797f),
            new(0.00306f,-0.08257f,-0.03806f),
            new(0.01042f,-0.08148f,-0.03699f),
            new(-0.01929f,-0.07332f,-0.03822f),
            new(0.02206f,-0.07192f,-0.03617f),
            new(-0.02607f,-0.06510f,-0.03688f),
            new(0.01828f,-0.07032f,-0.04224f),
            new(-0.02740f,-0.05879f,-0.03865f),
            new(-0.02371f,-0.06233f,-0.04196f),
            new(0.02973f,-0.05723f,-0.03579f),
            new(-0.00314f,-0.08736f,-0.02837f),
            new(0.00301f,-0.08732f,-0.02839f),
            new(0.00703f,-0.08708f,-0.02782f),
            new(-0.01844f,-0.08143f,-0.02925f),
            new(-0.01322f,-0.08334f,-0.03146f),
            new(-0.00672f,-0.08511f,-0.03225f),
            new(0.00034f,-0.08552f,-0.03285f),
            new(0.01658f,-0.08163f,-0.03101f),
            new(-0.02589f,-0.07239f,-0.02916f),
            new(-0.02412f,-0.07057f,-0.03494f),
            new(0.03018f,-0.06494f,-0.02923f),
            new(-0.03327f,-0.05723f,-0.02896f),
            new(0.02731f,-0.06407f,-0.03581f),
            new(-0.01067f,-0.08769f,-0.02148f),
            new(-0.00504f,-0.08845f,-0.02329f),
            new(0.00904f,-0.08763f,-0.02334f),
            new(0.01381f,-0.08686f,-0.02039f),
            new(-0.01987f,-0.08265f,-0.02287f),
            new(-0.00900f,-0.08666f,-0.02729f),
            new(0.01039f,-0.08651f,-0.02645f),
            new(0.02155f,-0.08110f,-0.02377f),
            new(-0.02724f,-0.07384f,-0.02284f),
            new(0.02955f,-0.07136f,-0.02124f),
            new(-0.03323f,-0.06466f,-0.02142f),
            new(0.02712f,-0.07144f,-0.02804f),
            new(-0.03194f,-0.06309f,-0.02731f),
            new(0.03653f,-0.05657f,-0.02079f),
            new(0.03440f,-0.05535f,-0.02754f),
            new(-0.01169f,-0.08827f,-0.01483f),
            new(-0.00553f,-0.08951f,-0.01629f),
            new(0.00160f,-0.08977f,-0.01656f),
            new(0.00858f,-0.08888f,-0.01650f),
            new(-0.02503f,-0.08058f,-0.01353f),
            new(-0.02108f,-0.08326f,-0.01595f),
            new(-0.01595f,-0.08609f,-0.01794f),
            new(0.02228f,-0.08219f,-0.01653f),
            new(0.02975f,-0.07257f,-0.01636f),
            new(0.03596f,-0.06312f,-0.01269f),
            new(0.03436f,-0.06330f,-0.01948f),
            new(-0.04034f,-0.04899f,-0.01321f),
            new(-0.03834f,-0.05307f,-0.01728f),
            new(-0.00571f,-0.08986f,-0.00886f),
            new(0.00157f,-0.09024f,-0.00901f),
            new(-0.01664f,-0.08647f,-0.01055f),
            new(-0.03730f,-0.06027f,-0.00897f),
            new(0.03992f,-0.05235f,-0.00891f),
            new(0.00917f,-0.09200f,0.12028f),
            new(-0.01358f,-0.09199f,0.12769f),
            new(-0.01351f,-0.09165f,0.13533f),
            new(0.00946f,-0.09200f,0.13536f),
            new(-0.00595f,-0.09173f,0.14293f),
            new(-0.04693f,-0.07845f,0.16821f),
            new(-0.04330f,-0.08154f,0.16652f),
            new(0.04434f,-0.08639f,0.17650f),
            new(-0.04643f,-0.07810f,0.17099f),
            new(-0.04311f,-0.08086f,0.17295f),
            new(-0.04091f,-0.07883f,0.17648f),
            new(-0.04040f,-0.08072f,0.17592f),
            new(0.04436f,-0.08741f,0.18860f),
            new(-0.02490f,-0.08112f,0.18901f),
            new(-0.00240f,-0.08660f,0.19363f),
            new(-0.00134f,-0.08713f,0.19254f),
            new(0.03937f,-0.08905f,0.19630f),
            new(0.04462f,-0.08757f,0.19619f),
            new(-0.02397f,-0.07895f,0.19180f),
            new(0.04842f,-0.08436f,0.19591f),
            new(0.05064f,-0.08098f,0.19567f),
            new(0.01735f,-0.08739f,0.20132f),
            new(0.03930f,-0.08877f,0.20329f),
            new(0.04411f,-0.08745f,0.20340f),
            new(-0.00288f,-0.08099f,0.20116f),
            new(0.01732f,-0.08555f,0.20517f),
            new(0.04832f,-0.08265f,0.20355f),
            new(0.05043f,-0.08138f,0.20021f),
            new(0.03576f,-0.08672f,0.20896f),
            new(0.03952f,-0.08730f,0.20844f),
            new(0.04294f,-0.08741f,0.20742f),
            new(0.01318f,-0.08082f,0.20830f),
            new(0.01725f,-0.08203f,0.20871f),
            new(0.03935f,-0.08437f,0.21211f),
            new(0.04443f,-0.08348f,0.21034f),
            new(0.04647f,-0.07559f,0.21060f),
            new(0.03613f,-0.07875f,0.21481f),
            new(0.03924f,-0.08104f,0.21474f),
            new(0.04263f,-0.08149f,0.21427f),
        };
        // An original eight-count pattern with alternating contacts and a quarter turn.
        static readonly Vector2[] steps={new(0,0),new(0,.19f),new(.16f,.31f),new(.16f,.52f),new(.16f,.70f),new(.16f,.70f),new(.36f,.70f),new(.52f,.54f),new(.52f,.54f)};
        static Vector3 Mark(int step,int side,int role){
            var yaw=Quaternion.Euler(0,90*SmoothStep(0,1,InverseLerp(3,6,step)),0);
            var p=steps[step];
            return new Vector3(p.x,0,p.y)+yaw*new Vector3(side*.1f*role-.042f*role,0,-.259f*role);
        }
        void Dance(float time){
            int beat=Min(7,FloorToInt(time));float phase=time-beat;
            float travel=SmoothStep(0,1,InverseLerp(.08f,.86f,phase));
            var world=leader.transform;
            var yaw=Quaternion.Euler(0,90*SmoothStep(0,1,InverseLerp(3,6,beat+travel)),0);
            void Pose(AxisRig actor,int role){
                actor.ResetPose();var hip=actor.Joint(0);float h=hip.localPosition.y;
                float scale=actor.transform.lossyScale.x;
                var forward=world.rotation*yaw*Quaternion.Euler(0,role==1?0:180,0);
                Vector3 Foot(int side){
                    bool swing=(beat%2==0?1:-1)*role==side;
                    int from=Max(0,beat-(swing?1:0));
                    Vector3 p=Mark(from,side,role);
                    if(swing)p=Vector3.Lerp(p,Mark(beat+1,side,role),travel)+Vector3.up*(.048f*Sin(PI*travel));
                    return world.position+world.rotation*p+world.up*(.095f*scale);
                }
                var l=Foot(-1);var r=Foot(1);
                var mid=(l+r)*.5f;
                hip.position=mid+world.up*((h-.155f-.014f*Sin(PI*phase))*scale)-forward*Vector3.forward*.025f;
                hip.rotation=forward;
                actor.Joint(2).localRotation=Quaternion.Euler(4,role*9*Cos(PI*time),0);
                actor.Joint(4).localRotation=Quaternion.Euler(-6,-12,0);
                for(int s=-1;s<=1;s+=2){
                    int i=s<0?34:68;
                    AxisRig.Solve(actor.Joint(i),actor.Joint(i+2),actor.Joint(i+4),s<0?l:r,forward*new Vector3(s*.1f,0,1));
                    bool moving=(beat%2==0?1:-1)*role==s;
                    float step=moving?Lerp(Max(0,beat-1),beat+1,travel):beat;
                    float footYaw=90*SmoothStep(0,1,InverseLerp(3,6,step));
                    actor.Joint(i+4).rotation=world.rotation*Quaternion.Euler(0,footYaw+(role==1?0:180)+4*s,0);
                }
            }
            Pose(leader,1);Pose(partner,-1);Separate();
            Vector3 normal=world.rotation*yaw*Vector3.forward;
            Vector3 lateral=world.rotation*yaw*Vector3.right;
            Vector3 hold=(leader.Joint(3).position+partner.Joint(3).position)*.5f-lateral*.465f+world.up*.105f;
            void Arm(AxisRig actor,int i,Vector3 goal,Vector3 pole){
                AxisRig.Solve(actor.Joint(i),actor.Joint(i+2),actor.Joint(i+4),goal,pole);
            }
            // Slightly stagger the wrists, with opposing palm normals and parallel fingers.
            float a=leader.transform.lossyScale.x,b=partner.transform.lossyScale.x;
            var offset=world.up*.064f+normal*.0315f;
            var otherOffset=lateral*.050f+normal*.0315f;
            Arm(leader,10,hold-offset*a,-lateral*.52f-world.up-normal*.55f);
            Arm(partner,44,hold+otherOffset*b,-lateral*.52f-world.up+normal*.55f);
            var up=world.up;
            Arm(leader,44,partner.Joint(10).position-normal*.092f+lateral*.024f-up*.187f,lateral-up*.72f);
            Arm(partner,10,leader.Joint(44).position+up*.109f+normal*.084f,lateral+up*.31f);
            leader.Joint(14).rotation=Quaternion.LookRotation(lateral,-normal);
            partner.Joint(48).rotation=Quaternion.LookRotation(up,normal);
            leader.Joint(48).rotation=Quaternion.LookRotation(up,lateral);
            partner.Joint(14).rotation=Quaternion.LookRotation(-lateral,up);
            Wrap(leader,14,1);Wrap(partner,48,1);
            ShapeHand(leader,48,4);ShapeHand(partner,14,9);
            PalmGap=Vector3.Distance(leader.Joint(14).position+offset*a,partner.Joint(48).position-otherOffset*b);
        }
        // Distribute additional finger flexion across the three phalanges.
        static void Wrap(AxisRig actor,int hand,float weight,Vector4 curl=default){
            int side=hand==14?-1:1;
            for(int f=0;f<4;f++){
                int i=hand+5+4*f;
                actor.Joint(i).localRotation=Quaternion.AngleAxis(-side*(weight*3+curl[f]),Vector3.forward);
                actor.Joint(i+1).localRotation=Quaternion.AngleAxis(-side*(weight*(39+f*2)+curl[f]*.65f),Vector3.forward);
                actor.Joint(i+2).localRotation=Quaternion.AngleAxis(-side*(weight*23+curl[f]*.4f),Vector3.forward);
            }
        }
        static void ShapeHand(AxisRig actor,int hand,float bend){
            int side=hand==14?-1:1;
            for(int f=0;f<4;f++){
                int i=hand+5+4*f;
                actor.Joint(i).localRotation=Quaternion.AngleAxis(-side*bend,Vector3.forward);
                actor.Joint(i+1).localRotation=Quaternion.AngleAxis(-side*bend,Vector3.forward);
            }
        }
    }
}
