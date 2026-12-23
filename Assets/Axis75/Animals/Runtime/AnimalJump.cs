using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75.Animals {
    public enum AnimalJumpStage { None, Gather, Push, Flight, Land, Recover }
    public sealed partial class AnimalRig {
        [Header("Step jumps")]
        [Tooltip("Allow the built-in gait driver to jump a high riser after checking the path.")]
        public bool autoStepJumps=true;
        [Range(.65f,2)] public float maxJumpUp=1.42f;
        [Range(.65f,2)] public float maxJumpDown=1.55f;
        public AnimalJumpStage JumpStage{get;private set;}
        public bool Jumping=>JumpStage!=AnimalJumpStage.None;
        public float JumpProgress=>Jumping?Clamp01(jumpClock/(pushEnd+airTime+settleTime)):0;
        public float StepRiseMetres=>jumpEnd.y-jumpStart.y;
        public event Action JumpStarted,Landed;
        Vector3 jumpStart,jumpEnd,launchHip;
        readonly Quaternion[] launchPose=new Quaternion[AnimalFrame.Count];
        readonly Vector3[] launchFeet=new Vector3[4],pushFeet=new Vector3[4],landingFeet=new Vector3[4];
        float jumpRetry,jumpClock,gatherEnd,pushEnd,airTime,settleTime,launchSpeed,gravity;
        int jumpMask;
        bool closeRiser;
        public bool CanAutoJump=>autoStepJumps&&terrainIK&&advanceWithGait;
        // A short-legged animal can reach the riser with its muzzle
        // while the front pads are still well inside the lower tread.
        void LookOverRiser(float blend){
            if(blend<=0||!terrainIK)return;
            var f=Frame;var head=bones[6].position;
            var probe=head+transform.forward*((Max(f.rz,f.snout)+.045f)*Unit);
            probe.y=transform.position.y;
            if(!Surface(probe,out var hit)||hit.point.y-probe.y<=stepFraction*Withers)return;
            float lift=hit.point.y+Unit*(f.ry+.022f)-head.y;
            if(lift<=0)return;
            float angle=Min(36,Rad2Deg*Atan2(lift,(f.p[6].z-f.p[4].z)*Unit))*blend;
            bones[4].localRotation*=Pitch(-angle);
            bones[6].localRotation*=Pitch(angle*.43f);
        }
        Vector3 Arc(float t){
            float s=t*airTime;
            Vector3 p=Vector3.Lerp(jumpStart,jumpEnd,t);
            p.y=jumpStart.y+launchSpeed*s-.5f*gravity*s*s;
            return p;
        }
        bool JumpPad(Vector3 home,float h,out Vector3 point){
            point=default;
            if(!Surface(home,out var hit)||hit.normal.y<.965f||Abs(hit.point.y-home.y)>h*.055f)return false;
            var toe=transform.forward*PawRadius;var side=transform.right*PawRadius;
            for(int i=-1;i<=1;i+=2){
                if(!SameTread(hit,home+toe*2.35f+side*i)||!SameTread(hit,home-toe*1.22f+side*i))return false;
            }
            point=hit.point+hit.normal*(PawRadius+Min(.0015f,.003f*Unit));
            return true;
        }
        bool JumpPads(Vector3 center,Vector3[] pads){
            for(int j=0;j<4;j++){
                var foot=Frame.p[(j<2?28:37)+5*(j%2)];foot.y=0;
                // Tuck a paw a short distance under the shoulder or hip
                // if the relaxed stance would overhang the nosing.
                bool supported=false;
                for(int n=0;n<5;n++){
                    if(JumpPad(center+transform.rotation*foot*Unit,Withers,out pads[j])){supported=true;break;}
                    foot.z+=(j<2?-1:1)*.018f;
                }
                if(!supported)return false;
            }
            return true;
        }
        bool FlightClear(){
            float h=Withers,size=Unit;
            var f=Frame;var forward=transform.forward;
            int samples=Clamp(CeilToInt((jumpEnd-jumpStart).magnitude/(.12f*h)),12,48);
            for(int i=0;i<=samples;i++){
                float t=i/(float)samples;
                var pos=Arc(t);
                float y=h*(.83f-.08f*Abs(2*t-1));
                float tilt=Lerp(StepRiseMetres>0?.36f:.22f,StepRiseMetres>0?-.18f:-.36f,Ramp(.10f,.92f,t));
                var mid=pos+Vector3.up*y;
                float r=size*Min(.32f*f.h,f.bodyR+.045f);
                if(!Clearance(mid,r)||!Clearance(mid-(forward+Vector3.up*tilt)*f.front*size,r)||
                    !Clearance(mid+(forward+Vector3.up*tilt)*f.front*size,r))return false;
                var head=pos+forward*f.p[6].z*size+Vector3.up*(h*1.05f+tilt*size*f.front);
                float radius=size*Max(f.rx,f.ry);
                if(closeRiser){
                    head.y=pos.y+Max(h*1.05f+tilt*size*f.front,f.p[6].y*size+.09f*h);
                    head-=forward*.07f*size;
                }
                if(!Clearance(head,radius))return false;
            }
            return true;
        }
        // Only accept one predominantly vertical change between two firm
        // landings. An open ledge, a wall or a blind landing leaves the gait stopped.
        bool PlanJump(){
            var f=Frame;float h=Withers;
            if(!Surface(transform.position,out var pad)||pad.normal.y<.965f||
               Abs(pad.point.y-transform.position.y)>.15f*h)return false;
            jumpStart=pad.point;
            if(!JumpPads(jumpStart,pushFeet))return false;
            float up=maxJumpUp*(f.cat?1:.86f)*h,down=maxJumpDown*(f.cat?1:.91f)*h;
            float reach=(f.front+.52f)*Unit;
            float step=reach/28;
            Vector3 ahead=transform.forward;
            float ledge=0,dy=0;
            for(int i=1;i<=28;i++){
                var p=jumpStart+ahead*(i*step);
                if(!Probe(p+Vector3.up*(up+h*.25f),up+down+.46f*h,out var hit))return false;
                dy=hit.point.y-jumpStart.y;
                if(Abs(dy)<h*.06f)continue;
                if(dy>up||dy< -down||Abs(dy)<=stepFraction*h||hit.normal.y<.965f)return false;
                ledge=i*step;break;
            }
            if(ledge==0)return false;
            // Seek a landing near the centre of the next tread. Keep the rear
            // pads clear of its leading edge even for a long-backed animal.
            float first=ledge+(f.front+.165f)*Unit;
            float last=Min(ledge+((dy<0?.45f:.32f)+f.front)*Unit,(f.cat?3.5f:3.05f)*h);
            // Leave room to absorb the landing without pressing the muzzle
            // against a second riser. Keep all four pads on the same tread.
            if(dy>0){
                float nose=(f.p[6].z+f.rz+.06f)*Unit;
                var look=jumpStart+ahead*(last+nose)+Vector3.up*dy;
                if(Surface(look,out var next)&&next.point.y-look.y>stepFraction*h)
                    last=Min(last,first-.056f*Unit);
            }
            gravity=-Physics.gravity.y;
            if(gravity<.01f)return false;
            float peak=Max(0,dy)+h*(f.cat?.59f:.47f);
            launchSpeed=Sqrt(2*gravity*peak);
            airTime=(launchSpeed+Sqrt(2*gravity*(peak-dy)))/gravity;
            // Try a shallower landing before declining the jump. Check the
            // entire flight again for the selected pad, including the head.
            for(int pass=0;pass<(dy>0?2:1);pass++){
                closeRiser=pass!=0;
                for(float travel=last;travel>=first-.107f*Unit;travel-=h*.035f){
                    var p=jumpStart+ahead*travel+Vector3.up*dy;
                    if(!JumpPads(p,landingFeet)||!Surface(p,out var center)||Abs(center.point.y-p.y)>.04f*h)continue;
                    jumpEnd=center.point;
                    if(FlightClear())return true;
                }
            }
            return false;
        }
        public bool TryJumpStep(){
            if(!body||Busy||!terrainIK||!isActiveAndEnabled||!PlanJump())return false;
            if(meshContacts&&!pass){
                pass=GetComponent<PawGroundPass>();
                if(!pass)pass=gameObject.AddComponent<PawGroundPass>();
                pass.Bind(this);
            }
            launchHip=bones[0].localPosition;
            for(int i=0;i<launchPose.Length;i++)launchPose[i]=bones[i].localRotation;
            for(int i=0;i<4;i++)launchFeet[i]=Paw(i).position;
            float scale=Clamp(Sqrt(Withers/.2f),.8f,1.35f);
            gatherEnd=(Frame.cat?.17f:.22f)*scale;
            pushEnd=gatherEnd+.095f*scale;
            settleTime=(Frame.cat?.225f:.27f)*scale;
            jumpClock=0;JumpStage=AnimalJumpStage.Gather;
            jumpMask=0;
            for(int j=0;j<4;j++)if(feet[j].planted)jumpMask|=1<<j;
            Suspend();ReleaseGround();Grounded=true;GroundState=SupportState.Busy;
            JumpStarted?.Invoke();return true;
        }
        public void CancelJump(){
            if(!Jumping)return;
            transform.position=jumpStart;FinishJump(false);
        }
        void FinishJump(bool landed){
            JumpStage=AnimalJumpStage.None;Resume();RestartGait();ResetPose();
            GroundState=SupportState.Clear;
            if(terrainIK)Animate(0,0,0,0,0,0,0);
            if(landed)Landed?.Invoke();
        }
        void StepJump(float dt){
            sampleDt=dt;jumpClock+=dt;
            float t=jumpClock,arrival=pushEnd+airTime;
            if(t>=arrival+settleTime){transform.position=jumpEnd;FinishJump(true);return;}
            float gather=Ramp(0,gatherEnd,t),push=Ramp(gatherEnd,pushEnd,t);
            float fly=Clamp01((t-pushEnd)/airTime);
            float land=Clamp01((t-arrival)/settleTime);
            float absorb=Ramp(0,.35f,land),rise=Ramp(.38f,1,land);
            float flight=Sin(PI*fly),scale=Frame.unit;
            float up=StepRiseMetres>0?1:0;
            JumpStage=t<gatherEnd?AnimalJumpStage.Gather:t<pushEnd?AnimalJumpStage.Push:
                t<arrival?AnimalJumpStage.Flight:land<.38f?AnimalJumpStage.Land:AnimalJumpStage.Recover;
            Grounded=JumpStage!=AnimalJumpStage.Flight;
            transform.position=Arc(fly);
            float crouch=gather*(1-push),shock=absorb*(1-rise);
            float pitch=(up>0?-7:9)*crouch+Lerp(up>0?-24:-13,up>0?12:23,Ramp(.10f,.92f,fly))*push*(1-absorb);
            ResetPose();
            var hip=bones[0];
            // On a steep ascent the muzzle passes the next riser before
            // the paws do. Keep the neck extended through the compression.
            float steep=InverseLerp(.62f,.93f,StepRiseMetres/Withers);
            float offset=(-.19f+.05f*steep)*crouch+(-.23f+.072f*steep)*shock+.045f*flight;
            var local=Frame.p[0]+new Vector3(0,offset*Frame.h,-(.068f+.059f*steep)*crouch+(.039f-.094f*steep)*shock);
            local.y+=Sin(pitch*Deg2Rad)*Frame.front;
            hip.localPosition=Vector3.Lerp(launchHip,local*scale,gather);
            hip.localRotation=Quaternion.Slerp(launchPose[0],Pitch(pitch),gather);
            bones[1].localRotation=Pitch(7*crouch+10*flight-4*shock);
            bones[2].localRotation=Pitch(-11*flight-8*crouch+4*shock);
            float liftChin=up*Max(crouch,Ramp(.53f,.94f,fly)*(1-rise))*(closeRiser?1:.53f+.47f*steep);
            bones[4].localRotation=Pitch(-.55f*pitch-8*crouch+6*shock-31*liftChin);
            bones[5].localRotation=Pitch(-.25f*pitch+8*(1-up)*(1-rise)*gather);
            bones[6].localRotation=Pitch(5*flight-4*shock+14*liftChin);
            for(int k=14;k<24;k++){
                float wave=Sin(PI*Clamp01((t-pushEnd+.08f-.012f*(k-14))/(airTime+.2f)));
                bones[k].localRotation=Pitch((k==14?22:2.2f)*wave-(k==14?pitch:0));
            }
            if(gather<1)for(int i=1;i<24;i++)
                bones[i].localRotation=Quaternion.Slerp(launchPose[i],bones[i].localRotation,gather);
            jumpMask=0;
            for(int j=0;j<4;j++){
                bool rear=j>=2;
                float side=(j%2==0?-1:1);
                int k=(rear?34:25)+(j%2)*5;
                float tuck=rear?Ramp(0,.42f,fly)*(1-Ramp(.68f,1.24f,fly+.4f*land)):
                    Ramp(gatherEnd,pushEnd+.25f*airTime,t)*(1-Ramp(.57f,.98f,fly));
                float slide=rear?-.12f*Sin(2*PI*fly):(.13f-.19f*up*(1-Ramp(.17f,.49f,fly)))*Sin(PI*fly);
                var paw=Vector3.Lerp(pushFeet[j],landingFeet[j],fly);
                paw.y+=transform.position.y-Lerp(jumpStart.y,jumpEnd.y,fly);
                paw+=Vector3.up*Withers*tuck*(rear?.34f:.42f)+transform.forward*(slide*Unit);
                if(rear&&land>0)paw.y=landingFeet[j].y+Withers*.12f*(1-Ramp(0,.30f,land));
                if(!rear&&t<pushEnd)paw=Vector3.Lerp(pushFeet[j],paw,push);
                paw=Vector3.Lerp(launchFeet[j],paw,gather);
                if(gather<1)paw.y=Max(paw.y,pushFeet[j].y);
                if(rear&&fly>0&&land==0)paw.y+=Withers*.046f*Sin(PI*fly);
                var ankle=Pitch((-32*(crouch+shock)+(rear?-28:-46)*tuck));
                var goal=transform.InverseTransformPoint(paw)/scale-ankle*(Frame.p[k+3]-Frame.p[k+2]);
                var pole=new Vector3(side*.22f*(flight+shock+crouch),0,rear?1:-1);
                Solve(k,goal,pole);
                bones[k+2].rotation=transform.rotation*ankle;
                bones[k+3].rotation=transform.rotation*Pitch(23*tuck);
                if((t<=gatherEnd||rear&&t<pushEnd||t>=arrival&&(!rear||land>=.3f))&&
                    (Paw(j).position-(land>0?landingFeet[j]:pushFeet[j])).magnitude<PawRadius*.35f)jumpMask|=1<<j;
            }
            if(up>0)LookOverRiser(rise);
            SupportTail();
        }
    }
}
