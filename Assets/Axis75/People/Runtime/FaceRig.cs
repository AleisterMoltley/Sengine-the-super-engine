using UnityEngine;
using static UnityEngine.Mathf;
namespace Axis75
{
    public enum SpeechShape { Rest, MBP, AA, EE, IH, OH, OO, FV, L, S, TDN, KG, R }
    /// <summary>Overrides the eye and jaw pose after skeletal animation. The caller supplies speech timing.</summary>
    [DisallowMultipleComponent,DefaultExecutionOrder(120)]
    public sealed partial class FaceRig:MonoBehaviour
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
        const int HeadStart=58;
        float dorsum,retract,lipsApart;
        Vector3 jawRest;
        float lx,rx,ly,ry;
        int[] channels;
        static readonly string[] keys={"LidHalfL","BlinkL","LidHalfR","BlinkR","Pupil","Smile","Frown","Round","Wide","Tongue","BrowL","BrowR","BrowDown","Puff","Nose","Press","SoftFace",
            "InnerL","InnerR","OuterL","OuterR","KnitL","KnitR","EyeWideL","EyeWideR",
            "LiftL","LiftR","DropL","DropR","DimpleL","DimpleR","CheekL","CheekR",
            "UpperLip","LowerLip","SneerL","SneerR","Chin","Stretch","Purse","Crease",
            "TipUp","TipDown","TipL","TipR","LowOuterL","LowOuterR","NarrowNose","TongueRaise","TonguePass","TongueMid","TongueReach",
            "TongueBody","TongueCup","TongueBack","TongueCurl","VoiceFloor","DeepCheek",
            "JawBroad","JawFine","JawAngle","JawRound","MalarWide","MalarFine",
            "CheekFull","CheekLean","ChinLong","ChinShort","ChinWide","ChinFine",
            "ChinOut","ChinIn","BridgeHigh","BridgeLow","NoseBroad","NoseFine",
            "LipFull","LipFine","ArchHigh","ArchLow","TempleWide","TempleFine"};
        Mesh boundFace;
        public SkinnedMeshRenderer Skin=>skin;
        public bool IsHuman=>human;
        public void Setup(SkinnedMeshRenderer renderer,Transform skull,Transform eyeL,Transform eyeR,Transform lowerJaw,bool person){
            skin=renderer;head=skull;left=eyeL;right=eyeR;jaw=lowerJaw;human=person;
            axis=GetComponent<AxisRig>();animal=GetComponent<Animals.AnimalRig>();
            channels=null;ResetMotion();
        }
        public void ResetMotion(){
            ResetExpression();
            age=blinkTime=0;nextBlink=1.38f;lx=rx=ly=ry=0;
            dorsum=retract=lipsApart=0;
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
            if(seekEyes){
                x=Clamp(a+jitter,human?-29:-22,human?29:22);y=Clamp(b+vertical,-20,21);
            }
            float factor=1-Exp(-Max(dt,0)*26);
            float lim=human?29:22;
            x=MoveTowards(x,Lerp(x,Clamp(a+jitter,-lim,lim),factor),420*dt);
            y=MoveTowards(y,Lerp(y,Clamp(b+vertical,-20,21),factor),320*dt);
            eye.localRotation=Quaternion.Euler(y,x,0);eye.localScale=Vector3.one;
        }
        public void Step(float dt){
            if(!skin||!skin.sharedMesh||!left)return;
            if(channels==null||boundFace!=skin.sharedMesh){
                boundFace=skin.sharedMesh;
                if(human){
                    var bind=boundFace.bindposes;
                    jawRest=bind.Length>6&&jaw.parent==head
                        ?bind[5].MultiplyPoint3x4(bind[6].inverse.MultiplyPoint3x4(Vector3.zero))
                        :jaw.localPosition;
                }
                channels=new int[human?keys.Length:17];
                for(int i=0;i<channels.Length;i++)channels[i]=boundFace.GetBlendShapeIndex(keys[i]);
            }
            dt=Clamp(dt,0,.1f);age+=dt;
            float jitter=0,vertical=0;
            if(saccades){
                float k=Floor(age*2.39f+.17f*Sin(age*3));
                jitter=.67f*Sin(k*7.9f)+.115f*Sin(age*13);vertical=.52f*Cos(k*9.1f)+.08f*Sin(age*14);
            }
            FacePose face=human?AdvanceExpression(dt):default;
            if(!gazeTarget&&!(axis&&axis.lookAt)){jitter+=face.yaw;vertical+=face.pitch;}
            Track(left,dt,ref lx,ref ly,jitter,vertical);Track(right,dt,ref rx,ref ry,jitter,vertical);
            if(age>=nextBlink){blinkTime=age;nextBlink=age+2.35f+1.6f*Abs(Sin(age*5.7f));}
            float elapsed=age-blinkTime;
            float blink=!autoblink||blinkTime<=0?0:elapsed<.075f?SmoothStep(0,1,elapsed/.075f):1-SmoothStep(0,1,(elapsed-.095f)/.137f);
            float narrows=squint*.68f+smile*.083f;
            float lClose=Max(blink,blinkLeft)+narrows+Max(0,ly)*.008f;
            float rClose=Max(blink,blinkRight)+narrows+Max(0,ry)*.008f;
            Lid(0,Max(lClose,-face.eyeL));Lid(2,Max(rClose,-face.eyeR));
            float o=0,r=0,w=0,p=0,l=0,body=0,back=0,part=0;
            if(human){
                // Dialogue uses less jaw excursion. The lips still part for
                // vowels with a high tongue. The teeth stay together for MBP.
                float q=Clamp01(dialogue);
                switch(viseme){
                    case SpeechShape.MBP:p=1;break;
                    case SpeechShape.AA:o=Lerp(.85f,.363f,q);w=.2f;part=.075f;break;
                    case SpeechShape.EE:o=Lerp(.23f,.029f,q);w=Lerp(.93f,.58f,q);body=.90f;l=.26f;part=.65f;break;
                    case SpeechShape.IH:o=Lerp(.41f,.192f,q);w=.38f;body=.45f;l=.28f;part=.39f;break;
                    case SpeechShape.OH:o=Lerp(.69f,.196f,q);r=Lerp(.78f,.62f,q);back=.95f;part=.37f;break;
                    case SpeechShape.OO:o=Lerp(.32f,.109f,q);r=Lerp(1,.80f,q);body=.43f;back=.96f;part=.42f;break;
                    case SpeechShape.FV:o=.085f;p=.52f;part=.24f;break;
                    case SpeechShape.L:o=Lerp(.45f,.194f,q);l=1;body=.26f;back=.39f;part=.37f;break;
                    case SpeechShape.S:o=Lerp(.15f,.023f,q);w=.31f;body=.32f;l=.43f;part=.63f;break;
                    case SpeechShape.TDN:o=.097f;l=.84f;body=.31f;part=.32f;break;
                    case SpeechShape.KG:o=.189f;body=1;back=.25f;part=.29f;break;
                    case SpeechShape.R:o=.235f;body=.67f;l=.26f;back=.46f;part=.21f;r=.33f;break;
                }
            }
            float fade=1-Exp(-42*dt);
            float volume=Clamp01(voice);
            speechOpen=Lerp(speechOpen,o*volume,fade);speechRound=Lerp(speechRound,r*volume,fade);speechWide=Lerp(speechWide,w*volume,fade);
            press=Lerp(press,p*volume,1-Exp(-58*dt));lick=Lerp(lick,l*volume,fade);
            dorsum=Lerp(dorsum,body*volume,fade);retract=Lerp(retract,back*volume,fade);
            lipsApart=Lerp(lipsApart,part*volume,1-Exp(-61*dt));
            float baseOpen=axis?axis.jawOpen:animal?animal.jaw:0;
            float closure=1-press;
            float extension=Max(tongue,face.tongue)*closure;
            float aperture=Max(face.open,human?.7f*SmoothStep(0,1,Clamp01(extension/.20f)):0);
            float amount=Clamp01(Max(Max(open,baseOpen),Max(speechOpen,closure*aperture)));
            // The rig hinge sits well forward of the condyle. Compensate
            // in head space for the short lever only in extreme opening.
            float travel=human?Clamp01(face.jawTravel)*amount:0;
            if(human)jaw.localPosition=jawRest+new Vector3(0,-.0158f,.0042f)*travel;
            jaw.localRotation=Quaternion.Euler((human?22f:27f)*amount+4.4f*travel,5.1f*face.jawSide,0);
            Apply(4,pupil);Apply(5,smile);Apply(6,frown);Apply(7,Max(round,speechRound));Apply(8,Max(wide,speechWide));
            // A speech L raises the tongue within the teeth. Protrusion is a separate gesture.
            if(human){
                float reach=InverseLerp(.2f,1,extension);
                float lift=Min(Clamp01(extension/.2f),InverseLerp(.18f,.57f,amount));
                float a=InverseLerp(0,.24f,reach),b=InverseLerp(.24f,.52f,reach),
                    c=InverseLerp(.52f,.78f,reach),d=InverseLerp(.78f,1,reach);
                Apply(48,(1-a)*lift);Apply(49,(a-b)*lift);Apply(50,(b-c)*lift);
                Apply(51,(c-d)*lift);Apply(9,d*lift);
            }else Apply(9,Max(tongue,lick)*Clamp01(3*amount));
            Apply(10,browLeft);Apply(11,browRight);Apply(12,browDown);
            Apply(13,Max(puff,face.puff));Apply(14,Max(flare,face.flare));Apply(15,Max(press,face.press));Apply(16,softness);
            if(!human)return;
            Apply(17,face.innerL);Apply(18,face.innerR);
            Apply(19,face.outerL);Apply(20,face.outerR);
            Apply(21,-face.innerL);Apply(22,-face.innerR);
            Apply(23,face.eyeL*(1-Clamp01(lClose)));Apply(24,face.eyeR*(1-Clamp01(rClose)));
            Apply(25,face.cornerL);Apply(26,face.cornerR);
            Apply(27,-face.cornerL);Apply(28,-face.cornerR);
            Apply(29,face.dimpleL);Apply(30,face.dimpleR);
            Apply(31,Max(smile,face.cheekL));Apply(32,Max(smile,face.cheekR));
            Apply(33,Max(face.upper,lipsApart)*closure);Apply(34,Max(face.lower,.87f*lipsApart)*closure);
            Apply(35,face.sneerL*closure);Apply(36,face.sneerR*closure);
            Apply(37,face.chin);Apply(38,face.width*(1-speechRound));Apply(39,-face.width*(1-speechWide));
            Apply(40,Max(Abs(face.innerL),Abs(face.innerR)));
            float free=SmoothStep(0,1,InverseLerp(.595f,.706f,extension))*closure;
            Apply(41,face.tip*free);Apply(42,-face.tip*free);
            Apply(43,-face.side*free);Apply(44,face.side*free);
            Apply(45,-face.outerL);Apply(46,-face.outerR);
            Apply(47,-face.flare);
            float speech=1-SmoothStep(0,1,InverseLerp(.01f,.18f,extension));
            Apply(52,dorsum*speech);Apply(53,lick*speech);Apply(54,retract*speech);
            Apply(55,face.curl*free);
            Apply(56,travel*speech);Apply(57,travel);
            ApplyHead();
        }
    }
}
