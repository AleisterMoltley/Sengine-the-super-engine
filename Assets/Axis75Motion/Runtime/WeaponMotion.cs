using UnityEngine;
using static UnityEngine.Mathf;
namespace Axis75.Motion {
 // Runs after locomotion, before the body correctives and facial animation.
 [RequireComponent(typeof(AxisRig)),DisallowMultipleComponent,DefaultExecutionOrder(89)]
 public sealed class WeaponMotion : MonoBehaviour {
    public WeaponSet library;
    [Range(1,36)] public int weapon=31;
    [Range(0,1)] public float aim;
    [Range(-28,28)] public float yaw;
    [Range(-24,32)] public float pitch;
    [Range(0,2)] public float recoil=1;
    public bool playAutomatically=true;
    public bool standingPose=true;
    public bool showFlash=true;
    public bool Reloading=>loadAge>=0;
    public float AimWeight=>raise;
    public WeaponEntry Current=>spec;
    public Transform Model=>model;
    public Transform Muzzle=>muzzle;
    public float MaxGripError{get;private set;}
    public float PitchResponse{get;private set;}
    public event System.Action<int> OnShot,OnReloaded;
    AxisRig rig;
    WeaponEntry spec;
    Transform model,feed,action,flash,muzzle,spare;
    float clock,raise,loadAge=-1;
    struct Pulse {public float age,sign;}
    readonly Pulse[] hits=new Pulse[16];
    int count,head,serial;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static Quaternion Q(float x,float y,float z)=>Quaternion.Euler(x,y,z);
    static float S(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
    static float Span(float a,float b,float c,float d,float t)=>S(a,b,t)-S(c,d,t);
    void OnEnable(){if(model)model.gameObject.SetActive(true);}
    void OnDisable(){if(model)model.gameObject.SetActive(false);Clear();}
    void OnDestroy(){Release();}
    void Release(){
        if(!model)return;
        var go=model.gameObject;model=null;go.SetActive(false);
        if(Application.isPlaying)Destroy(go);else DestroyImmediate(go);
    }
    void Clear(){rocketOut=false;loadAge=-1;count=head=serial=0;raise=0;clock=0;}
    public bool Equip(int id){
        var next=library?library.Find(id):null;
        if(next==null||!next.model)return false;
        if(!rig)rig=GetComponent<AxisRig>();
        Release();Clear();spec=next;weapon=id;
        model=Instantiate(spec.model,transform,false).transform;model.name="Weapon";
        spare=model.Find("Spare");feed=model.Find("Feed");action=model.Find("Action");flash=model.Find("Flash");muzzle=model.Find("Muzzle");
        return true;
    }
    bool Ready()=>model&&spec.id==weapon || Equip(weapon);
    public bool Fire(){
        if(!Ready()||Reloading||rocketOut)return false;
        serial++;if(spec.style==ChangeStyle.Rocket)rocketOut=true;
        hits[head]=new Pulse{age=0,sign=Cos(serial*2.39996f+spec.id*.71f)};
        head=(head+1)%hits.Length;count=Min(count+1,hits.Length);
        OnShot?.Invoke(spec.id);return true;
    }
    public bool Reload(){
        if(!Ready()||Reloading)return false;
        loadAge=0;OnStartReload();return true;
    }
    void OnStartReload(){if(spec.style==ChangeStyle.Rocket)rocketOut=true;}
    bool rocketOut;
    public void CancelReload(){loadAge=-1;}
    void LateUpdate(){if(playAutomatically)Step(Time.deltaTime);}
    public void Step(float dt){
        if(!Ready())return;
        dt=Max(0,dt);
        clock+=dt;raise=MoveTowards(raise,Clamp01(aim),dt/Max(.05f,spec.aimTime));
        if(Reloading && loadAge>=spec.reloadTime){loadAge=-1;rocketOut=false;OnReloaded?.Invoke(spec.id);}
        float kick=0,back=0,side=0,body=0,age=10;
        for(int k=0;k<count;k++){
            int i=(head+hits.Length-1-k)%hits.Length;
            float t=hits[i].age;age=Min(t,age);
            if(t<1.6f){
                float r=t/Max(.3f,spec.settle);
                kick+=Spring(r);back+=Spring(r*1.52f);side+=hits[i].sign*Spring(r*.86f);
                body+=Spring(Max(0,r-.021f)*.60f);
            }
            hits[i].age+=dt;
        }
        if(age>1.6f)count=0;
        Render(clock,S(0,1,raise),Reloading?Clamp01(loadAge/spec.reloadTime):-1,age,kick,back,side,body);
        if(Reloading)loadAge+=dt;
    }
    // Closed-form response to a short impulse, with a damped return through neutral.
    static float Spring(float t){float x=12.8f*t;return 2.71f*Exp(-.81f*x)*Sin(x);}
    public void Sample(float seconds,float aimWeight,float change=-1,float shotAge=10,int sequence=1){
        if(!Ready())return;
        float t=Max(0,shotAge)/Max(.3f,spec.settle);
        rocketOut=spec.style==ChangeStyle.Rocket && (shotAge<9||change>=0);
        Render(seconds,Clamp01(aimWeight),change,shotAge,Spring(t),Spring(t*1.52f),Cos(sequence*2.39996f+spec.id*.71f)*Spring(t*.86f),Spring(Max(0,t-.021f)*.60f));
    }
    void R(int n,float x,float y,float z){rig.Joint(n).localRotation=Q(x,y,z);}
    static Quaternion Palm(int side,Vector3 fingers,Vector3 palm){
        Vector3 x=fingers.normalized*side,y=Vector3.ProjectOnPlane(-palm,x).normalized;
        return Quaternion.LookRotation(Vector3.Cross(x,y),y);
    }
    void Arm(int side,Vector3 local,Quaternion orient,float curl,float trigger,float ready){
        int a=side>0?43:9;
        var upper=rig.Joint(a+1);var lower=rig.Joint(a+3);var hand=rig.Joint(a+5);
        var target=transform.TransformPoint(local);
        var pole=transform.TransformDirection(V(side*(side>0?.76f:.47f),-1,-.38f));
        upper.localRotation=lower.localRotation=Quaternion.identity;
        AxisRig.Solve(upper,lower,hand,target,pole);
        Vector3 u=(lower.position-upper.position).normalized*side;
        Vector3 v=(hand.position-lower.position).normalized*side;
        Vector3 hinge=Vector3.Cross(v,u).normalized*side;
        Quaternion desired=transform.rotation*orient;
        Quaternion fore=Quaternion.LookRotation(Vector3.Cross(v,hinge),hinge);
        Quaternion baseArm=Quaternion.LookRotation(Vector3.Cross(u,hinge),hinge);
        // Keep the forearm on the same branch even as a moving support grip crosses the center line.
        Quaternion rel=Quaternion.Inverse(fore)*desired;
        float twist=Rad2Deg*1.72f*Atan2(2*rel.x*rel.w,.41f+1.4f*rel.w*rel.w);
        upper.rotation=baseArm*Q(twist*.08f,0,0);R(a+2,twist*.09f,0,0);
        lower.rotation=fore*Q(twist*.74f,0,0);R(a+4,twist*.24f,0,0);hand.rotation=desired;
        MaxGripError=Max(MaxGripError,Vector3.Distance(hand.position,target));
        float thumb=.45f+.55f*curl;
        R(a+6,0,side*33*thumb,-side*28*thumb);R(a+7,0,side*29*thumb,-side*23*thumb);R(a+8,0,side*17*thumb,-side*22*thumb);
        for(int i=0;i<4;i++){
            int j=a+9+4*i;
            float f=side>0&&i==0?Lerp(.16f,.48f,ready)+trigger*.23f:curl;
            R(j,0,side*(i-1.6f)*(3-1.6f*f),-side*i*1.55f*f);
            R(j+1,0,0,-side*66*f);R(j+2,0,0,-side*82*f);R(j+3,0,0,-side*49*f);
        }
    }
    void Render(float t,float ads,float u,float age,float kick,float back,float drift,float bend){
        var w=spec;bool handgun=w.Small,launcher=w.Carrier;
        float swap=Span(0,.24f,.77f,1,u),take=Span(.09f,.285f,.727f,.955f,u);
        float aimed=ads*(1-swap),breath=Sin(PI*t*.66666667f),sway=Sin(PI*t*1.33333333f);
        float force=Clamp(recoil,0,2);
        kick=Clamp(kick,-.44f,2.1f)*force;back=Clamp(back,-.55f,1.9f)*force;
        float pitchUp=Min(26,kick*w.rise);PitchResponse=pitchUp;
        float yawOut=Clamp(drift*force,-1.7f,1.7f)*w.drift;
        float give=Clamp(bend*force,-.55f,1.65f)*w.push;
        float horizontal=yaw*(1-.82f*swap),vertical=pitch*(1-.94f*swap);
        var pelvis=rig.Joint(0);
        float seatedStock=(!w.Short&&!launcher?(1-swap):0);
        bool stand=standingPose && Abs(rig.speed)<.025f && rig.crouch<.02f && !rig.Jumping;
        if(stand){
            pelvis.localPosition=V(-.013f,.894f-.024f*aimed+.002f*breath,-.031f-.18f*give);
            R(0,2,-13+22*seatedStock+horizontal*.16f,.55f);
            for(int s=-1;s<=1;s+=2){
                int j=s<0?34:68;
                rig.Joint(j).localRotation=rig.Joint(j+2).localRotation=Quaternion.identity;
                AxisRig.Solve(rig.Joint(j),rig.Joint(j+2),rig.Joint(j+4),transform.TransformPoint(V(s*.159f,.093f,-s*.145f)),transform.TransformDirection(V(.24f*s,0,1)));
                rig.Joint(j+4).rotation=transform.rotation*Q(0,s*13-6,0);
                R(j+1,0,0,0);R(j+3,0,0,0);R(j+5,0,0,0);R(j+6,0,0,0);
            }
        }
        float turn=horizontal-(stand?0:DeltaAngle(0,pelvis.localEulerAngles.y)+13-22*seatedStock);
        R(1,3+aimed*2-.18f*vertical-29*give,1+turn*.21f,-.5f);
        R(2,3-.23f*vertical-29*give,-3+7*seatedStock+turn*.26f+5*swap,-1.2f*aimed);
        R(3,1+aimed-.14f*vertical-21*give,3+turn*(stand?.37f:.53f)+9*swap,-aimed+2*swap);
        R(4,-4+6*aimed-.17f*vertical+10*swap,6+3*swap-14*seatedStock,-4*aimed);
        R(5,-2-5*aimed-.28f*vertical+17*swap+1.6f*bend,6-12*swap-15*seatedStock,-7*aimed);
        R(9,0,32+6*aimed+10*seatedStock-13*swap,-6+7*aimed);
        R(43,0,-10-10*aimed-14*swap,-4+8*aimed-55*give);
        var chest=rig.Joint(3);var c=transform.InverseTransformPoint(chest.position);
        var shoulder=transform.InverseTransformPoint(rig.Joint(44).position);
        var eye=transform.InverseTransformPoint(rig.Joint(41).position);
        Quaternion view=Q(-vertical,horizontal,0);
        float down=handgun?33:launcher?13:24;
        float tilt=handgun?31:launcher?12:19;
        float roll=handgun?-28:launcher?-17:-29;
        float settle=1-aimed;
        Quaternion rot=view*Q(down*(1-ads)*(1-swap)-tilt*swap-pitchUp+breath*(.15f+.48f*settle),-10*(1-ads)*(1-swap)-18*swap+yawOut+.28f*sway,roll*swap-5*(1-ads)+yawOut*.24f);
        var socket=shoulder+view*V(-.054f,-.011f,.104f);
        float stockLength=Clamp(-w.stock.z,.207f,.399f);
        Vector3 pos;
        if(w.Short){
            var ready=c+view*V(.04f,-.095f,.382f);
            var align=eye+view*V(0,-w.sight.y,.455f);
            pos=Vector3.Lerp(ready,align,ads);
        }else if(launcher){
            pos=shoulder+view*V(.008f,.015f,.22f)-view*V(0,(1-ads)*.132f,0);
        }else{
            float gap=Clamp(eye.y-w.sight.y-(socket.y-w.stock.y),-.045f,.063f);
            pos=socket+rot*V(0,-w.stock.y,stockLength)+Vector3.up*(gap*aimed-(1-ads)*.06f);
        }
        Vector3 change=c+view*(handgun?V(.07f,-.06f,.335f):launcher?V(.14f,-.055f,.243f):V(.076f,-.099f,.407f));
        pos=Vector3.Lerp(pos,change,swap);
        pos+=view*V(.003f*sway+.0008f*yawOut,.003f*breath+.0011f*pitchUp,-w.push*back*(1-.52f*seatedStock)-.16f*give);
        Vector3 restRight=V(.034f,-.001f,-.064f);
        var rightRot=Palm(1,V(-.095f,.09f,1),Vector3.left);
        bool revolver=w.style==ChangeStyle.Cylinder, split=w.style==ChangeStyle.Hinge, tube=w.style==ChangeStyle.Tube;
        float cycle=Span(.055f,.169f,.181f,.323f,age);
        float slide=Span(0,.038f,.04f,.107f,age);
        float open=Span(.132f,.318f,.709f,.872f,u);
        float reach=Span(.278f,.465f,.545f,.726f,u);
        float exchange=Span(.353f,.495f,.51f,.662f,u);
        float check=Span(.70f,.776f,.78f,.849f,u);
        float motion=tube?cycle+check:slide+check;
        if(w.id==20||w.id==21||w.id==22)motion=Span(.19f,.32f,.38f,.54f,age)+check;
        Quaternion aq=split?Q(37*open,0,0):Quaternion.identity;
        Vector3 da=split?Vector3.zero:Vector3.back*(motion*(tube?.081f:handgun?.033f:.041f));
        action.SetLocalPositionAndRotation(w.action+da,aq);
        Vector3 resting=w.support;
        if(!w.verticalGrip&&!handgun)resting.z=Min(resting.z,.295f);
        if(w.id==31)resting.z=.275f;
        Vector3 support=resting+(w.verticalGrip?V(-.035f,0,-.061f):V(-.064f,-.022f,-.064f));
        Quaternion hold=w.verticalGrip?Palm(-1,V(.14f,.09f,1),Vector3.right):Palm(-1,V(.715f,.13f,.739f),V(-.075f,1,.045f));
        if(handgun){support=V(-.038f,-.029f,-.039f);hold=Palm(-1,V(.32f,.11f,1),V(1,.4f,0));}
        if(tube)support+=da;
        if(split)support=w.action+aq*(support-w.action);
        Vector3 item=w.feed;
        Quaternion spin=Quaternion.identity;
        float visible=1;
        switch(w.style){
            case ChangeStyle.Cylinder:
                item+=V(-.079f,-.012f,0)*open;
                spin=Q(0,0,45*(S(.01f,.14f,age)-1)+360*S(.32f,.69f,u));break;
            case ChangeStyle.Hinge:
                item=w.action+aq*(w.feed-w.action)+V(-.12f,-.12f,-.055f)*reach;
                spin=aq;visible=Span(.23f,.31f,.713f,.77f,u);break;
            case ChangeStyle.Tube:
                float pulse=Sin(PI*Clamp01((u-.3f)/.42f)*2);
                item+=V(-.104f,-.196f,-.02f)*reach+V(0,-.06f-.071f*pulse*pulse,-.018f);
                visible=Span(.25f,.37f,.636f,.72f,u);break;
            case ChangeStyle.Side:
                item+=V(-.162f,-.042f,0)*reach+V(-.026f,-.156f,-.102f)*exchange;
                spin=Q(0,5*reach,-22*reach);break;
            case ChangeStyle.Rocket:
                item+=V(-.32f,-.21f,-.165f)*(1-S(.44f,.755f,u));
                visible=rocketOut?S(.381f,.474f,u):1;
                if(!rocketOut)item=w.feed;
                break;
            default:
                bool curved=w.style==ChangeStyle.Curved, rear=w.style==ChangeStyle.Rear;
                item+=V(-.048f,-(w.style==ChangeStyle.Grip?.153f:.213f),curved?.062f:.025f)*reach;
                item+=V(-.16f,-.124f,rear?.02f:-.076f)*exchange;
                spin=Q((curved?26:-8)*reach,12*exchange,-16*exchange);
                break;
        }
        feed.SetLocalPositionAndRotation(item,spin);feed.localScale=Vector3.one*Max(.0001f,visible);
        Vector3 pickup=item+V(-.058f,-.041f,-.043f);
        // Hand off a separate mesh at the belt. The old magazine leaves play before the new one seats.
        bool external=!tube&&!split&&!revolver&&w.style!=ChangeStyle.Rocket;
        if(external){
            float draw=Span(.492f,.537f,.703f,.71f,u);
            Vector3 handle=V(-.071f,-.133f,-.026f);
            var inPos=item+handle*Span(.425f,.489f,.49f,.577f,u);
            float old=1-S(.46f,.505f,u);
            float seated=S(.701f,.708f,u);
            feed.localScale=Vector3.one*Max(.0001f,old+seated);
            feed.localPosition=item+V(.044f,-.129f,.015f)*Span(.418f,.508f,.516f,.63f,u);
            spare.SetLocalPositionAndRotation(inPos,spin);
            spare.localScale=Vector3.one*Max(.0001f,draw);
            pickup+=V(-.021f,-.049f,.006f)*Span(.43f,.50f,.53f,.59f,u);
        }else if(revolver){
            float load=Span(.37f,.46f,.60f,.668f,u);
            Vector3 tool=item+V(-.076f,-.154f,-.093f)*Span(.315f,.425f,.435f,.586f,u)+V(0,0,-.055f);
            spare.SetLocalPositionAndRotation(tool,Quaternion.identity);
            spare.localScale=Vector3.one*Max(.0001f,load*.74f);
            pickup=tool+V(-.053f,-.036f,-.029f);
        }else{spare.localScale=Vector3.one*.0001f;spare.localPosition=w.feed;spare.localRotation=Quaternion.identity;}
        if(w.style==ChangeStyle.Rocket)pickup=Vector3.Lerp(V(-.175f,-.19f,.203f),V(-.058f,.025f,.396f),S(.438f,.716f,u));
        var wrist=Vector3.Lerp(support,pickup,take);
        wrist+=V(-.06f,-.064f,.014f)*(4*take*(1-take));
        var lRot=Quaternion.Slerp(hold,Palm(-1,V(.39f,.50f,.82f),V(1,.28f,.05f)),take);
        // Keep the main grip fixed while bringing both contact targets into the shoulder reach envelope.
        var left=transform.InverseTransformPoint(rig.Joint(10).position);
        for(int pass=0;pass<3;pass++){
            var err=pos+rot*restRight-shoulder;
            pos+=Vector3.ClampMagnitude(err,.551f)-err;
            err=pos+rot*wrist-left;
            Vector3 correction=Vector3.ClampMagnitude(err,.551f)-err;
            // Keep the butt seated. Move the support contact along the rigid fore-end first.
            if(seatedStock>0 && take<1){
                Vector3 dir=rot*Vector3.forward;
                float along=Vector3.Dot(dir,err);
                float permitted=Sqrt(Max(0,.545f*.545f-(err.sqrMagnitude-along*along)));
                float minZ=w.verticalGrip?.105f:.094f;
                float retreat=Min(Max(0,wrist.z-minZ),Max(0,along-permitted))*seatedStock*(1-take);
                wrist.z-=retreat;
                err=pos+rot*wrist-left;
                correction=Vector3.ClampMagnitude(err,.551f)-err;
            }
            pos+=correction;
        }
        model.SetLocalPositionAndRotation(pos,rot);
        MaxGripError=0;
        Arm(1,pos+rot*restRight,rot*rightRot,.925f,Span(0,.02f,.08f,.18f,age),aimed);
        Arm(-1,pos+rot*wrist,rot*lRot,Lerp(handgun?.85f:w.verticalGrip?.9f:.74f,.79f,take)-.42f*4*take*(1-take),0,0);
        flash.localScale=Vector3.one*(showFlash?Max(.0001f,(1-S(.013f,.057f,age))*(launcher?1.54f:handgun?.57f:1f)):.0001f);
    }
 }
}
