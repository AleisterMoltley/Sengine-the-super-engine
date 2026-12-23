using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75.Animals {
    public sealed partial class AnimalRig {
        [Tooltip("Final skin and fur pass on uneven terrain. Disable for distant animals.")]
        public bool meshContacts=true;
        [Range(.1f,.85f)] public float stepFraction=.64f;
        [Range(5,48)] public float maxSlope=40;
        public enum SupportState { Clear, Edge, Step, Slope, Obstacle, Busy }
        public SupportState GroundState{get;private set;}
        public bool Grounded{get;private set;}
        public bool PawPlanted(int index)=>!Busy&&feet[index].planted;
        public Transform Paw(int index)=>bones[(index<2?28:37)+5*(index%2)];
        public float PawRadius=>Frame.paw*Unit;
        public float Withers=>Frame.h*Unit;
        float Unit=>Frame.unit*Abs(transform.lossyScale.y);
        struct Contact {
            public bool planted,valid;
            public Transform anchor;
            public Vector3 local,normal;
            public Vector3 At=>anchor.TransformPoint(local);
            public Vector3 Up=>anchor.TransformDirection(normal);
            public void Set(RaycastHit hit){
                anchor=hit.collider.transform;valid=true;
                local=anchor.InverseTransformPoint(hit.point);normal=anchor.InverseTransformDirection(hit.normal);
            }
        }
        readonly Contact[] feet=new Contact[4];
        readonly RaycastHit[] supports=new RaycastHit[16];
        readonly Collider[] obstacles=new Collider[16];
        Transform ride;
        Vector3 rideLocal,previous;
        Quaternion previousRotation;
        float rearY,frontY,bank,drop,sampleDt;
        PawGroundPass pass;
        public void ResetTerrain(){
            if(pass)pass.Release();
            ReleaseGround();
        }
        public void ReleaseGround(){
            synchronized=false;ride=null;bias=drop=0;Grounded=false;
            for(int i=0;i<4;i++)feet[i]=default;
        }
        void OnDisable(){CancelFall();ResetTerrain();}
        internal bool Probe(Vector3 origin,float distance,out RaycastHit best){
            int n=Physics.RaycastNonAlloc(origin,Vector3.down,supports,distance,terrain,QueryTriggerInteraction.Ignore);
            best=default;float min=float.PositiveInfinity;
            for(int i=0;i<n;i++){
                var h=supports[i];
                if(h.distance>=min||h.normal.y<.6f||h.collider.transform.IsChildOf(transform))continue;
                best=h;min=h.distance;
            }
            return min<float.PositiveInfinity;
        }
        bool Surface(Vector3 p,out RaycastHit hit){
            float range=Max(Withers*.98f,Unit*.86f);
            return Probe(p+Vector3.up*range,2*range,out hit);
        }
        bool Blocked(Vector3 p){
            float h=Withers;
            int n=Physics.OverlapSphereNonAlloc(p+Vector3.up*h*.84f,h*.19f,obstacles,terrain,QueryTriggerInteraction.Ignore);
            if(n>=obstacles.Length)return true;
            for(int i=0;i<n;i++)if(!obstacles[i].transform.IsChildOf(transform))return true;
            return false;
        }
        // Optional Y-up root driver. Motion is supplied in world metres, never in normalized rig units.
        public SupportState AdvanceOnGround(Vector3 delta,float dt){
            if(Busy)return SupportState.Busy;
            float h=Withers;
            Vector3 start=transform.position;
            if(ride&&!ride.gameObject.activeInHierarchy)ride=null;
            if(ride){
                Vector3 carry=ride.TransformPoint(rideLocal)-previous;
                start+=carry;
                rearY+=carry.y;frontY+=carry.y;
                var forward=Vector3.ProjectOnPlane(ride.rotation*Quaternion.Inverse(previousRotation)*transform.forward,Vector3.up);
                if(forward.sqrMagnitude>.001f)transform.rotation=Quaternion.LookRotation(forward);
            }
            delta.y=0;
            int n=Max(1,CeilToInt(delta.magnitude/(.117f*h)));
            GroundState=SupportState.Clear;
            Vector3 at=start;
            float y=ride?ride.TransformPoint(rideLocal).y:start.y;
            for(int i=1;i<=n;i++){
                var next=start+delta*(i/(float)n);next.y=y;
                if(!Surface(next,out var floor)){GroundState=SupportState.Edge;break;}
                if(Abs(floor.point.y-y)>stepFraction*h){GroundState=SupportState.Step;break;}
                if(floor.normal.y<Cos(maxSlope*Deg2Rad)){GroundState=SupportState.Slope;break;}
                if(delta.sqrMagnitude>1e-10f){
                    var toe=floor.point+delta.normalized*(Frame.front+.11f)*Unit;
                    if(!Surface(toe,out var ahead)||ahead.point.y<floor.point.y-h*stepFraction){GroundState=SupportState.Edge;break;}
                    if(ahead.point.y>floor.point.y+h*stepFraction){GroundState=SupportState.Step;break;}
                }
                if(Blocked(floor.point)){GroundState=SupportState.Obstacle;break;}
                at=floor.point;y=at.y;
                ride=floor.collider.transform;rideLocal=ride.InverseTransformPoint(at);
            }
            if(ride){previous=ride.TransformPoint(rideLocal);previousRotation=ride.rotation;}
            at.y=dt<=0?y:Lerp(start.y,y,1-Exp(-20*dt));
            transform.position=at;
            return GroundState;
        }
        float AverageHeight(Vector3 p,float fallback){
            float sum=0;int count=0;
            for(int j=-3;j<=3;j++){
                if(!Surface(p+transform.forward*(Unit*.076f*j),out var h))continue;
                if(Abs(h.point.y-fallback)>Withers*.89f)continue;
                sum+=h.point.y;count++;
            }
            return count==0?fallback:sum/count;
        }
        bool PrepareSupport(float dt){
            sampleDt=dt;
            if(!terrainIK){if(Grounded)ReleaseGround();return false;}
            if(meshContacts&&!pass){
                pass=GetComponent<PawGroundPass>();
                if(!pass)pass=gameObject.AddComponent<PawGroundPass>();
                pass.Bind(this);
            }
            Vector3 root=transform.position;
            if(!Surface(root,out var pad)||Abs(root.y-pad.point.y)>Withers*.85f){
                ReleaseGround();return false;
            }
            float size=Unit;
            var f=Frame;var forward=transform.forward*(f.front*size);var lateral=transform.right*(.124f*size);
            float a=AverageHeight(root+forward,pad.point.y),b=AverageHeight(root-forward,pad.point.y);
            float cross=AverageHeight(root+lateral,pad.point.y)-AverageHeight(root-lateral,pad.point.y);
            float blend=Grounded&&dt>0?1-Exp(-dt*25):1;
            frontY=Lerp(frontY,a,blend);rearY=Lerp(rearY,b,blend);
            bank=Lerp(bank,Clamp(Atan2(cross,.248f*size)*Rad2Deg,-21,21),blend);
            float pitch=Clamp(-Atan2(frontY-rearY,2*f.front*size)*Rad2Deg,-37,37);
            var tilt=Quaternion.Euler(pitch,0,bank*.65f);
            bones[0].localPosition+=Vector3.up*((rearY-root.y)/Abs(transform.lossyScale.y));
            bones[0].localRotation=tilt*bones[0].localRotation;
            // Keep the gaze stable as the spine follows the slope between fore and hind paws.
            bones[4].localRotation=Quaternion.Slerp(Quaternion.identity,Quaternion.Inverse(tilt),.51f)*bones[4].localRotation;
            Grounded=true;return true;
        }
        bool SameTread(RaycastHit pad,Vector3 p){
            return Surface(p,out var h)&&Vector3.Dot(h.normal,pad.normal)>.84f&&
                   Abs(Vector3.Dot(h.point-pad.point,pad.normal))<PawRadius*.42f;
        }
        bool Foothold(Vector3 p,out RaycastHit best){
            var foot=transform.forward*PawRadius;var edge=transform.right*PawRadius;
            best=default;
            for(int i=0;i<=12;i++){
                Vector3 c=p+foot*((i%2==1?-1:1)*((i+1)/2)*.41f);
                if(!Surface(c,out var h)||h.normal.y<Cos(maxSlope*Deg2Rad))continue;
                if(i==0)best=h;
                if(!SameTread(h,c+foot*2.19f)||!SameTread(h,c-foot*1.04f)||
                   !SameTread(h,c+foot*.6f+edge)||!SameTread(h,c+foot*.6f-edge))continue;
                best=h;return true;
            }
            return best.collider;
        }
        readonly float[] phases=new float[4];
        float previousCycle;
        bool synchronized;
        // A gait blend can move a phase offset backwards over a touchdown. Keep
        // the stance clock monotone and reconcile the offset during the swing.
        float PawPhase(int j,float u,float desired,float support,float dt){
            float next=desired;
            float advance=Repeat(u-previousCycle,1);
            if(synchronized&&dt>0&&advance>0&&advance<.4f){
                next=phases[j]+advance;
                float error=Repeat(desired-next+.5f,1)-.5f;
                if(phases[j]>=support)next+=Clamp(error,-advance*.40f,advance*.64f);
            }
            phases[j]=Repeat(next,1);
            if(j==3){previousCycle=u;synchronized=true;}
            return phases[j];
        }
        void PlacePaw(int j,float raised,float phase,float swing,float reach,float support,float m,float dt,
                      ref Vector3 goal,ref Vector3 normal){
            ref var step=ref feet[j];
            float size=Unit;
            var dir=transform.forward;
            var home=transform.TransformPoint(Frame.p[(j<2?28:37)+(j%2)*5]*Frame.unit);
            home.y=transform.position.y;
            float stride=2*reach/support;
            bool planted=swing<=0||m<.04f;
            Vector3 predicted=home+dir*((reach-phase*stride)*size);
            if(!step.anchor||!step.anchor.gameObject.activeInHierarchy||
               Vector3.ProjectOnPlane(step.At-predicted,Vector3.up).sqrMagnitude>size*size*.32f*.32f||dt<=0)
                step=default;
            if(!step.valid||planted&&!step.planted){
                if(!Foothold(predicted,out var hit)){step=default;return;}
                step.Set(hit);
            }
            step.planted=planted;
            var at=step.At;
            normal=step.Up;
            if(!planted){
                Vector3 ahead=predicted+dir*(stride*size);
                if(!Foothold(ahead,out var next)){step=default;return;}
                float t=Ease((swing-.12f)/.77f);
                Vector3 end=next.point,path=Vector3.Lerp(at,end,t);
                float rise=end.y-at.y;
                float arc=Sin(PI*swing);
                float lift=raised*size;
                path.y=Lerp(at.y,end.y,Ease(rise>0?swing/.60f:(swing-.40f)/.60f))+
                    Max(lift,arc*(PawRadius*.88f+Abs(rise)*.28f));
                at=path;normal=Vector3.Slerp(normal,next.normal,t);
            }
            Vector3 contact=at+normal*(PawRadius+Min(.0015f,.003f*size));
            if(!planted){
                var rot=Quaternion.FromToRotation(Vector3.up,normal)*transform.rotation*Quaternion.Euler(swings[j]*11,0,0);
                for(int i=-1;i<=2;i++){
                    var test=contact+rot*new Vector3(0,-1,i)*PawRadius;
                    if(Surface(test,out var hit))contact.y+=Max(0,hit.point.y-test.y);
                }
            }
            goal=transform.InverseTransformPoint(contact)/Frame.unit;
        }
        readonly Quaternion[] pasterns=new Quaternion[4];
        float Shortening(int j,int k,bool grounded){
            var p=Frame.p;
            Vector3 top=transform.InverseTransformPoint(bones[k].position)/Frame.unit;
            float reach=(p[k+1]-p[k]).magnitude+(p[k+2]-p[k+1]).magnitude-.001f;
            Vector3 end=p[k+3]-p[k+2];
            Vector3 rest=targets[j]-top;
            var q=Quaternion.identity;
            if(grounded&&(rest-end).sqrMagnitude>reach*reach){
                q=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(end,rest),39);
            }
            pasterns[j]=q;
            Vector3 d=q*end-rest;
            float required=d.y-Sqrt(Max(0,reach*reach-d.x*d.x-d.z*d.z));
            return Max(0,required)*(grounded?1-swings[j]:1);
        }
        float bias;
        void Balance(float dt){
            float fore=Max(Shortening(0,25,true),Shortening(1,30,true));
            float hind=Max(Shortening(2,34,true),Shortening(3,39,true));
            float slope=Clamp(Atan2(fore-hind,Frame.front*2)*Rad2Deg,-24,24);
            bias=dt>0?MoveTowards(bias,slope,dt*164):slope;
            bones[0].localPosition+=Vector3.up*(Min(0,bias)*Deg2Rad*Frame.front*2*Frame.unit);
            bones[0].localRotation=Quaternion.AngleAxis(bias,Vector3.right)*bones[0].localRotation;
            bones[4].localRotation=Quaternion.AngleAxis(-.42f*bias,Vector3.right)*bones[4].localRotation;
        }
        float Settle(float down,float dt){
            drop=dt>0?Max(down,drop-1.42f*dt):down;return drop;
        }
        // Manual drivers call after facial animation and coat dynamics.
        public void FinishPose(){if(pass)pass.Finish(sampleDt);}
    }
}
