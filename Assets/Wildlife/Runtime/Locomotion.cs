using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Sengine.Wildlife {
 public partial class WildActor {
    public enum Pace { Rest, Walk, Run, Sprint }
    public Pace gait=Pace.Walk;
    public bool move, free, automatic=true;
    public LayerMask environment=1;
    [Range(0,1)] public float mouth, blink;
    [Range(-32,32)] public float gaze;
    [Range(.25f,2)] public float tempo=1;
    [Range(0,1)] public float bank;
    [Range(0,1)] public float coatLength=1,wind=.2f;
    public bool Aquatic=>species>=9;
    public bool Swimming=>Aquatic||(species==8&&free);
    public bool Flying=>free&&(species==6||species==7);
    public bool InTransit=>Swimming||Flying;
    readonly Dictionary<string,Transform> map=new();
    readonly List<Transform[]> chains=new();
    readonly List<Vector3> pads=new();
    readonly List<Transform> tail=new();
    Vector3[] rest;
    float phase,clock,floorOffset;
    float H=>size*transform.lossyScale.y;
    public Transform Joint(string key){Init();return map.TryGetValue(key,out var t)?t:null;}
    void Init(){
        if(rest!=null)return;
        rest=new Vector3[joints.Length];
        for(int i=0;i<joints.Length;i++){
            var j=joints[i];map.Add(j.name,j);rest[i]=j.localPosition;
            if(j.name.StartsWith("Tail"))tail.Add(j);
        }
        floorOffset=-skin.sharedMesh.bounds.min.y;
        foreach(string side in new[]{"L","R"}){
            void Leg(string names){
                var path=System.Array.ConvertAll(names.Split(' '),x=>map[x+side]);
                chains.Add(path);pads.Add(transform.InverseTransformPoint(path[^1].position));
            }
            switch(species){
                case 1:Leg("Scapula Shoulder Elbow Carpus Cannon Fetlock Pastern Hoof");Leg("Hip Stifle Hock HindCannon HindFetlock HindPastern HindHoof");break;
                case 2:Leg("Shoulder Elbow Wrist Palm");Leg("Hip Stifle Hock Sole");break;
                case 3:Leg("Shoulder Elbow Forearm Wrist Knuckle");Leg("Hip Knee Ankle Heel");break;
                case 4:Leg("Scapula Shoulder Elbow Wrist Palm");Leg("Hip Knee Tarsus Foot");break;
                case 5:Leg("Shoulder Humerus Elbow Radius Wrist Fist");Leg("Hip Knee Tarsus Foot");break;
                case 6:case 7:case 8:Leg("Thigh Knee Hock Tarsus");break;
            }
        }
        InitDetail();InitDynamics();InitSoles();
    }
    void Rest(){
        for(int i=0;i<joints.Length;i++)joints[i].SetLocalPositionAndRotation(rest[i],Quaternion.identity);
    }
    void Turn(string name,float x,float y=0,float z=0){
        if(map.TryGetValue(name,out var b))b.localRotation=Quaternion.Euler(x,y,z);
    }
    float Rate=>species switch {1=>.81f,2=>2.48f,3=>.77f,4=>1.29f,5=>.67f,6=>Flying?2.45f:1.55f,7=>Flying?3.2f:1.74f,8=>1.56f,9=>.65f,10=>3.42f,11=>.43f,_=>.92f};
    float Stride=>species switch {1=>.77f,2=>.46f,3=>.56f,4=>.86f,5=>.49f,6=>.49f,7=>.38f,8=>.245f,_=>.65f};
    float Duty=>species==1?(gait==Pace.Run?.415f:gait==Pace.Sprint?.305f:.64f):gait==Pace.Walk?.64f:gait==Pace.Run?.47f:.36f;
    float Speed=>gait==Pace.Rest?0:Rate*tempo*(1+.39f*((int)gait-1));
    float Span=>species==1?(gait==Pace.Run?1.12f:gait==Pace.Sprint?1.34f:.83f):Stride*(gait==Pace.Sprint?1.26f:1);
    readonly Vector4[] contact=new Vector4[4];
    public void ShadeGround(Material material){
        var center=joints[0].position;
        material.SetVector("_Centre",new Vector4(center.x,center.y,center.z,H));
        for(int i=0;i<4;i++){
            if(i>=chains.Count){contact[i]=Vector4.zero;continue;}
            var pt=chains[i][^1].position;
            contact[i]=new Vector4(pt.x,pt.y,pt.z,1);
        }
        material.SetVectorArray("_Feet",contact);
    }
    void LateUpdate(){if(automatic)Tick(Time.deltaTime);}
    bool Ground(Vector3 p,out RaycastHit hit)=>Physics.Raycast(p+Vector3.up*H*1.35f,Vector3.down,out hit,H*3.1f,environment,QueryTriggerInteraction.Ignore);
    public void Tick(float dt){
        Init();clock+=dt;stepDt=dt;
        if(behaviour!=Behaviour.Normal&&!Falling&&!Recovering){HabitatTick(dt);return;}
        if(!move||Jumping||Falling||Recovering||InTransit)System.Array.Clear(fixedPad,0,4);
        if(coat>=0){
            skin.SetBlendShapeWeight(0,100*(1-coatLength));
            skin.SetBlendShapeWeight(1,wind*coatLength*(55+45*Sin(clock*3.1f)));
        }
        if(Falling||Recovering){SimulateImpact(dt);Deform(phase*PI*2,Sin(clock*2.7f));Support();return;}
        phase=Repeat(phase+Speed*dt,1);
        if(Jumping)JumpTick(dt);
        else if(move){
            float distance=dt*Speed*H*(InTransit?1.4f:Span);
            var next=transform.position+transform.forward*distance;
            if(InTransit)transform.position=next;
            else if(Ground(next,out var g)&&g.normal.y>.65f){
                var probe=next+transform.forward*H*(species==1?.44f:species==2?.635f:.35f);
                if(Ground(probe,out var ledge)&&Abs(ledge.point.y-transform.position.y)>H*.21f){
                    if(!TryStep())distance=0;
                }
                if(distance>0&&!Jumping){
                    next.y=MoveTowards(next.y,g.point.y,H*dt*1.12f);
                    transform.position=next;
                }
            }
        }
        Pose(phase);Support();
    }
    public void Pose(float u){
        Init();Rest();
        float t=2*PI*u,s=Sin(t),active=gait==Pace.Rest?0:1;
        float breath=Sin(clock*2.7f);
        if(Aquatic){
            bool vertical=species>=11;
            int last=species==9?10:species==10?8:species==11?12:12;
            for(int j=4;j<=last;j++){
                float f=(j-4f)/(last-4);
                float amplitude=(species==10?12:species==9?7:species==11?5:6)*(.25f+.75f*active);
                float a=Sin(t-3.85f*f)*amplitude*(.24f+.76f*f);
                joints[j].localRotation=Quaternion.Euler(vertical?a:0,vertical?0:a,0);
            }
            joints[0].localRotation=Quaternion.Euler(vertical?-2*s:0,vertical?0:-3*s,bank*22);
        }else{
            float bob=species==2?.021f:species==8?.012f:.018f;
            joints[0].localPosition+=Vector3.up*size*(.003f*breath+active*bob*(Cos(species==1?(gait==Pace.Sprint?t+.55f:2*t+.55f):2*t)-1.4f));
            joints[0].localRotation=Quaternion.Euler(Swimming?72:Flying?25:0,active*2*s,(species==8?8:2)*s*active);
            if(behaviour==Behaviour.Normal)Slope();
            Turn("Skull",Flying?-24:species==1?3*s:-2*s,gaze*.53f);
            if(species==1)HorseBody(t,active);
            for(int j=0;j<tail.Count;j++)tail[j].localRotation=Quaternion.Euler(1.7f*Sin(t-.48f*j),2.6f*Sin(t-.39f*j),0);
            for(int j=0;j<chains.Count;j++){
                var path=chains[j];
                if(Jumping&&species==2){
                    float flight=Clamp01(jumpTime/duration);
                    float reach=SmoothStep(0,1,flight);
                    bool front=j%2==0;
                    path[0].localRotation=Quaternion.Euler(front?Lerp(-39,9,reach):Lerp(51,-14,reach),0,0);
                    path[1].localRotation=Quaternion.Euler(front?Lerp(21,-26,reach):Lerp(-32,14,reach),0,0);
                    path[2].localRotation=Quaternion.Euler(front?8:27,0,0);
                    pressure[j]=0;continue;
                }
                if(InTransit||Jumping||behaviour!=Behaviour.Normal){
                    path[0].localRotation=Quaternion.Euler(InTransit?49:18,0,0);
                    path[1].localRotation=Quaternion.Euler(InTransit?8:-38,0,0);
                    path[2].localRotation=Quaternion.Euler(InTransit?78:24,0,0);continue;
                }
                bool fore=chains.Count==4&&j%2==0;
                int side=j/(chains.Count/2);
                float offset=side*.5f+(fore?(gait==Pace.Walk?.26f:.5f):0);
                if((species==2||gait==Pace.Sprint)&&chains.Count==4)offset=side*.09f+(fore?.49f:0);
                if(species==1)offset=HorsePhase(j);
                float f=Repeat(u+offset,1),k=Clamp01((f-Duty)/(1-Duty));
                float swing=Sin(PI*k);
                pressure[j]=active==0?.38f:f<Duty?Sin(PI*f/Duty):0;
                var local=pads[j];
                local.z+=size*Span*(f<Duty?Duty*.5f-f:(species==1?k*k*k*(10+k*(-15+6*k))-(1-Duty)*k-Duty*.5f:Duty*(SmoothStep(0,1,k)-.5f)))*active;
                var goal=transform.TransformPoint(local);
                var normal=Vector3.up;
                Plant(j,ref goal,ref normal,f,k,swing,active);
                float tuck=Clamp01((goal.y-path[^1].position.y)/(.18f*H));
                if(tuck>0&&species!=1){
                    float bend=fore?-1:1;
                    if(species>=6)bend=1;
                    path[0].localRotation=Quaternion.Euler(-bend*18*tuck,0,0);
                    path[1].localRotation=Quaternion.Euler(bend*42*tuck,0,0);
                    path[2].localRotation=Quaternion.Euler(-bend*20*tuck,0,0);
                }
                if(species==1){
                    int hinge=fore?3:2;
                    path[hinge].localRotation=Quaternion.Euler((fore?47:-35)*swing*swing,0,0);
                    path[hinge-1].localRotation=Quaternion.Euler((fore?-24:23)*swing,0,0);
                }
                Solve(path,goal,normal);
                if(species==1)path[^1].localRotation*=Quaternion.Euler(25*swing*(1-k),0,0);
            }
        }
        Turn("Mandible",mouth*(Aquatic?12:22));
        for(int i=0;i<2;i++){
            string l=i==0?"L":"R";int dir=i*2-1;
            float glance=3*Sin(clock*2.1f)+2*Sin(clock*4.2f);
            Turn("Eye"+l,1.8f*Sin(clock*2.7f),gaze*.5f+glance);
            if(species<=2)Turn("Pinna"+l,5*Sin(clock*3+dir),dir*(6*Sin(clock*2)+gaze*.36f));
            if(species==6||species==7){
                float a=species==6?32:25;
                Turn("Humerus"+l,0,dir*(Flying?3:67),dir*(Flying?a*s:-16));
                Turn("Ulna"+l,0,dir*(Flying?-4:-93),dir*(Flying?12*Sin(t-.65f):0));
                Turn("Carpus"+l,0,dir*(Flying?5:131),dir*(Flying?16*Sin(t-1.1f):0));
            }else if(species==8)Turn("Humerus"+l,0,0,dir*(Swimming?52+34*s:6*s));
            else if(Aquatic)Turn((species>=11?"Humerus":"PectoralBase")+l,0,dir*5*s,dir*9*Cos(t));
        }
        Deform(t,breath);
    }
    void Solve(Transform[] path,Vector3 target,Vector3 normal){
        var foot=path[^1];var level=transform.rotation;
        // Preserve the straight cannon and pastern line. Rotate the larger proximal
        // segments first so the distal chain cannot fold at the fetlock.
        int last=species==1?path.Length-5:path.Length-2;
        if(species==1){
            var upper=path[0];
            float reach=Vector3.Dot(target-foot.position,transform.forward);
            upper.position+=transform.forward*Clamp(.21f*reach,-.043f*H,.043f*H);
        }
        // A short lever can reverse direction abruptly near the target.
        // Scale damping by the rig height. Tarsal chains on the gull and
        // penguin track better with their original undamped solve.
        float factor=species switch {1 or 3 or 5=>1.55f,2=>.78f,4=>2f,7=>.55f,_=>0};
        float height=H,baseDamping=height*factor;
        int passes=species==1?23:factor>0?31:11;
        for(int n=0;n<passes;n++){
            if(factor>0&&(foot.position-target).sqrMagnitude<.00000004f*height*height)break;
            for(int j=last;j>=0;j--){
                var pivot=path[j];
                var lever=foot.position-pivot.position;
                var goal=target-pivot.position;
                float length=Mathf.Min(lever.sqrMagnitude,goal.sqrMagnitude);
                if(length<1e-14f)continue;
                var delta=Quaternion.FromToRotation(lever,goal);
                if(factor>0){
                    float damping=baseDamping*(j==last?.22f:.11f);
                    float gain=length/(length+damping*damping);
                    delta=Quaternion.Slerp(Quaternion.identity,delta,gain);
                }
                pivot.rotation=Quaternion.RotateTowards(Quaternion.identity,delta,j==0?13:7)*pivot.rotation;
            }
        }
        if(species==1){
            Vector3 correction=target-foot.position;
            path[0].position+=Vector3.ClampMagnitude(correction,.066f*H);
        }
        foot.rotation=Quaternion.FromToRotation(Vector3.up,normal)*level;
    }
    public bool Jumping{get;private set;}
    Vector3 launch,landing;
    float jumpTime,duration,velocity;
    public bool TryStep(){
        if(InTransit||Falling||Recovering||Jumping)return false;
        var start=transform.position;
        for(float f=.37f;f<=1.55f;f+=.055f){
            if(!Ground(start+transform.forward*(f*H),out var edge))return false;
            float dy=edge.point.y-start.y;
            if(Abs(dy)<.21f*H)continue;
            if(Abs(dy)>H*(species==2?1.12f:.68f))return false;
            var end=edge.point+transform.forward*(H*.57f);
            foreach(var pad in pads){
                if(!Ground(end+transform.rotation*new Vector3(pad.x,0,pad.z)*transform.lossyScale.y,out var h)||Abs(h.point.y-end.y)>H*.08f||h.normal.y<.85f)return false;
            }
            float gravity=Max(.1f,-Physics.gravity.y);
            float apex=Max(0,dy)+.36f*H;
            velocity=Sqrt(2*gravity*apex);duration=(velocity+Sqrt(2*gravity*(apex-dy)))/gravity;
            launch=start;landing=end;jumpTime=0;Jumping=true;return true;
        }
        return false;
    }
    void JumpTick(float dt){
        jumpTime+=dt;float t=Clamp01(jumpTime/duration);
        var p=Vector3.Lerp(launch,landing,t);
        p.y=launch.y+velocity*jumpTime+.5f*Physics.gravity.y*jumpTime*jumpTime;
        if(t>=1){p=landing;Jumping=false;}
        transform.position=p;
    }
 }
}
