using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75.Gameplay {
    public sealed partial class AxisImpactRig {
        [Header("Terrain")]
        [Tooltip("Use after an AxisRig procedural sample. Leave the legacy AxisRig ground IK off.")]
        public bool terrainContacts;
        [Range(.05f,.36f)] public float maxStep=.215f;
        [Range(5,48)] public float maxSlope=38;
        [Tooltip("Cycles per second. Zero follows AxisRig.Frequency.")]
        [Range(0,3)] public float strideRate;
        public bool LeftPlanted=>feet[0].locked;
        public bool RightPlanted=>feet[1].locked;
        public enum MoveResult { Clear, Busy, Edge, Step, Slope, Obstacle }
        public MoveResult GroundState{get;private set;}
        float Unit=>Abs(transform.lossyScale.y);
        struct Foot {
            public bool locked,valid,swinging;
            public Transform anchor;
            public Vector3 local,normal,goal;
            public Quaternion rotation;
            public Vector3 Point=>anchor.TransformPoint(local);
            public Vector3 Up=>anchor.TransformDirection(normal);
            public void Set(RaycastHit hit){
                anchor=hit.collider.transform;
                local=anchor.InverseTransformPoint(hit.point);
                normal=anchor.InverseTransformDirection(hit.normal);
            }
        }
        readonly Foot[] feet=new Foot[2];
        Transform support;
        Vector3 onSupport,priorPoint;
        Quaternion supportRotation;
        float hipDrop;
        public void ReleaseGround(){
            support=null;feet[0]=feet[1]=default;hipDrop=0;
        }
        internal bool Probe(Vector3 from,float distance,out RaycastHit best){
            int n=Physics.RaycastNonAlloc(from,Vector3.down,surfaces,distance,environment,QueryTriggerInteraction.Ignore);
            best=default;float min=float.PositiveInfinity;
            for(int i=0;i<n;i++){
                var h=surfaces[i];
                if(h.distance>=min||h.normal.y<.64f)continue;
                var c=h.collider;
                if(c.transform.IsChildOf(transform)||c.GetComponentInParent<AxisImpactRig>())continue;
                best=h;min=h.distance;
            }
            return min<float.PositiveInfinity;
        }
        bool Pad(Vector3 p,out RaycastHit floor)=>Probe(p+Vector3.up*(.57f*Unit),1.2f*Unit,out floor);
        bool Level(RaycastHit foot,Vector3 p,float size){
            return Pad(p,out var h)&&Vector3.Dot(h.normal,foot.normal)>.90f&&
                   Abs(Vector3.Dot(h.point-foot.point,foot.normal))<.035f*size;
        }
        // Prefer a whole tread. Search outwards in order of increasing displacement.
        bool Sole(Vector3 p,Quaternion heading,float size,out RaycastHit found,bool partial){
            Vector3 z=heading*Vector3.forward*size,x=heading*Vector3.right*.052f*size;
            found=default;
            for(int i=0;i<=16;i++){
                float shift=(i%2==1?-1:1)*((i+1)/2)*.021f;
                Vector3 c=p+z*shift;
                if(!Pad(c,out var h)||h.normal.y<Cos(maxSlope*Deg2Rad))continue;
                if(i==0)found=h;
                if(!Level(h,c-z*.085f,size)||!Level(h,c+z*.239f,size)||
                   !Level(h,c+z*.105f+x,size)||!Level(h,c+z*.105f-x,size))continue;
                found=h;return true;
            }
            return partial&&found.collider;
        }
        // Optional ground-bound root driver. Supply horizontal world displacement once per tick.
        // Subdivision prevents a single long tick from skipping the entire landing check.
        public MoveResult AdvanceOnGround(Vector3 delta,float dt){
            if(!Ready)Build();
            if(Busy||Rig.PoseInAir)return GroundState=MoveResult.Busy;
            float size=Unit;
            var start=transform.position;
            if(support&&support.gameObject.activeInHierarchy){
                start+=support.TransformPoint(onSupport)-priorPoint;
                Vector3 f=support.rotation*Quaternion.Inverse(supportRotation)*transform.forward;
                f.y=0;
                if(f.sqrMagnitude>.001f)transform.rotation=Quaternion.LookRotation(f);
            }
            delta.y=0;
            int n=Max(1,CeilToInt(delta.magnitude/(.07f*size)));
            GroundState=MoveResult.Clear;
            Vector3 current=start;
            float y=start.y;
            if(support&&!support.gameObject.activeInHierarchy)support=null;
            if(support)y=support.TransformPoint(onSupport).y;
            for(int i=1;i<=n;i++){
                var p=start+delta*(i/(float)n);p.y=y;
                if(!Pad(p,out var h)){GroundState=MoveResult.Edge;break;}
                if(Abs(h.point.y-y)>maxStep*size){GroundState=MoveResult.Step;break;}
                if(h.normal.y<Cos(maxSlope*Deg2Rad)){GroundState=MoveResult.Slope;break;}
                if(delta.sqrMagnitude>.000001f){
                    var ahead=h.point+delta.normalized*.24f*size;
                    if(!Pad(ahead,out var edge)||edge.point.y<h.point.y-size*maxStep){GroundState=MoveResult.Edge;break;}
                    if(edge.point.y>h.point.y+size*maxStep){GroundState=MoveResult.Step;break;}
                }
                if(!SpaceToStand(h.point,size)){GroundState=MoveResult.Obstacle;break;}
                current=h.point;y=current.y;
                support=h.collider.transform;onSupport=support.InverseTransformPoint(current);
            }
            if(support){priorPoint=support.TransformPoint(onSupport);supportRotation=support.rotation;}
            // Spread a riser over the transfer of weight instead of moving the whole
            // pelvis up by a tread height in a single tick. Keep the actual support for carry.
            if(delta.sqrMagnitude>.000001f&&GroundState==MoveResult.Clear){
                Vector3 f=delta.normalized*(.048f*size);
                float sum=0;
                for(int i=-4;i<=4;i++){
                    if(Pad(current+f*i,out var near)&&Abs(near.point.y-current.y)<=size*maxStep)
                        sum+=near.point.y-current.y;
                }
                y+=sum/9;
            }
            current.y=dt<=0?y:Lerp(start.y,y,1-Exp(-34*dt));
            transform.position=current;
            return GroundState;
        }
        void FitStride(float dt){
            float size=Unit;
            var root=transform.position;
            if(Rig.PoseInAir||!Pad(root,out var under)||Abs(under.point.y-root.y)>.36f*size){
                ReleaseGround();return;
            }
            float v=Rig.PoseSpeed;
            float rate=strideRate>0?strideRate:AxisRig.Frequency(v);
            float run=S(AxisRig.WalkSpeed,AxisRig.RunSpeed,v),stance=Lerp(.60f,.33f,run);
            float span=v/rate,reach=.5f*span*stance;
            // Recompute reach using the world-space contacts instead of the flat preview floor.
            joints[0].position+=Vector3.up*(Rig.PoseReachDrop*size);
            float lower=0;
            for(int side=0;side<2;side++){
                int s=side*2-1,id=34+side*34;
                ref var foot=ref feet[side];
                float cycle=Repeat(Rig.PoseCycle+.5f*side,1);
                float swing=v<.08f?0:Clamp01((cycle-stance)/(1-stance));
                var lateral=transform.right*(s*(.101f+.055f*Rig.PoseCrouch)*size);
                var f=transform.forward;
                var heading=transform.rotation*Y(s*5);
                var p=root+lateral+f*(v<.08f?0:reach-cycle*span);
                bool touching=swing<=0;
                if(foot.anchor&&!foot.anchor.gameObject.activeInHierarchy)foot.anchor=null;
                if(!foot.anchor||
                   (foot.Point-p).sqrMagnitude>size*size*.48f*.48f||dt<=0)foot.locked=false;
                if(!foot.locked&&(touching||!foot.swinging||!foot.anchor||dt<=0)){
                    if(Sole(p,heading,size,out var first,true))foot.Set(first);
                    else foot.anchor=null;
                }
                foot.swinging=!touching;
                if(!foot.anchor){foot.valid=false;foot.locked=false;continue;}
                var at=foot.Point;var normal=foot.Up;
                foot.locked=touching;
                float arc=Sin(PI*swing);
                float pitch=0;
                var landing=at;
                if(!touching){
                    var next=root+lateral+f*(reach+(1-cycle)*span);
                    if(!Sole(next,heading,size,out var last,true)){foot.valid=false;continue;}
                    var end=last.point;
                    landing=end+last.normal*(.094f*size);
                    float a=S(.11f,.91f,swing);
                    var path=Mix(at,end,a);
                    bool uphill=end.y>at.y;
                    path.y=Lerp(at.y,end.y,uphill?S(0,.72f,swing):S(.26f,1,swing));
                    path.y+=arc*(.137f+.114f*run)*size;
                    pitch=arc*(19+22*run)*Cos(PI*swing);
                    normal=Vector3.Slerp(normal,last.normal,a);
                    at=path;
                }
                foot.valid=true;
                // Keep the forefoot fixed while the heel rises before toe-off.
                var baseRotation=Quaternion.FromToRotation(Vector3.up,normal)*heading;
                float roll=S(.59f,1,cycle/stance)*(1-S(0,.29f,swing))*S(.1f,1,v)*Lerp(23,30,run);
                var pivot=V(0,-.091f,.138f)*size;
                foot.rotation=baseRotation*X(pitch+roll);
                foot.goal=at+normal*(.094f*size)+baseRotation*(pivot-X(roll)*pivot);
                Rig.Joint(id+5).localRotation=X(-roll*.77f-arc*7);
                // Sweep heel, ball and toe through the swing to clear intermediate stair nosings.
                if(!touching){
                    for(int j=0;j<3;j++){
                        var test=foot.goal+foot.rotation*V(0,-.093f,-.076f+.154f*j)*size;
                        if(Pad(test,out var step))foot.goal.y+=Clamp(step.point.y-test.y,0,maxStep*size);
                    }
                }
                var hip=Rig.Joint(id);var knee=Rig.Joint(id+2);var ankle=Rig.Joint(id+4);
                float reachMax=Vector3.Distance(hip.position,knee.position)+Vector3.Distance(knee.position,ankle.position)-.004f*size;
                // An unloaded leg can extend toward its target. Anticipate contact using
                // the future hip position so a downhill step does not jerk the pelvis down.
                Vector3 d=touching?hip.position-foot.goal:hip.position+f*((1-cycle)*span)-landing;
                float need=d.y-Sqrt(Max(.01f,reachMax*reachMax-d.x*d.x-d.z*d.z));
                lower=Max(lower,need*(touching?1:S(.16f,.97f,swing)));
            }
            hipDrop=Min(.255f*size,Max(lower,hipDrop-.79f*dt*size));
            joints[0].position-=Vector3.up*hipDrop;
            for(int side=0;side<2;side++){
                if(!feet[side].valid)continue;
                int leg=34+34*side;
                var ankle=Rig.Joint(leg+4);
                AxisRig.Solve(Rig.Joint(leg),Rig.Joint(leg+2),ankle,feet[side].goal,
                    transform.forward+transform.right*((2*side-1)*(.09f+.29f*Rig.PoseCrouch)));
                ankle.rotation=feet[side].rotation;
            }
        }
    }
}
