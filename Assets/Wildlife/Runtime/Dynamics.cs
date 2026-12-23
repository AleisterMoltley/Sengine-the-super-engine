using UnityEngine;
using static UnityEngine.Mathf;
namespace Sengine.Wildlife {
 public partial class WildActor {
    [Range(-1,1)] public float crosswind=.38f;
    [Range(0,1)] public float expression=.48f;
    public bool rightLead;
    int rippleX,rippleY;
    readonly int[] opposing=new int[4];
    readonly float[] force=new float[4];
    int plumage,gust,lag,vane,purse,brow;
    float sway,drag,bendTip,vs,vd,vb;
    Vector3 previousPosition,previousSpeed;
    bool primed;
    readonly float[] pressure=new float[4],tension=new float[4];
    readonly Vector3[] takeoff=new Vector3[4];
    readonly bool[] swinging=new bool[4];
    void InitDynamics(){
        var m=skin.sharedMesh;
        rippleX=m.GetBlendShapeIndex("RippleX");rippleY=m.GetBlendShapeIndex("RippleY");
        for(int i=0;i<4;i++){
            string side=i<2?"L":"R";
            opposing[i]=m.GetBlendShapeIndex(Aquatic?"Peduncle"+side:"Extend"+side+(i%2));
        }
        plumage=m.GetBlendShapeIndex("Plumage");
        gust=m.GetBlendShapeIndex("Gust");lag=m.GetBlendShapeIndex("Lag");
        vane=m.GetBlendShapeIndex("Vane");purse=m.GetBlendShapeIndex("Purse");brow=m.GetBlendShapeIndex("Brow");
    }
    void SignedShape(int i,float v){if(i>=0)skin.SetBlendShapeWeight(i,Clamp(v,-1,1)*100);}
    void SecondaryMotion(float t,float close){
        float dt=Clamp(stepDt,.0001f,.07f);
        var p=joints[0].position;
        var velocity=primed?(p-previousPosition)/(dt*H):Vector3.zero;
        var acceleration=transform.InverseTransformDirection(Vector3.ClampMagnitude((velocity-previousSpeed)/dt,25));
        previousPosition=p;previousSpeed=velocity;primed=true;
        float gustTarget=wind*crosswind*(.62f+.34f*Sin(clock*4.4f)+.23f*Sin(clock*7.9f))-.022f*acceleration.x;
        float dragTarget=.16f*wind+.12f*Min(2,velocity.magnitude)+.027f*acceleration.z-.016f*acceleration.y;
        sway=SmoothDamp(sway,gustTarget,ref vs,.13f,12,dt);
        drag=SmoothDamp(drag,dragTarget,ref vd,.105f,15,dt);
        SignedShape(gust,sway*coatLength);SignedShape(lag,drag*coatLength);
        float wave=clock*(5+4*wind);
        float strength=coatLength*Min(1,wind+.3f*Abs(drag));
        SignedShape(rippleX,Sin(wave)*strength);SignedShape(rippleY,Cos(wave)*strength);
        float airLoad=Flying?-.87f*Cos(t-.4f)+wind*.17f*Sin(clock*5):wind*.09f*Sin(clock*4);
        bendTip=SmoothDamp(bendTip,airLoad,ref vb,.049f,40,dt);
        SignedShape(vane,bendTip);
        SignedShape(plumage,.26f*Sin(t-.33f)+sway+.24f*wind*Sin(6.6f*clock));
        ShapeWeight(brow,expression*(.52f+.36f*Sin(clock*2.7f)+.21f*Cos(clock*5.4f))-.26f*close);
        ShapeWeight(purse,mouth*.84f+expression*(.22f+.19f*Sin(clock*3.1f)));
    }
    float HorsePhase(int j){
        // Left fore, left hind, right fore, right hind. Phase zero is touchdown.
        if(gait==Pace.Sprint){
            if(rightLead)j=(j+2)%4;
            return j==3?0:j==0?.56f:.78f;
        }
        if(gait==Pace.Run)return j==0||j==3?0:.5f;
        return j switch{1=>0,0=>.75f,3=>.5f,_=>.25f};
    }
    void HorseBody(float t,float active){
        float cycle=gait==Pace.Sprint?t:2*t;
        float lift=Cos(cycle+.55f)*active;
        float pitch=(gait==Pace.Walk?4.7f:gait==Pace.Run?2.3f:5.2f)*lift;
        Turn("Cervical7",pitch,.9f*Sin(t)*active);
        Turn("Cervical4",.38f*pitch);
        Turn("Poll",-.46f*pitch);
        Turn("Skull",-.52f*pitch,gaze*.29f);
        if(gait==Pace.Sprint)joints[0].localRotation*=Quaternion.Euler(4*Sin(t-.5f),0,0);
    }
    float Activation(int i,float t){
        float load;
        if(Aquatic){
            float wave=(i<2?1:-1)*Sin(t-2.1f);
            load=Max(0,wave)*(gait==Pace.Rest?.17f:.93f);
        }else{
            int pad=species>=6?i/2:i;
            float contraction=muscles[i]?Quaternion.Angle(Quaternion.identity,muscles[i].localRotation):0;
            float support=InTransit||Jumping||Falling||Recovering?0:pressure[pad];
            if(species>=6&&i%2==1)support=InTransit?Max(0,-Cos(t)):0;
            load=.57f*SmoothStep(0,1,contraction/54)+.43f*support;
        }
        float antagonist;
        if(Aquatic)antagonist=Max(0,(i<2?1:-1)*Sin(t-3.54f))*(gait==Pace.Rest?.12f:1);
        else{
            int foot=species>=6?i/2:i;
            float brace=pressure[foot];
            if(Jumping||Recovering||Falling)brace=0;
            if(InTransit)brace=i%2==1?Max(0,Cos(t-.22f)):0;
            antagonist=Clamp01(brace*(1-.38f*load)+.18f*Max(0,tension[i]-load));
        }
        force[i]=Lerp(force[i],antagonist,1-Exp(-Max(stepDt,.001f)/.071f));
        if(!Aquatic||i%2==0)ShapeWeight(opposing[i],force[i]);
        float tau=load>tension[i]?.039f:.11f;
        return tension[i]=Lerp(tension[i],load,1-Exp(-Max(stepDt,.001f)/tau));
    }
    void Tread(int j,ref Vector3 goal,float k,float f,bool stance){
        // Predict the next support plane in world space before crossing the riser.
        if(!move||Jumping||InTransit||gait==Pace.Rest){swinging[j]=false;return;}
        if(stance){
            swinging[j]=false;
            if(fixedPad[j])return;
            float margin=H*(species>=6?.09f:.061f);
            if(Ground(goal,out var mid)){
                for(int s=-1;s<=1;s+=2){
                    if(Ground(goal+transform.forward*(s*margin),out var edge)){
                        float delta=Abs(edge.point.y-mid.point.y)/H;
                        if(delta>.055f&&delta<.2f)goal-=transform.forward*(s*margin*.74f);
                    }
                }
            }
            return;
        }
        if(!swinging[j]){takeoff[j]=fixedPad[j]?anchor[j]:goal;swinging[j]=true;}
        var p=pads[j];p.z+=size*Span*(1-f+Duty*.5f);
        var landingPoint=transform.TransformPoint(p);
        if(Ground(landingPoint,out var next)){
            float y=next.point.y+(p.y+sole[j])*transform.lossyScale.y;
            float d=y-takeoff[j].y;
            if(Abs(d)>.048f*H&&Abs(d)<.22f*H){
                float arc=d>0?SmoothStep(0,1,k/.42f):SmoothStep(0,1,(k-.55f)/.45f);
                goal.y=Max(goal.y,takeoff[j].y+d*arc);
            }
        }
    }
 }
}
