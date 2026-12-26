using UnityEngine;
using static UnityEngine.Mathf;
namespace Sengine.Wildlife {
 public partial class WildActor {
    public enum Behaviour { Normal, Ascend, Descend, Traverse, Glide, BeakClimb, Dive, Pursuit, Escape, Breach, Porpoise, Graze, Slide, Spyhop, Launch }
    public Behaviour behaviour {get;private set;}
    public float ActionTime {get;private set;}
    Vector3 origin;
    Quaternion heading;
    bool savedFree;
    float savedBank;
    public float TrunkRadius=>H*(species==7?.28f:.366f);
    public float ReachHeight=>H*1.41f;
    public float BodyLength=>skin.sharedMesh.bounds.size.z*transform.lossyScale.z;
    public bool CanPlay(Behaviour mode)=>mode switch{
        Behaviour.Graze=>species==1,Behaviour.Slide=>species==8,Behaviour.Spyhop=>species==11,Behaviour.Launch=>species==6||species==7,
        Behaviour.Normal=>true, Behaviour.Ascend or Behaviour.Descend=>species==2,
        Behaviour.Traverse=>species==5,Behaviour.Glide=>species==6||species==7,
        Behaviour.BeakClimb=>species==7,Behaviour.Dive=>Swimming||species==8||Aquatic,
        Behaviour.Pursuit=>species==9,Behaviour.Escape=>species==10,
        Behaviour.Breach=>species==11||species==12||species==9,Behaviour.Porpoise=>species==12||species==8,
        _=>false
    };
    public bool BeginMotion(Behaviour mode,Vector3 anchor,Quaternion yaw){
        if(!CanPlay(mode)||Falling||Recovering||Jumping)return false;
        Init();
        if(behaviour==Behaviour.Normal){savedFree=free;savedBank=bank;}
        origin=anchor;heading=yaw;ActionTime=0;phase=0;primed=false;
        behaviour=mode;System.Array.Clear(fixedPad,0,4);System.Array.Clear(swinging,0,4);
        free=mode==Behaviour.Launch||mode==Behaviour.Glide||mode==Behaviour.Dive||mode==Behaviour.Porpoise;
        if(mode==Behaviour.Normal){free=savedFree;bank=savedBank;}
        transform.SetPositionAndRotation(anchor,yaw);Rest();
        return true;
    }
    void Place(Vector3 local,Quaternion q){
        transform.SetPositionAndRotation(origin+heading*local,heading*q);
    }
    void HabitatTick(float dt){
        ActionTime+=dt*tempo;
        float t=ActionTime;
        switch(behaviour){
            case Behaviour.Ascend:case Behaviour.Descend:case Behaviour.BeakClimb:Climb(t);break;
            case Behaviour.Traverse:Traverse(t);break;
            case Behaviour.Launch:case Behaviour.Glide:Flight(t);break;
            case Behaviour.Graze:Graze(t);break;
            case Behaviour.Slide:Slide(t);break;
            default:Water(t);break;
        }
    }
    void Graze(float t){
        Place(Vector3.zero,Quaternion.identity);
        var previous=gait;gait=Pace.Rest;Pose(0);gait=previous;
        float reach=SmoothStep(0,1,Clamp01(t/1.26f));
        joints[0].localRotation=Quaternion.Euler(2.1f*reach,0,0);
        for(int i=0;i<4;i++){
            var path=chains[i];foreach(var bone in path)bone.localRotation=Quaternion.identity;
            var target=pads[i];target.y+=sole[i];
            if(i%2==0)target.z+=size*(i==0?.104f:-.094f)*reach;
            if(i%2==0){
                var shoulder=path[1];var end=path[^1];var targetWorld=transform.TransformPoint(target);
                shoulder.rotation=Quaternion.FromToRotation(end.position-shoulder.position,targetWorld-shoulder.position)*shoulder.rotation;
                path[0].position+=targetWorld-end.position;end.rotation=transform.rotation;
            }else Solve(path,transform.TransformPoint(target),Vector3.up);
        }
        map["Cervical7"].localPosition+=Vector3.down*size*.049f*reach;
        map["Cervical4"].localPosition*=1+.074f*reach;map["Poll"].localPosition*=1+.074f*reach;
        Turn("Cervical7",110*reach,4*Sin(t*2)*reach);
        Turn("Cervical4",-4*reach);
        Turn("Poll",-91*reach);
        Turn("Skull",(21+2*Sin(6*t))*reach);
        Turn("Mandible",reach*(4+3*Sin(11*t)));
        for(int i=0;i<2;i++){
            var neck=map["Cervical7"];
            var tip=map["Skull"].TransformPoint(new Vector3(0,-.196f,.266f)*1.57f);
            float dz=Vector3.Dot(tip-neck.position,transform.forward);
            float error=Vector3.Dot(tip-origin,transform.up)-H*.039f;
            neck.localRotation*=Quaternion.Euler(Clamp(error/Max(.16f*H,dz)*Rad2Deg,-9,9)*reach,0,0);
        }
    }
    void Slide(float t){
        float theta=t*PI*3.84f;
        Place(Vector3.forward*H*(t*1.35f-.024f*Sin(theta)),Quaternion.identity);
        Pose(Repeat(theta/(2*PI),1));
        var root=joints[0];root.localPosition=size*new Vector3(.012f*Sin(theta),.191f,-.21f);
        root.localRotation=Quaternion.Euler(88,2*Sin(theta),1.2f*Cos(theta));
        Turn("Neck",-41);Turn("Atlas",-23);Turn("Skull",-24);
        for(int i=0;i<2;i++){
            int side=i*2-1;string s=i==0?"L":"R";
            Turn("Humerus"+s,6+side*7*Sin(theta),0,side*(15+10*Cos(theta)));
            Turn("Thigh"+s,15+side*19*Cos(theta));Turn("Knee"+s,-26);Turn("Hock"+s,6);
        }
    }
    // Solve the wrist/hock from the orientation of a planted paw. The elbow
    // and stifle each stay on their own side of the bend plane.
    void ReachTrunk(Transform[] path,Vector3 pad,Quaternion contact,Vector3 pole){
        var a=path[0];var b=path[1];var c=path[2];var d=path[3];
        float scale=transform.lossyScale.y;
        foreach(var joint in path)joint.localRotation=Quaternion.identity;
        var target=pad-contact*(d.localPosition*scale);
        var axis=target-a.position;
        float len=Max(.00001f,axis.magnitude);
        axis/=len;
        float l1=b.localPosition.magnitude*scale,l2=c.localPosition.magnitude*scale;
        float x=Clamp((len*len+l1*l1-l2*l2)/(2*len),-l1,l1);
        var side=Vector3.ProjectOnPlane(pole,axis).normalized;
        var arm=axis*x+side*Sqrt(Max(0,l1*l1-x*x));
        a.rotation=Quaternion.FromToRotation(b.position-a.position,arm)*a.rotation;
        b.rotation=Quaternion.FromToRotation(c.position-b.position,target-b.position)*b.rotation;
        c.rotation=contact;
        d.rotation=contact;
    }
    void ScaleTrunk(float time,bool down){
        float dir=down?-1:1,travel=down?.39f:.52f;
        float u=time*(down?1.54f:1.93f),theta=u*2*PI;
        Place(new Vector3(0,dir*travel*u*H,-TrunkRadius),Quaternion.LookRotation(Vector3.up*dir,Vector3.back));
        Pose(Repeat(u,1));
        var root=joints[0];
        root.localPosition=rest[0]+size*new Vector3(.009f*Sin(theta),- .043f+.006f*Cos(theta),.009f*Sin(theta));
        Turn("Lumbar",4*Sin(theta));Turn("Neck",down?-16:-9);Turn("Skull",-11);
        for(int i=0;i<tail.Count;i++)tail[i].localRotation=Quaternion.Euler(-4+4*Sin(theta-i*.42f),5*Sin(theta*.64f-i*.3f),0);
        float radius=TrunkRadius/transform.lossyScale.y;
        for(int j=0;j<4;j++){
            bool hind=(j&1)!=0;
            float side=j<2?-1:1;
            float offset=down?(j%2)*.33f+(j/2)*.5f:(hind?.49f:0)+(j/2)*.075f;
            float f=Repeat(u+offset,1),duty=down?.68f:.55f;
            float k=Clamp01((f-duty)/(1-duty));
            float arc=16*k*k*(1-k)*(1-k);
            pressure[j]=f<duty?Sin(PI*f/duty):0;
            // Relative trunk travel exactly cancels pad motion in stance.
            var p=pads[j];
            p.x=side*size*(hind?.114f:.097f);
            p.z=(hind&&down?-.36f:hind?-.15f:.177f)*size+size*travel*(duty*.5f-f+SmoothStep(0,1,k));
            var normal=new Vector3(p.x,Sqrt(radius*radius-p.x*p.x),0)/radius;
            float clearance=size*((hind?.039f:.0308f)+.044f*arc);
            p.x=normal.x*(radius+clearance);p.y=normal.y*(radius+clearance)-radius;
            var contact=transform.rotation*Quaternion.FromToRotation(Vector3.up,normal)*
                Quaternion.AngleAxis(side*(hind&&down?158:hind?9:12),Vector3.up);
            var pole=transform.TransformDirection(new Vector3(side*(hind?.44f:.36f),0,hind?1:-1));
            ReachTrunk(chains[j],transform.TransformPoint(p),contact,pole);
        }
    }
    void Climb(float t){
        if(species==2){ScaleTrunk(t,behaviour==Behaviour.Descend);return;}
        const float dir=1,rate=.92f;
        const float travel=.29f;
        float u=t*rate,theta=u*2*PI;
        float speed=dir*travel;
        Quaternion q=Quaternion.LookRotation(Vector3.up*dir,Vector3.back);
        Place(new Vector3(0,speed*u*H,-TrunkRadius),q);
        Pose(Repeat(u,1));
        var root=joints[0];
        {
            root.localRotation=Quaternion.Euler(53+4*Cos(theta),0,3*Sin(theta));
            root.localPosition=new Vector3(0,size*(.253f+.022f*Sin(theta)),size*(-.025f+.028f*Cos(theta)));
            Turn("Cervical",10-10*Cos(theta));Turn("Skull",18+10*Cos(theta));
            Turn("Mandible",Max(0,Sin(theta))*17);
            var bill=map["Skull"].TransformPoint(new Vector3(0,-.076f,.126f)*.88f);
            float contact=SmoothStep(0,1,Clamp01(.72f-.84f*Sin(theta)));
            root.position+=heading*Vector3.forward*Clamp(Vector3.Dot(origin-heading*Vector3.forward*TrunkRadius-bill,heading*Vector3.forward),-.19f*H,.19f*H)*contact;
        }
        for(int j=0;j<chains.Count;j++){
            var path=chains[j];
            float offset=j*.5f;
            float f=Repeat(u+offset,1),duty=.71f;
            float k=Clamp01((f-duty)/(1-duty)),arc=Sin(PI*k);
            pressure[j]=f<duty?Sin(PI*f/duty):0;
            Vector3 p=pads[j];
            p.z=(-.137f*size)+size*travel*(duty*.5f-f+SmoothStep(0,1,k));
            float r=TrunkRadius/transform.lossyScale.y;
            p.y=Sqrt(Max(0,r*r-p.x*p.x))-r+pads[j].y+sole[j]+arc*.077f*size;
            foreach(var bone in path)bone.localRotation=Quaternion.identity;
            path[1].localRotation=Quaternion.Euler(-32*arc,0,0);
            var normal=transform.TransformDirection(new Vector3(p.x,Sqrt(Max(0,r*r-p.x*p.x)),0).normalized);
            Solve(path,transform.TransformPoint(p),Vector3.up);
            var end=path[^1];end.rotation=Quaternion.FromToRotation(transform.up,normal)*transform.rotation;
            end.localRotation*=Quaternion.Euler(0,j==0?-23:23,0);
        }
    }
    void Traverse(float t){
        float u=t*.69f,angle=u*2*PI;
        Place(Vector3.forward*(u*.52f*H),Quaternion.identity);
        Pose(Repeat(u,1));
        joints[0].localPosition+=new Vector3(.084f*size*Sin(angle),size*(.07f-.035f*Cos(2*angle)),.036f*size*Sin(2*angle));
        Turn("Chest",0,15*Sin(angle),10*Sin(angle));
        for(int j=0;j<4;j++){
            var path=chains[j];int side=j<2?-1:1;
            if(j%2==1){
                path[0].localRotation=Quaternion.Euler(-26+side*24*Cos(angle),0,side*9);
                path[1].localRotation=Quaternion.Euler(47,0,0);continue;
            }
            float f=Repeat(u+(j==0?0:.5f),1),k=Clamp01((f-.62f)/.38f);
            float dz=.22f+.52f*(.31f-f+SmoothStep(0,1,k));
            var target=transform.position+heading*new Vector3(side*.214f*H,ReachHeight-(.04f+.105f*Sin(PI*k))*H,dz*H);
            foreach(var bone in path)bone.localRotation=Quaternion.identity;
            path[0].localRotation=Quaternion.Euler(-161,0,side*16);
            path[2].localRotation=Quaternion.Euler(-26,0,0);
            Solve(path,target,Vector3.up);
            path[^1].rotation=heading*Quaternion.Euler(163,0,0);
        }
    }
    void Flight(float t){
        float glide=SmoothStep(0,1,Clamp01((t-.36f)*2.1f))*SmoothStep(0,1,Clamp01((3.45f-t)*2));
        bool launch=behaviour==Behaviour.Launch;
        if(launch)glide=SmoothStep(0,1,Clamp01((t-2)*1.1f));
        float a=t*.56f;
        Place(new Vector3(1-Cos(a),.25f*Sin(a*2),Sin(a))*H*3.6f,Quaternion.Euler(2,Rad2Deg*a,glide*-21));
        if(launch){
            float rise=Max(0,t-.28f);
            Place(new Vector3(0,1.08f*rise*(1-Exp(-rise*1.86f)),t*t*.56f)*H,Quaternion.Euler(-14*Sin(Min(1,t/2.5f)*PI),0,0));
        }
        Pose(Repeat(t*Rate,1));
        if(launch){
            float k=SmoothStep(0,1,Clamp01((t-.24f)*2));
            joints[0].localRotation=Quaternion.Slerp(Quaternion.identity,joints[0].localRotation,k);
            foreach(var path in chains)foreach(var bone in path)bone.localRotation=Quaternion.Slerp(Quaternion.identity,bone.localRotation,k);
        }
        for(int i=0;i<2;i++){
            int side=i==0?-1:1;string s=i==0?"L":"R";
            void Blend(string n,float y,float z){var j=map[n+s];j.localRotation=Quaternion.Slerp(j.localRotation,Quaternion.Euler(0,side*y,side*z),glide);}
            Blend("Humerus",4,7);Blend("Ulna",-11,5);Blend("Carpus",14,-9);
        }
        foreach(var feather in vanes)if(feather)feather.localRotation=Quaternion.Slerp(feather.localRotation,Quaternion.identity,glide*.86f);
        SignedShape(vane,bendTip*(1-glide*.95f));
    }
    public float AirTime=>species==11?1.58f:species==9?1.16f:species==8?.48f:.91f;
    public float ExitTime=>species==8?.93f:1.04f;
    public float HorizontalSpeed=>species==11?4.7f:species==9?4.9f:species==8?3.6f:6.7f;
    void Water(float t){
        float length=BodyLength,dy=0,z=0,x=0,pitch=0,roll=0,yaw=0,stroke=1;
        float u=t*Rate*1.28f;
        if(behaviour==Behaviour.Breach||behaviour==Behaviour.Porpoise){
            float q=t-ExitTime;
            if(behaviour==Behaviour.Porpoise)q=Repeat(q+.56f,AirTime+1.12f)-.56f;
            float a=AirTime,air=Clamp01(q/a),v=4.905f*a;
            float outside=q<0?q:Max(0,q-a);
            float depth=species==8?.53f:length*.83f;
            dy=outside==0?4.905f*q*(a-q):-depth*(1-Exp(-v*Abs(outside)/depth));
            z=t*HorizontalSpeed;
            pitch=-Atan2((q<0?v:q>a?-v:v-9.81f*q)*Exp(-v*Abs(outside)/depth),HorizontalSpeed)*Rad2Deg;
            roll=(species==11?79:13)*SmoothStep(0,1,air)*Exp(-Max(0,q-a)*2.8f);
            stroke=1-.92f*Sin(PI*air);
        }else if(behaviour==Behaviour.Spyhop){
            float lift=SmoothStep(0,1,Clamp01(t/1.44f))*SmoothStep(0,1,Clamp01((3.72f-t)/1.28f));
            pitch=-48-40*lift;dy=length*(-.66f+.48f*lift);
            stroke=.25f;roll=9*Sin(t*3);z=t*.47f;
        }else if(behaviour==Behaviour.Escape){
            float c=Exp(-Pow((t-.71f)/.083f,2));
            float dir=SmoothStep(0,1,Clamp01((t-.68f)/.26f));
            z=length*(.45f*t+Max(0,t-.76f)*.85f);
            x=length*Max(0,t-.76f)*1.76f;
            yaw=dir*58;roll=c*24;dy=-length*.4f;
        }else{
            float s=t*(behaviour==Behaviour.Pursuit?1.39f:1.66f);
            z=t*length*.98f;dy=length*(-.92f-.58f*Cos(s));pitch=-Atan2(.58f*Sin(s)*s/Max(.001f,t),.98f)*Rad2Deg;
            roll=13*Sin(s);yaw=8*Cos(s);
        }
        var orientation=Quaternion.Euler(pitch,yaw,roll);
        if(species==8)orientation*=Quaternion.Euler(14,0,0);
        var pivot=species==8?rest[0]:Vector3.zero;
        Place(new Vector3(x,dy,z)-orientation*pivot*transform.lossyScale.y,orientation);
        Pose(Repeat(u,1));
        if(Aquatic){
            for(int j=4;j<Min(13,joints.Length);j++){
                var bone=joints[j];
                if(behaviour==Behaviour.Escape&&j<=8)bone.localRotation*=Quaternion.Euler(0,-21*Exp(-Pow((t-.71f)/.083f,2))+12*Exp(-Pow((t-.87f)/.08f,2)),0);
                if(stroke<1)bone.localRotation=Quaternion.Slerp(Quaternion.identity,bone.localRotation,stroke);
            }
        }else{
            Turn("Neck",-25);Turn("Skull",-36);
            foreach(var leg in chains){leg[0].localRotation=Quaternion.Euler(18,0,0);leg[1].localRotation=Quaternion.identity;leg[2].localRotation=Quaternion.identity;}
        }
    }
 }
}
