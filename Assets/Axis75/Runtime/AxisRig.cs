using UnityEngine;

namespace Axis75
{
    /// <summary>Procedural pose layer for the AXIS 75 T-pose skeleton. The caller owns root motion.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(80)]
    public sealed class AxisRig : MonoBehaviour
    {
        public enum Gesture { None, Wave, ThumbsUp }
        [Tooltip("Forward movement in metres per second. Turn the root towards travel.")]
        [Range(0, 5)] public float speed;
        [Range(0,1)] public float crouch, leftGrip, rightGrip, jawOpen;
        [Range(-75,75)] public float lookYaw;
        [Range(-40,40)] public float lookPitch;
        public Gesture gesture;
        [Header("Optional world-space targets")]
        public Transform lookAt, leftHandTarget, rightHandTarget;
        [Range(0,1)] public float handIK = 1;
        public bool groundIK;
        [Tooltip("Select terrain layers only. Exclude the player.")] public LayerMask groundMask = 1;
        [Header("Runtime")]
        public bool playAutomatically = true;
        [SerializeField, HideInInspector] Transform[] bones;
        [SerializeField, HideInInspector] Vector3[] bind;
        public const int BoneCount = 75;
        public const float JumpDuration = .8f;
        public const float WalkSpeed = 1.4f, RunSpeed = 3.8f;
        public Transform Joint(int i) => bones[i];
        public Transform FindJoint(string boneName)
        {
            foreach (Transform t in bones) if (t.name == boneName) return t;
            return null;
        }
        public float PoseReachDrop { get; private set; }
        public float PoseCycle { get; private set; }
        public float PoseSpeed { get; private set; }
        public float PoseCrouch { get; private set; }
        public bool PoseInAir { get; private set; }
        public bool Jumping => jumpAge >= 0;
        float phase, time, jumpAge = -1, wave, thumb, velocity, duck;
        readonly float[] ground = new float[2], swings = new float[2], swingTimes = new float[2];
        readonly Vector3[] goals = new Vector3[2], normals = new Vector3[2];
        const float Tau = Mathf.PI * 2f;
        static float Ease(float a) { a = Mathf.Clamp01(a); return a*a*(3-2*a); }
        static float S(float a) => Mathf.Sin(Tau*a);
        static float C(float a) => Mathf.Cos(Tau*a);
        public static float Frequency(float v) => Mathf.Lerp(1f, 1.5625f, Mathf.InverseLerp(WalkSpeed,RunSpeed,v)) * Mathf.Lerp(.65f,1f,Mathf.Clamp01(v/WalkSpeed));
        public void Bind(Transform[] joints)
        {
            if (joints == null || joints.Length != BoneCount) throw new System.ArgumentException("AXIS requires 75 joints");
            bones = (Transform[])joints.Clone();
            bind = new Vector3[BoneCount];
            for(int i=0;i<bind.Length;i++) bind[i] = bones[i].localPosition;
        }
        public void ResetPose()
        {
            for(int i=0;i<BoneCount;i++) bones[i].SetLocalPositionAndRotation(bind[i],Quaternion.identity);
        }
        public void StandAfterFall()
        {
            speed=crouch=velocity=duck=phase=wave=thumb=0;
            jumpAge=-1;ground[0]=ground[1]=0;
            Sample(0,0,0);
        }
        public void Jump() { if (!Jumping) jumpAge = 0; }
        void LateUpdate()
        {
            if (playAutomatically && bones != null && bones.Length == BoneCount) Step(Time.deltaTime);
        }
        /// <summary>For manual stepping set playAutomatically to false. Call after moving the root.</summary>
        public void Step(float dt)
        {
            dt = Mathf.Max(0, dt);
            float blend = 1f-Mathf.Exp(-14*dt);
            velocity = Mathf.Lerp(velocity, Mathf.Clamp(speed,0,5), blend);
            duck = Mathf.Lerp(duck, Mathf.Clamp01(crouch), blend);
            wave = Mathf.Lerp(wave, gesture == Gesture.Wave ? 1:0, blend);
            thumb = Mathf.Lerp(thumb, gesture == Gesture.ThumbsUp ? 1:0, blend);
            phase = Mathf.Repeat(phase + dt * Frequency(velocity), 1f);
            time += dt;
            if(Jumping && (jumpAge+=dt) >= JumpDuration) jumpAge = -1;
            Sample(phase,time,velocity,duck,Jumping ? jumpAge/JumpDuration : -1,wave,thumb,false,dt);
        }
        /// <summary>Deterministic clip sampling. jump01 = -1 disables jumping. Offsets stay local.</summary>
        public void Sample(float cycle, float seconds, float metresPerSecond, float squat=0, float jump01=-1,
                           float waving=0, float approving=0, bool bakeHeight=false, float dt=0)
        {
            float v=Mathf.Clamp(metresPerSecond,0,5), move=Ease(v/.85f), run=Ease((v-WalkSpeed)/(RunSpeed-WalkSpeed));
            float air=jump01 < 0 ? 0 : Mathf.Sin(Mathf.PI*Mathf.Clamp01(jump01));
            float compress=jump01<0 ? 0 : Mathf.Pow(Mathf.Sin(Mathf.PI*2*jump01),2)*.24f;
            float low=Mathf.Clamp01(squat+compress);
            PoseCycle=Mathf.Repeat(cycle,1);
            PoseSpeed=v;PoseCrouch=low;PoseInAir=air>.035f;
            float breath=S(seconds*.25f)*(1-move), stride=S(cycle), sway=C(cycle-.18f)*move;
            float lift=bakeHeight ? .54f*air : 0;
            float drop=.028f+low*.265f+move*(.033f+run*.038f+(.021f+.02f*run)*C(cycle*2-.08f));
            bones[0].localPosition=bind[0]+new Vector3(.026f*sway,lift-drop+.004f*breath,-.11f*low);
            R(0,1+6*low,-7*stride*move,-3*sway);
            R(1,2+8*low+7*run,5*stride*move,2*sway);
            R(2,1.2f*breath+4*run+4*low,6*stride*move,1.5f*sway);
            R(3,-1+1.6f*breath,5*stride*move,-sway);
            float yaw=lookYaw,pitch=lookPitch;
            if(lookAt) {
                Vector3 d=transform.InverseTransformDirection(lookAt.position-bones[5].position);
                yaw=Mathf.Clamp(Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,-75,75);
                pitch=Mathf.Clamp(-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,-40,40);
            }
            R(4,-2-6*run-9*low+pitch*.28f,yaw*.28f,-1*waving);
            R(5,pitch*.6f-4*run-6*low-.9f*breath,yaw*.6f-6*stride*move,3*waving-2*approving);
            R(6,17*jawOpen,0,0);
            float blink=Ease(1-Mathf.Abs(Mathf.Repeat(seconds,4)-2.31f)/.094f);
            for (int side=0;side<2;side++) {
                int i=7+34*side, s=side*2-1;
                R(i,pitch*.12f,yaw*.12f,0);R(i+1,0,0,0);
                bones[i+1].localPosition=bind[i+1]+Vector3.down*(blink*.004f);
                PrepareFoot(side,s,Mathf.Repeat(cycle+.5f*side,1),v,move,run,low,air,lift,dt);

            }
            // Respect both leg lengths before solving either chain. Prevents stance-foot drift.
            float lowerBy=0;
            for(int side=0;side<2;side++){
                int a=34+34*side;
                Vector3 delta=transform.InverseTransformPoint(bones[a].position)-goals[side];
                float length=bind[a+2].magnitude+bind[a+4].magnitude-.003f;
                float maxHeight=Mathf.Sqrt(Mathf.Max(0,length*length-delta.x*delta.x-delta.z*delta.z));
                lowerBy=Mathf.Max(lowerBy,delta.y-maxHeight);
            }
            PoseReachDrop=Mathf.Min(.21f,lowerBy);
            bones[0].localPosition-=Vector3.up*PoseReachDrop;
            SolveLeg(34,0,-1,low,air,run); SolveLeg(68,1,1,low,air,run);
            Arm(9,-1,cycle,move,run,low,air,0,0,leftHandTarget,leftGrip);
            Arm(43,1,cycle,move,run,low,air,waving,approving,rightHandTarget,rightGrip);
        }
        void R(int i,float x,float y,float z) => bones[i].localRotation=Quaternion.Euler(x,y,z);
        void PrepareFoot(int side,int s,float t,float speedNow,float moving,float run,float low,float air,float lift,float dt)
        {
            float support=Mathf.Lerp(.60f,.33f,run);
            float reach=speedNow*support/(2*Frequency(speedNow));
            float x=Mathf.Clamp01((t-support)/(1-support));
            // Linear stance velocity cancels root travel. Hermite swing returns the foot.
            float z=t<support ? reach*(1-2*t/support) : reach*(2*Ease(x)-1);
            float swing=Mathf.Pow(Mathf.Sin(Mathf.PI*x),2);
            float y=swing*(.118f+.21f*run)*moving;
            z-=swing*.13f*run;
            z=Mathf.Lerp(z,s>0?.19f:-.16f,air);
            y+=air*(s>0?.205f:.11f);
            Vector3 goal=new Vector3(s*(.101f+.055f*low),.093f+lift+y,z);
            Vector3 up=transform.up;
            float g=0;
            if(groundIK && dt>0 && air<.05f && Physics.Raycast(transform.TransformPoint(goal+Vector3.up*(.31f-y)), -up,
                    out RaycastHit hit,.61f*transform.lossyScale.y,groundMask,QueryTriggerInteraction.Ignore)){
                g=Mathf.Clamp(transform.InverseTransformPoint(hit.point).y,-.12f,.18f);
                up=Vector3.Slerp(up,hit.normal,1-swing);
            }
            ground[side]=dt>0 ? Mathf.Lerp(ground[side],g,1-Mathf.Exp(-25*dt)) : 0;
            goal.y+=ground[side];
            goals[side]=goal;normals[side]=up;swings[side]=swing;swingTimes[side]=x;
        }
        void SolveLeg(int a,int side,int s,float low,float air,float run)
        {
            Vector3 goal=goals[side], up=normals[side];
            float swing=swings[side], x=swingTimes[side];
            Transform upper=bones[a], lower=bones[a+2], foot=bones[a+4];
            upper.localRotation=lower.localRotation=Quaternion.identity;
            Solve(upper,lower,foot,transform.TransformPoint(goal),transform.TransformDirection(new Vector3(s*(.08f+.32f*low),0,1)));
            float roll=swing*(26f+34*run)*Mathf.Cos(x*Mathf.PI)+air*15f;
            foot.rotation=Quaternion.FromToRotation(transform.up,up)*transform.rotation*Quaternion.Euler(roll,5*s,0);
            R(a+5,-swing*11f,0,0);R(a+6,-swing*6f,0,0);
            R(a+1,0,-s*low*4,0);R(a+3,0,s*2.5f,0);
        }
        static Quaternion Orient(int s,Vector3 direction,Vector3 palm)
        {
            Vector3 x=direction.normalized*s;
            Vector3 y=Vector3.ProjectOnPlane(-palm,x).normalized;
            return Quaternion.LookRotation(Vector3.Cross(x,y),y);
        }
        void Arm(int a,int s,float t,float move,float run,float low,float air,float waveWeight,float thumbWeight,Transform target,float grip)
        {
            float swing=s*C(t-.046f+.14f*run)*move, w=waveWeight, h=thumbWeight;
            R(a,0,-s*(4+low*9),s*(w*12-5+2*move*s*S(t)));
            Transform upper=bones[a+1], lower=bones[a+3], hand=bones[a+5];
            float angle=-5+swing*(24+22*run)+low*11+air*26-run*8;
            upper.localRotation=Quaternion.AngleAxis(-angle,Vector3.right)*Quaternion.Euler(0,0,-s*(76-low*7-air*22));
            lower.localRotation=Quaternion.Euler(0,-s*(13+run*57+move*7+low*27+air*25),0);
            hand.localRotation=Quaternion.Euler(s*9,s*4,0);
            if(w>0 || h>0){
                Quaternion root=transform.rotation;
                upper.rotation=Quaternion.Slerp(upper.rotation,root*Quaternion.FromToRotation(Vector3.right,new Vector3(.84f,-.35f,.48f))*Quaternion.AngleAxis(-32,Vector3.right),w);
                upper.rotation=Quaternion.Slerp(upper.rotation,root*Orient(s,new Vector3(.41f,-.85f,.29f),Vector3.left),h);
                lower.rotation=Quaternion.Slerp(lower.rotation,root*Orient(s,new Vector3(-.14f+.26f*S(t*2),1,.14f),Vector3.forward),w);
                lower.rotation=Quaternion.Slerp(lower.rotation,root*Orient(s,new Vector3(-.19f,.72f,.73f),Vector3.left),h);
                hand.rotation=Quaternion.Slerp(hand.rotation,root*Orient(s,new Vector3(-.25f+.57f*S(t*2-.04f),1,.02f),Vector3.forward),w);
                hand.rotation=Quaternion.Slerp(hand.rotation,root*Orient(s,new Vector3(-.9f,.09f,.38f),new Vector3(-.38f,0,-.9f)),h);
            }
            if(target && handIK>0){
                Vector3 pole=transform.TransformDirection(new Vector3(s*.6f,-1,-.38f));
                Quaternion end=hand.rotation;
                Solve(upper,lower,hand,Vector3.Lerp(hand.position,target.position,handIK),pole);
                hand.rotation=Quaternion.Slerp(end,target.rotation,handIK);
            }
            R(a+2,-s*4*run,0,0);R(a+4,s*(3+w*10),0,0);
            float fist=Mathf.Clamp01((.19f+run*.48f+grip)*(1-w)+h);
            R(a+6,s*4,-s*26*h+s*(28*grip+23*run),-s*(10*grip+20*run-9*h));
            R(a+7,0,s*20*grip,-s*(18*grip+24*run));R(a+8,0,0,-s*19*grip);
            for(int f=0;f<4;f++){
                int j=a+9+4*f;
                R(j,0,s*(f-1.5f)*w*3,-s*fist*f*2);
                R(j+1,0,s*(f-1.5f)*w*2,-s*fist*68);
                R(j+2,0,0,-s*fist*81);
                R(j+3,0,0,-s*fist*52);
            }
        }
        /// <summary>World-space two-bone IK with a pole direction. Unreachable goals are clamped.</summary>
        public static void Solve(Transform a,Transform b,Transform c,Vector3 target,Vector3 pole)
        {
            Vector3 origin=a.position, delta=target-origin;
            float l1=Vector3.Distance(origin,b.position), l2=Vector3.Distance(b.position,c.position);
            if(delta.sqrMagnitude<1e-10f || Mathf.Min(l1,l2)<1e-5f) return;
            Vector3 axis=delta.normalized, plane=Vector3.ProjectOnPlane(pole,axis);
            if(plane.sqrMagnitude<1e-8f) plane=Vector3.Cross(axis, Mathf.Abs(axis.y)<.9f ? Vector3.up:Vector3.right);
            float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(l1-l2)+.00001f,l1+l2-.00001f);
            float p=(d*d+l1*l1-l2*l2)/(2*d);
            Vector3 joint=origin+axis*p+plane.normalized*Mathf.Sqrt(Mathf.Max(0,l1*l1-p*p));
            a.rotation=Quaternion.FromToRotation(b.position-origin,joint-origin)*a.rotation;
            b.rotation=Quaternion.FromToRotation(c.position-b.position,origin+axis*d-b.position)*b.rotation;
        }
    }
}
