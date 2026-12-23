using UnityEngine;
using static UnityEngine.Mathf;
namespace Sengine.Wildlife {
 public partial class WildActor {
    readonly int[] flex=new int[4];
    readonly Transform[] muscles=new Transform[4],vanes=new Transform[68],fan=new Transform[13];
    int lids,breathShape,coat;
    void InitDetail(){
        int Shape(string name)=>skin.sharedMesh.GetBlendShapeIndex(name);
        lids=Shape("Lids");breathShape=Shape("Inhale");coat=Shape("Short coat");
        for(int i=0;i<2;i++){
            string side=i==0?"L":"R";
            for(int j=0;j<2;j++)flex[2*i+j]=Shape("Flex"+side+j);
            map.TryGetValue((species<6?"Elbow":"Knee")+side,out muscles[2*i]);
            map.TryGetValue((species<3?"Stifle":species<6?"Knee":"Humerus")+side,out muscles[2*i+1]);
            for(int j=0;j<34;j++)map.TryGetValue("Feather"+side+j,out vanes[i*34+j]);
        }
        for(int j=0;j<13;j++)map.TryGetValue("Fan"+j,out fan[j]);
    }
    void ShapeWeight(int index,float value){
        if(index>=0)skin.SetBlendShapeWeight(index,100*Clamp01(value));
    }
    void Deform(float t,float breath){
        float close=Max(blink,1-Abs(Repeat(clock,3.55f+species*.091f)-1.17f)*10);
        ShapeWeight(lids,close);
        ShapeWeight(breathShape,.5f+.5f*breath);
        SecondaryMotion(t,Clamp01(close));
        for(int i=0;i<4;i++)ShapeWeight(flex[i],Activation(i,t));
        if(species<6||species>8)return;
        for(int j=0;j<13;j++){
            float spread=(j-6)/6f;
            fan[j].localRotation=Quaternion.Euler((Flying?8:2)*Sin(t-.84f+spread*.21f),spread*(Flying?9+4*Cos(t):1.6f),0);
        }
        for(int i=0;i<68&&species!=8;i++){
            float f=(i%34)/33f,side=i<34?-1:1;
            float wave=t-.32f-1.42f*f;
            float sweep=Flying?f*f*(6+5*Cos(wave)+bendTip*3+wind*1.1f*Sin(clock*13+i*.36f)):f*3;
            vanes[i].localRotation=Quaternion.Euler(Flying?(3+8*f)*Sin(wave):.6f*Sin(clock+f),side*sweep,side*(Flying?f*7*Cos(wave):0));
        }
    }
    readonly bool[] fixedPad=new bool[4];
    readonly Vector3[] anchor=new Vector3[4];
    readonly float[] sole=new float[4];
    float tilt;
    void InitSoles(){
        var v=skin.sharedMesh.vertices;
        for(int j=0;j<pads.Count;j++){
            float y=float.PositiveInfinity;
            foreach(var p in v){
                var d=p-pads[j];
                if(Abs(d.x)<size*.066f&&Abs(d.z)<size*.108f)y=Min(y,p.y);
            }
            sole[j]=float.IsInfinity(y)?floorOffset:-y;
        }
    }
    float Runway(Vector3 p,float y){
        float sum=y,weight=1;
        for(int i=-4;i<=4;i++){
            if(i==0)continue;
            if(Ground(p+transform.forward*(i*.054f*H),out var hit)&&Abs(hit.point.y-y)<.2f*H){
                float w=1-.12f*Abs(i);sum+=hit.point.y*w;weight+=w;
            }
        }
        return sum/weight;
    }
    void Slope(){
        if(chains.Count!=4||Jumping)return;
        float z0=pads[0].z,z1=pads[1].z;
        var p=transform.position;var f=transform.forward*transform.lossyScale.y;
        if(Ground(p+f*z0,out var a)&&Ground(p+f*z1,out var b)){
            float front=Runway(a.point,a.point.y),rear=Runway(b.point,b.point.y);
            float target=Clamp(-Atan2(front-rear,(z0-z1)*transform.lossyScale.y)*Rad2Deg,-23,23);
            tilt=MoveTowards(tilt,target,stepDt*64);
            var root=joints[0];
            var midpoint=(a.point+b.point)*.5f;
            midpoint.y=(front+rear)*.5f;
            var q=Quaternion.AngleAxis(tilt,transform.right);
            float dz=Vector3.Dot(root.position-midpoint,transform.forward);
            root.position+=Vector3.up*Clamp(midpoint.y-p.y-Sin(tilt*Deg2Rad)*dz,-.14f*H,.14f*H);
            root.rotation=q*root.rotation;
        }
    }
    float stepDt;
    void Plant(int j,ref Vector3 goal,ref Vector3 normal,float f,float k,float swing,float active){
        bool stance=move&&active>0&&f<Duty;
        if(stance&&fixedPad[j]&&(goal-anchor[j]).sqrMagnitude<H*H*.12f){
            goal.x=anchor[j].x;goal.z=anchor[j].z;
        }
        if(stance)Tread(j,ref goal,k,f,true);
        if(Ground(goal,out var hit)&&hit.normal.y>.65f&&Abs(hit.point.y-transform.position.y)<H*.52f){
            normal=hit.normal;
            float ground=hit.point.y;
            float length=H*(species==1?.047f:species>=6?.078f:.041f);
            for(int n=-1;n<=1;n+=2){
                if(Ground(goal+transform.forward*(length*n),out var edge)&&edge.normal.y>.65f){
                    float diff=edge.point.y-ground;
                    if(diff>.028f*H&&diff<.19f*H)ground=edge.point.y;
                }
            }
            goal.y=ground+(pads[j].y+sole[j])*transform.lossyScale.y;
            if(stance)anchor[j]=goal;
            if(k>0){
                float ahead=H*Span*.25f*(1-k);
                if(Ground(goal+transform.forward*ahead,out var next))
                    goal.y+=Clamp(next.point.y-ground,0,.18f*H)*swing;
            }
        }else stance=false;
        if(!stance)Tread(j,ref goal,k,f,false);
        fixedPad[j]=stance;
        goal.y+=H*swing*swing*active*(gait==Pace.Walk?.071f:.128f);
    }
 }
}
