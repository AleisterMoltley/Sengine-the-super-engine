using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75.Animals {
    public sealed partial class AnimalRig {
        public float RiseDuration{get;private set;}
        public float RiseProgress=>RiseDuration>0?Clamp01(riseTime/RiseDuration):0;
        readonly Quaternion[] landed=new Quaternion[AnimalFrame.Count],standing=new Quaternion[AnimalFrame.Count];
        readonly Quaternion[] tailMotion=new Quaternion[9];
        readonly Quaternion[] landedWorld=new Quaternion[AnimalFrame.Count];
        readonly Vector3[] landedFeet=new Vector3[4],landedBend=new Vector3[4];
        readonly Vector3[] wristTarget=new Vector3[4];
        readonly float[] stepHeight=new float[4];
        readonly Vector3[] standAt=new Vector3[4],braceAt=new Vector3[4];
        readonly Quaternion[] standRot=new Quaternion[4],braceRot=new Quaternion[4];
        Vector3 startHip,idleHip;
        float riseTime,rollSide,turnEnd,lowHip,lowChest;
        static float Ramp(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
        static Quaternion Pitch(float degrees)=>Quaternion.AngleAxis(degrees,Vector3.right);
        static Quaternion Roll(float degrees)=>Quaternion.AngleAxis(degrees,Vector3.forward);
        public AnimalRestPose DetectPose(){
            var chest=bones[3];var normal=Vector3.up;
            if(Surface(chest.position,out var surface))normal=surface.normal;
            float up=Vector3.Dot(chest.up*.67f+bones[0].up*.33f,normal);
            float flank=Vector3.Dot(chest.right,normal);
            return Abs(flank)>Abs(up)?(flank>0?AnimalRestPose.LeftSide:AnimalRestPose.RightSide):
                (up>=0?AnimalRestPose.Chest:AnimalRestPose.Back);
        }
        // Check real paw footprints and room for the shoulders and head before
        // dropping the physics constraints. Keep simulating if no stance is safe.
        bool StandingRoom(Vector3 center,Quaternion facing){
            var f=Frame;float h=Withers,size=Unit;
            for(int j=0;j<4;j++){
                var p=f.p[(j<2?28:37)+5*(j%2)];p.y=0;
                var home=center+facing*p*size;
                if(!Foothold(home,facing,out var hit)||hit.normal.y<Cos(Min(35,maxSlope)*Deg2Rad)||
                   Abs(hit.point.y-center.y)>stepFraction*h)return false;
                Vector3 test=hit.point+Vector3.up*(h*.82f);
                if(!Clearance(test,h*.23f))return false;
            }
            var head=center+facing*Vector3.forward*f.p[6].z*size;
            if(!Surface(head,out var floor))return false;
            return Clearance(floor.point+Vector3.up*(h*1.08f),.23f*size)&&
                   Clearance(center+Vector3.up*(h*.74f),.27f*size);
        }
        bool Clearance(Vector3 center,float radius){
            int count=Physics.OverlapSphereNonAlloc(center,radius,obstacles,terrain,QueryTriggerInteraction.Ignore);
            if(count==obstacles.Length)return false;
            for(int i=0;i<count;i++)if(!obstacles[i].transform.IsChildOf(transform))return false;
            return true;
        }
        static readonly float[] stanceAngles={0,16,-16,34,-34,59,-59,86,-86};
        bool FindStand(out Vector3 root,out Quaternion facing){
            root=Vector3.zero;facing=Quaternion.identity;
            var hip=bones[0].position;var chest=bones[3].position;
            var forward=Vector3.ProjectOnPlane(chest-hip,Vector3.up);
            if(forward.sqrMagnitude<.01f*Unit*Unit)forward=Vector3.ProjectOnPlane(bones[6].position-hip,Vector3.up);
            if(forward.sqrMagnitude<1e-8f)return false;
            var yaw=Quaternion.LookRotation(forward);
            if(!Surface(hip,out var back)||!Surface(chest,out var fore)||
               hip.y<back.point.y-.08f*Withers||chest.y<fore.point.y-.08f*Withers||
               hip.y-back.point.y>Withers*.84f||chest.y-fore.point.y>Withers*.84f)return false;
            var middle=(hip+chest)*.5f;
            for(int i=0;i<45;i++){
                float angle=stanceAngles[i/5];
                facing=yaw*Quaternion.AngleAxis(angle,Vector3.up);
                float stride=i%5==1?.105f:i%5==2?-.105f:0;
                float lateral=i%5==3?.115f:i%5==4?-.115f:0;
                Vector3 candidate=middle+facing*new Vector3(lateral,0,stride+.045f)*Unit;
                if(!Surface(candidate,out var pad)||pad.normal.y<.82f||pad.point.y>middle.y+.18f*Withers)continue;
                if(!StandingRoom(pad.point,facing))continue;
                root=pad.point;return true;
            }
            return false;
        }
        public bool TryGetUp(){
            if(!Falling||!Resting()||!FindStand(out var point,out var facing))return false;
            RiseFrom=DetectPose();
            rollSide=Vector3.Dot(bones[3].right,Vector3.up)>=0?1:-1;
            var hip=bones[0];var world=hip.position;var angle=hip.rotation;
            RemoveProxies();Falling=false;GettingUp=true;
            transform.SetPositionAndRotation(point,facing);
            hip.SetPositionAndRotation(world,angle);
            startHip=hip.localPosition;
            for(int i=0;i<landed.Length;i++){
                landed[i]=bones[i].localRotation;landedWorld[i]=bones[i].rotation;
            }
            for(int j=0;j<4;j++){
                landedFeet[j]=Paw(j).position;
                int k=(j<2?25:34)+5*(j%2);
                wristTarget[j]=bones[k+2].position;
                landedBend[j]=transform.InverseTransformDirection(bones[k+1].position-bones[k].position).normalized;
            }
            RestartGait();ResetPose();
            bool wasIK=terrainIK;float frameDt=sampleDt;terrainIK=true;
            Animate(0,0,0,0,0,0,0);
            terrainIK=wasIK;sampleDt=frameDt;
            // The stance sample has its own tail pose. Restore the live chain
            // before integrating the first frame from the actual landing.
            for(int i=14;i<23;i++)tailMotion[i-14]=landedWorld[i];
            idleHip=hip.localPosition;
            for(int i=0;i<standing.Length;i++)standing[i]=bones[i].localRotation;
            float span=Unit;
            for(int j=0;j<4;j++){
                var paw=Paw(j);
                braceAt[j]=standAt[j]=paw.position;
                braceRot[j]=standRot[j]=paw.rotation;

                var dir=transform.forward*(j>=2?.147f:Frame.cat?.215f:.265f)+
                    transform.right*((j%2==0?-1:1)*(j>=2?.062f:.04f));
                if(j>=2&&Surface(standAt[j]-transform.forward*(.23f*span),out var edge)&&
                   edge.point.y>standAt[j].y+.08f*span)dir+=transform.forward*.098f;
                if(Foothold(standAt[j]+dir*span,out var support)&&
                   Abs(support.point.y-standAt[j].y+PawRadius)<.15f*span){
                    braceAt[j]=support.point+support.normal*(PawRadius+.001f);
                    braceRot[j]=Quaternion.FromToRotation(Vector3.up,support.normal)*facing;
                }
            }
            // Plan each swing before the roll. A high tread needs clearance
            // before the paw centre crosses its edge, including diagonal steps.
            for(int j=0;j<4;j++){
                float lift=0;
                for(int n=1;n<32;n++){
                    float t=n/32f;
                    var waypoint=Vector3.Lerp(landedFeet[j],braceAt[j],t);
                    float floor=FloorAt(waypoint,PawRadius+.008f*span);
                    lift=Max(lift,(floor-waypoint.y)/Sin(PI*t));
                }
                stepHeight[j]=Min(.38f*span,lift*1.12f);
            }
            TerrainHeights(out lowHip,out lowChest);
            bool back=RiseFrom==AnimalRestPose.Back;
            float extra=RiseFrom==AnimalRestPose.Chest?0:back?.86f:.44f;
            float scale=Clamp(Sqrt(Withers/.54f),.82f,1.22f);
            RiseDuration=((Frame.cat?1.51f:1.91f)+extra)*scale;
            turnEnd=back?.44f:RiseFrom==AnimalRestPose.Chest?.23f:.35f;
            riseTime=0;
            StepRise(0);StartedRising?.Invoke(RiseFrom);
            return true;
        }
        void TerrainHeights(out float rear,out float front){
            float ground=transform.position.y;
            float PadY(int i){
                var point=bones[i].position;
                float y=Surface(point,out var hit)?hit.point.y:ground;
                // Allow for the width of the rump and rib cage over a riser.
                for(int j=-4;j<=2;j++){
                    var ahead=point+transform.forward*(Unit*.082f*j);
                    if(Surface(ahead,out var tread)&&tread.point.y-y<Withers*.56f)
                        y=Max(y,tread.point.y-Unit*.017f*Abs(j));
                }
                return (y-ground)/Unit;
            }
            float bulk=Max(0,Frame.a.build-1);
            rear=PadY(0)+Min(Frame.h*.51f,.345f+.03f*Frame.a.fluff+.135f*bulk);
            front=PadY(3)+Min(Frame.h*.59f,.371f+.05f*Frame.a.fluff+.1f*bulk);
            // A long underside may bridge the nosing between fore and rear.
            float high=PadY(2)+Frame.bodyR+.077f;
            float correction=Clamp(high-(rear+front)*.5f,0,.12f);
            rear+=correction;front+=correction;
        }
        void StepRise(float dt){
            riseTime=Min(RiseDuration,riseTime+dt*Clamp(riseSpeed,.5f,1.6f));
            float u=RiseProgress;
            var f=Frame;
            float unwind=Ramp(.04f,turnEnd,u);
            float a=Clamp01((u-turnEnd)/(1-turnEnd));
            float push=Ramp(.06f,.64f,a),drive=Ramp(Frame.cat?.18f:.27f,.91f,a);
            float brace=Sin(PI*Ramp(.08f,.81f,a));
            float finish=Ramp(.84f,1,a);
            float head=Ramp(0,turnEnd*.88f,u);
            ResetPose();
            var hip=bones[0];
            float height=Lerp(lowHip,idleHip.y/f.unit,drive);
            float chest=Lerp(lowChest,idleHip.y/f.unit+(f.p[3].y-f.p[0].y)-
                Sin(standing[0].eulerAngles.x*Deg2Rad)*(f.p[3].z-f.p[0].z),push);
            float tilt=Asin(Clamp((height-chest)/(f.p[3].z-f.p[0].z),-.64f,.64f))*Rad2Deg;
            float lean=Sin(PI*unwind);
            var position=idleHip+new Vector3(rollSide*.039f*brace,0,-.093f*(1-drive)+.079f*brace)*f.unit;
            position.y=height*f.unit;
            hip.localPosition=Vector3.Lerp(startHip,position,unwind)+Vector3.up*(lean*.026f*f.unit);
            float bank=DeltaAngle(0,standing[0].eulerAngles.z);
            hip.localRotation=Quaternion.Slerp(landed[0],Quaternion.Euler(tilt,0,bank*.55f),unwind);
            bones[1].localRotation=Pitch((f.cat?9:5)*brace)*Roll(-rollSide*lean*11);
            bones[2].localRotation=Pitch((f.cat?-14:-9)*brace)*Roll(-rollSide*lean*14);
            bones[3].localRotation=Pitch(-6*brace);
            bones[4].localRotation=Pitch(-tilt*.73f-3*(1-drive));
            bones[5].localRotation=Pitch(-7*(1-push))*Roll(-rollSide*lean*15);
            bones[6].localRotation=Pitch(9-tilt*.20f+6*brace)*Roll(-rollSide*lean*24);
            for(int i=1;i<AnimalFrame.Count;i++){
                var b=bones[i];
                float weight=i>=4&&i<=6?head:unwind;
                if(i>=14&&i<=23){
                    float t=(i-14)/9f;
                    weight=Ramp(.04f+t*.13f,turnEnd+.21f*t,u);
                    b.localRotation=Quaternion.Euler((i==14?20-tilt:1)*(1-drive),rollSide*(i==14?19:3)*(1-push),0);
                }
                b.localRotation=Quaternion.Slerp(landed[i],b.localRotation,weight);
            }
            for(int j=0;j<4;j++)Plant(j,u,a,dt);
            for(int i=0;i<AnimalFrame.Count;i++){
                var b=bones[i];b.localRotation=Quaternion.Slerp(b.localRotation,standing[i],finish);
            }
            hip.localPosition=Vector3.Lerp(hip.localPosition,idleHip,finish);
            SupportTail();
            float follow=Lerp(1-Exp(-dt*20),1,finish);
            for(int i=14;i<23;i++)tailMotion[i-14]=Quaternion.Slerp(tailMotion[i-14],bones[i].rotation,follow);
            for(int i=14;i<23;i++)bones[i].rotation=tailMotion[i-14];
            if(u>=1){
                GettingUp=false;Resume();GroundState=SupportState.Clear;
                StoodUp?.Invoke();
            }
        }
        // The knee or elbow can move on a circle around the root-to-wrist
        // line. Select the nearest outward bend above the tread on that circle.
        Vector3 SupportBend(int k,Vector3 center,Vector3 axis,Vector3 bend){
            var up=Vector3.ProjectOnPlane(Vector3.up,axis);
            float vertical=up.magnitude,radius=bend.magnitude;
            if(vertical<.001f||radius<.001f)return bend;
            var world=transform.TransformPoint((center+bend)*Frame.unit);
            float margin=Unit*(k<34?.065f:.084f)*Max(1,Frame.a.build);
            float delta=PadFloor(world,margin)-world.y;
            if(delta<=0)return bend;
            up/=vertical;
            float y=Min(radius,Vector3.Dot(bend,up)+delta/(vertical*Unit));
            var side=Vector3.Cross(axis,up);
            float sign=Sign(Vector3.Dot(side,bend));
            return up*y+side*(sign*Sqrt(Max(0,radius*radius-y*y)));
        }
        float PadFloor(Vector3 p,float margin){
            float height=FloorAt(p,margin);
            // Anticipate a step with the leading edge of the pad.
            var toe=transform.forward*PawRadius;
            for(int j=1;j<=3;j++){
                float amount=Unit*.051f*j;
                height=Max(height,Max(FloorAt(p+toe*j,margin),FloorAt(p-toe*j,margin))-amount);
            }
            return height;
        }
        float FloorAt(Vector3 p,float margin){
            p.y=Max(bones[0].position.y,bones[3].position.y)+Unit*.89f;
            return Probe(p,3*Unit,out var hit)?hit.point.y+margin:float.NegativeInfinity;
        }
        // Three rigid tail links drive ten skin joints. Bend the intermediate
        // segments above the next tread without stretching their rest lengths.
        void SupportTail(){
            float radius=Unit*(.046f*Frame.a.tailWidth*(1+.67f*Frame.a.fluff)+.008f);
            for(int i=14;i<23;i++){
                var origin=bones[i].position;
                Vector3 d=bones[i+1].position-origin;
                float length=d.magnitude;
                if(length<.00001f)continue;
                var dir=d/length;
                float slope=dir.y;
                for(int j=i+1;j<=Min(i+3,23);j++){
                    float y=FloorAt(bones[j].position,radius*Lerp(1,.51f,(j-14)/9f));
                    slope=Max(slope,(y-origin.y)/(length*(j-i)));
                }
                if(slope<=dir.y)continue;
                slope=Min(slope,.95f);
                var flat=Vector3.ProjectOnPlane(dir,Vector3.up).normalized;
                var aim=flat*Sqrt(1-slope*slope)+Vector3.up*slope;
                bones[i].rotation=Quaternion.FromToRotation(dir,aim)*bones[i].rotation;
            }
        }
        // Interpolate in world space while the trunk rolls. Local joint blending
        // alone would swing the lower paws in an arc through the supporting floor.
        void Plant(int j,float u,float a,float dt){
            var f=Frame;bool hind=j>=2;
            int k=(hind?34:25)+(j%2)*5;float side=j%2==0?-1:1;
            bool upper=side==rollSide;
            float start=hind?.17f:upper?.08f:.01f;
            float take=Ramp(start*turnEnd,turnEnd+(hind?.09f:upper?.04f:0),u);
            if(take<=0){bones[k].rotation=landedWorld[k];wristTarget[j]=bones[k+2].position;return;}
            // Touch down before the opposite paw leaves the tread.
            float step=hind?Ramp(upper?.70f:.49f,upper?.92f:.69f,a):
                Ramp(upper?.48f:.28f,upper?.68f:.47f,a);
            float lift=Sin(PI*step),arc=Sin(PI*take);
            Vector3 paw=Vector3.Lerp(landedFeet[j],Vector3.Lerp(braceAt[j],standAt[j],step),take);
            paw+=Vector3.up*(Unit*.093f*lift+arc*Max(stepHeight[j],Unit*(upper?.14f:.038f)));
            // Both ends of the second, short step were checked when planning
            // the stance. The toe must not snap up to a neighbouring tread.
            if(take<1)paw.y=Max(paw.y,FloorAt(paw,PawRadius));
            float flex=hind?Ramp(.17f,.86f,a):Ramp(.11f,.63f,a);
            var distal=Quaternion.Slerp(Pitch(hind?-57:-54),pasterns[j],flex);
            var ankle=Quaternion.Slerp(landedWorld[k+2],transform.rotation*distal,take);
            Vector3 wrist=paw-ankle*(f.p[k+3]-f.p[k+2])*Unit;
            wrist.y=Max(wrist.y,FloorAt(wrist,Unit*.057f));
            // Crossing a vertical face must not move a joint by one whole riser.
            float travel=Withers*3.25f*dt*Clamp(riseSpeed,.5f,1.6f);
            wrist=wristTarget[j]=Vector3.MoveTowards(wristTarget[j],wrist,travel);
            var pole=new Vector3(side*Lerp(hind?.49f:.36f,.045f,flex),hind?.08f:-.69f*(1-flex),hind?1:-1);
            Solve(k,transform.InverseTransformPoint(wrist)/f.unit,Vector3.Slerp(landedBend[j],pole,take),Ramp(.09f,.76f,take));
            // Match the solved directions first. Blending only twist preserves
            // the IK endpoint even when the landing and standing axes oppose.
            Quaternion Twist(int id){
                var axis=f.p[id+1]-f.p[id];
                var solved=bones[id].rotation;
                var from=landedWorld[id];
                var aligned=Quaternion.FromToRotation(from*axis,solved*axis)*from;
                return Quaternion.Slerp(aligned,solved,Ramp(0,.67f,take));
            }
            var mid=Twist(k+1);
            bones[k].rotation=Twist(k);
            bones[k+1].rotation=mid;
            bones[k+2].rotation=ankle;
            bones[k+3].rotation=Quaternion.Slerp(landedWorld[k+3],
                Quaternion.Slerp(braceRot[j],standRot[j],step)*Pitch(lift*12),take);
        }
    }
}
