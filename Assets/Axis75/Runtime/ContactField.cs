using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75 {
    internal sealed class ContactField {
        internal delegate bool Probe(Vector3 origin,float distance,out RaycastHit best);
        readonly Probe probe;
        public readonly ContactOffsets.Correction Adjust,AdjustPaw;
        public ContactField(Probe query){probe=query;Adjust=ClosestSurface;AdjustPaw=NearestTread;}
        public void Start(float top,float range,float cell,float margin){
            if(cells==null)cells=new Sample[(Mask+1)*(Mask+1)];
            stamp++;high=top;inv=1/cell;depth=range;skinGap=margin;
        }
        // A sparse sample lattice amortizes queries across nearby vertices. At height
        // discontinuities use the actual vertex ray instead of smoothing across the edge.
        struct Sample { public int stamp,x,z;public float y; }
        Sample[] cells;
        int stamp;
        float high,depth,inv,skinGap;
        const int Mask=127;
        float Height(float x,float z){
            return probe(new Vector3(x,high,z),depth,out var ground)?ground.point.y:high-depth;
        }
        float Node(int x,int z){
            ref Sample a=ref cells[(x&Mask)+((z&Mask)<<7)];
            if(a.stamp!=stamp||x!=a.x||z!=a.z){
                a.x=x;a.z=z;a.stamp=stamp;a.y=Height(x/inv,z/inv);
            }
            return a.y;
        }
        static readonly Vector3[] directions={Vector3.forward,Vector3.back,Vector3.left,Vector3.right};

        // A vertex that just crossed a vertical riser can leave it sideways. Choose
        // the nearer safe surface rather than projecting every contact to the tread.
        public Vector3 ClosestSurface(Vector3 p,float distance){
            if(distance<.009f)return Vector3.up*distance;
            Vector3 best=Vector3.up*distance;
            foreach(var dir in directions){
                float hi=best.magnitude;
                Vector3 end=p+dir*hi;
                if(Height(end.x,end.z)+skinGap>p.y)continue;
                float lo=0;
                for(int i=0;i<6;i++){
                    float mid=.5f*(lo+hi);var q=p+dir*mid;
                    if(Height(q.x,q.z)+skinGap>p.y)lo=mid;else hi=mid;
                }
                best=dir*hi;
            }
            return best;
        }
        // A toe or strand may intersect both faces at the foot of a riser.
        // Leave the vertical face and retain only the necessary lower-tread lift.
        // The airborne/biped contact path keeps its existing projection.
        public Vector3 NearestTread(Vector3 p,float distance){
            Vector3 best=Vector3.up*distance;
            if(distance<.006f)return best;
            foreach(var dir in directions){
                float hi=best.magnitude;
                var end=p+dir*hi;
                float floor=Height(end.x,end.z);
                if(floor<=high-depth||p.y+distance-skinGap-floor<hi*1.03f)continue;
                float target=Max(p.y,floor+skinGap+.0001f);
                float lo=0;
                for(int i=0;i<7;i++){
                    float mid=.5f*(lo+hi);var q=p+dir*mid;
                    if(Height(q.x,q.z)+skinGap>target)lo=mid;else hi=mid;
                }
                var delta=dir*hi+Vector3.up*(target-p.y);
                if(delta.sqrMagnitude<best.sqrMagnitude)best=delta;
            }
            return best;
        }
        public float Gap(Vector3 p){
            if(p.y>high+skinGap)return 1;
            float x=p.x*inv,z=p.z*inv;
            int i=FloorToInt(x),j=FloorToInt(z);
            float a=Node(i,j),b=Node(i+1,j),c=Node(i,j+1),d=Node(i+1,j+1);
            float hi=Max(Max(a,b),Max(c,d)),lo=Min(Min(a,b),Min(c,d));
            if(p.y-hi>.055f)return 1;
            float y=Lerp(Lerp(a,b,x-i),Lerp(c,d,x-i),z-j);
            if(hi-lo>Min(.051f,1.05f/inv)||(p.y-y<.009f&&hi-lo>.00001f))y=Height(p.x,p.z);
            return p.y-y-skinGap;
        }
    }
}
