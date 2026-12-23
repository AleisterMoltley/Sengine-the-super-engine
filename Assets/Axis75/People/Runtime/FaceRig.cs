using UnityEngine;
using static UnityEngine.Mathf;
namespace Axis75
{
    public enum SpeechShape { Rest, MBP, AA, EE, IH, OH, OO, FV, L, S }
    /// <summary>Overrides the eye and jaw pose after skeletal animation. The caller supplies speech timing.</summary>
    [DisallowMultipleComponent,DefaultExecutionOrder(120)]
    public sealed class FaceRig:MonoBehaviour
    {
        public Transform gazeTarget;
        [Range(-32,32)] public float yaw;
        [Range(-21,21)] public float pitch;
        [Range(0,1)] public float blinkLeft,blinkRight,squint,pupil=.25f;
        [Range(0,1)] public float open,smile,frown,round,wide,tongue,browLeft,browRight,browDown,puff,flare;
        public SpeechShape viseme;
        [Range(0,1)] public float voice=1;
        public bool automatic=true,autoblink=true,saccades=true;
        [Range(0,1)] public float softness;
        [SerializeField,HideInInspector] Transform head,left,right,jaw;
        [SerializeField,HideInInspector] SkinnedMeshRenderer skin;
        [SerializeField,HideInInspector] bool human;
        [SerializeField,HideInInspector] AxisRig axis;
        [SerializeField,HideInInspector] Animals.AnimalRig animal;
        float age,blinkTime,nextBlink;float speechOpen,speechRound,speechWide,press,lick;
        float lx,rx,ly,ry;
        int[] channels;
        static readonly string[] keys={"LidHalfL","BlinkL","LidHalfR","BlinkR","Pupil","Smile","Frown","Round","Wide","Tongue","BrowL","BrowR","BrowDown","Puff","Nose","Press","SoftFace"};
        public SkinnedMeshRenderer Skin=>skin;
        public bool IsHuman=>human;
        public void Setup(SkinnedMeshRenderer renderer,Transform skull,Transform eyeL,Transform eyeR,Transform lowerJaw,bool person){
            skin=renderer;head=skull;left=eyeL;right=eyeR;jaw=lowerJaw;human=person;
            axis=GetComponent<AxisRig>();animal=GetComponent<Animals.AnimalRig>();
            channels=null;ResetMotion();
        }
        public void ResetMotion(){
            age=blinkTime=0;nextBlink=1.38f;lx=rx=ly=ry=0;
            speechOpen=speechRound=speechWide=press=lick=0;
        }
        void LateUpdate(){if(automatic)Step(Time.deltaTime);}
        void Apply(int key,float w){int idx=channels[key];if(idx>=0)skin.SetBlendShapeWeight(idx,Clamp01(w)*100);}
        void Lid(int key,float w){w=Clamp01(w);float top=InverseLerp(.55f,1,w);Apply(key,Min(w/.55f,1-top));Apply(key+1,top);}
        void Track(Transform eye,float dt,ref float x,ref float y,float jitter,float vertical){
            var goal=gazeTarget?gazeTarget:(axis?axis.lookAt:animal?animal.lookAt:null);
            float a=yaw,b=pitch;
            if(goal){
                var d=head.InverseTransformDirection(goal.position-eye.position);
                a+=Atan2(d.x,d.z)*Rad2Deg;
                b-=Atan2(d.y,Sqrt(d.x*d.x+d.z*d.z))*Rad2Deg;
            }
            float factor=1-Exp(-Max(dt,0)*26);
            float lim=human?29:22;
            x=MoveTowards(x,Lerp(x,Clamp(a+jitter,-lim,lim),factor),420*dt);
            y=MoveTowards(y,Lerp(y,Clamp(b+vertical,-20,21),factor),320*dt);
            eye.localRotation=Quaternion.Euler(y,x,0);eye.localScale=Vector3.one;
        }
        public void Step(float dt){
            if(!skin||!skin.sharedMesh||!left)return;
            if(channels==null){channels=new int[keys.Length];for(int i=0;i<keys.Length;i++)channels[i]=skin.sharedMesh.GetBlendShapeIndex(keys[i]);}
            dt=Clamp(dt,0,.1f);age+=dt;
            float jitter=0,vertical=0;
            if(saccades){
                float k=Floor(age*2.39f+.17f*Sin(age*3));
                jitter=.67f*Sin(k*7.9f)+.115f*Sin(age*13);vertical=.52f*Cos(k*9.1f)+.08f*Sin(age*14);
            }
            Track(left,dt,ref lx,ref ly,jitter,vertical);Track(right,dt,ref rx,ref ry,jitter,vertical);
            if(age>=nextBlink){blinkTime=age;nextBlink=age+2.35f+1.6f*Abs(Sin(age*5.7f));}
            float elapsed=age-blinkTime;
            float blink=!autoblink||blinkTime<=0?0:elapsed<.075f?SmoothStep(0,1,elapsed/.075f):1-SmoothStep(0,1,(elapsed-.095f)/.137f);
            float narrows=squint*.68f+smile*.083f;
            Lid(0,Max(blink,blinkLeft)+narrows+Max(0,ly)*.008f);Lid(2,Max(blink,blinkRight)+narrows+Max(0,ry)*.008f);
            float o=0,r=0,w=0,p=0,l=0;
            if(human)switch(viseme){
                case SpeechShape.MBP:p=1;break;
                case SpeechShape.AA:o=.85f;w=.22f;break;
                case SpeechShape.EE:o=.23f;w=.93f;break;
                case SpeechShape.IH:o=.41f;w=.5f;break;
                case SpeechShape.OH:o=.69f;r=.78f;break;
                case SpeechShape.OO:o=.32f;r=1;break;
                case SpeechShape.FV:o=.085f;p=.52f;break;
                case SpeechShape.L:o=.45f;l=.76f;break;
                case SpeechShape.S:o=.15f;w=.44f;break;
            }
            float fade=1-Exp(-31*dt);
            speechOpen=Lerp(speechOpen,o*voice,fade);speechRound=Lerp(speechRound,r*voice,fade);speechWide=Lerp(speechWide,w*voice,fade);
            press=Lerp(press,p*voice,fade);lick=Lerp(lick,l*voice,fade);
            float baseOpen=axis?axis.jawOpen:animal?animal.jaw:0;
            float amount=Clamp01(Max(Max(open,baseOpen),speechOpen));
            jaw.localRotation=Quaternion.Euler((human?22f:27f)*amount,0,0);
            Apply(4,pupil);Apply(5,smile);Apply(6,frown);Apply(7,Max(round,speechRound));Apply(8,Max(wide,speechWide));
            Apply(9,Max(tongue,lick)*Clamp01(3*amount));Apply(10,browLeft);Apply(11,browRight);Apply(12,browDown);
            Apply(13,puff);Apply(14,flare);Apply(15,press);Apply(16,softness);
        }
    }
}
