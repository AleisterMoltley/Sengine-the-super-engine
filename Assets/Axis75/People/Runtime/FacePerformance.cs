using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75
{
    // Acting directions, not an emotion detector. L and R use the rig's local sides.
    public enum Expression {
        Neutral, Joy, Delight, Laugh, Relief, Contentment, Affection, Pride, Amusement, Gratitude, Hope, Awe,
        Surprise, Startle, Fear, Panic, Anxiety, Worry, Sadness, Grief, Sob, LowMood, Disappointment,
        Loneliness, Shame, Guilt, Embarrassment, Anger, Rage, Frustration, Irritation, Disgust, Contempt,
        Envy, Jealousy, Suspicion, Doubt, Confusion, Curiosity, Concentration, Determination, Boredom,
        Exhaustion, Pain, Strain, Compassion, Smirk, WinkLeft, WinkRight, Blink, Squint, WideEyes, RaisedBrow,
        Scream, Shout, Gasp, TongueOut, TongueLeft, TongueRight, LipLick, Kiss, Whistle, PuffCheeks,
        Clench, Yawn, Sneeze, Cough, Chew, Swallow
    }

    /// <summary>Normalized actions. Signed pairs range from -1 to +1, gaze is in degrees.</summary>
    [System.Serializable]
    public struct FacePose {
        [Range(-1,1)] public float innerL,innerR,outerL,outerR,eyeL,eyeR,cornerL,cornerR,width,tip,side,jawSide,flare;
        [Range(0,1)] public float open,cheekL,cheekR,upper,lower,press,chin,sneerL,sneerR,dimpleL,dimpleR,puff,tongue,jawTravel,curl;
        [Range(-28,28)] public float yaw;
        [Range(-20,20)] public float pitch;

        public static FacePose Lerp(FacePose a,FacePose b,float weight){
            float w=Clamp01(weight);
            float F(float x,float y)=>x+(y-x)*w;
            return new FacePose{
                innerL=F(a.innerL,b.innerL),innerR=F(a.innerR,b.innerR),outerL=F(a.outerL,b.outerL),
                outerR=F(a.outerR,b.outerR),eyeL=F(a.eyeL,b.eyeL),eyeR=F(a.eyeR,b.eyeR),
                cornerL=F(a.cornerL,b.cornerL),cornerR=F(a.cornerR,b.cornerR),width=F(a.width,b.width),
                tip=F(a.tip,b.tip),side=F(a.side,b.side),jawSide=F(a.jawSide,b.jawSide),
                open=F(a.open,b.open),cheekL=F(a.cheekL,b.cheekL),cheekR=F(a.cheekR,b.cheekR),
                upper=F(a.upper,b.upper),lower=F(a.lower,b.lower),press=F(a.press,b.press),
                chin=F(a.chin,b.chin),flare=F(a.flare,b.flare),sneerL=F(a.sneerL,b.sneerL),
                sneerR=F(a.sneerR,b.sneerR),dimpleL=F(a.dimpleL,b.dimpleL),dimpleR=F(a.dimpleR,b.dimpleR),
                puff=F(a.puff,b.puff),tongue=F(a.tongue,b.tongue),
                jawTravel=F(a.jawTravel,b.jawTravel),curl=F(a.curl,b.curl),yaw=F(a.yaw,b.yaw),
                pitch=F(a.pitch,b.pitch),
            };
        }

        // Head-stabilized frontal distances in millimetres, normalized to 64 mm
        // between the eye centers. Supply changes from rest except for lip gap.
        public static FacePose FromTracking(Vector2 inside,Vector2 outside,Vector2 apertures,
            Vector2 corners,float span,float lipGap,float nostrilSpan=0){
            float Brow(float mm)=>Clamp(mm/(mm<0?6:9),-1,1);
            float Outer(float mm,float inner){float d=mm+4*Max(0,-Brow(inner));return Clamp(d/(d<0?5.6f:8),-1,1);}
            float Eye(float mm)=>Clamp(mm/(mm<0?9.07f:3.62f),-1,1);
            // The jaw hinge is behind the lip. Invert the projected lip gap,
            // then subtract vertical corner motion due solely to the hinge.
            float width=0,angle=0,x=0,y=0,open=0;
            for(int i=0;i<3;i++){
                float purse=Max(0,-width);
                float radius=52.94f+5.6f*purse;
                float height=Clamp(lipGap+.54f,.54f,29);
                angle=Clamp(Asin(Clamp((height+11.1f)/Sqrt(radius*radius+123.21f),0,1))
                    -Atan2(11.1f,radius),0,22*Deg2Rad);
                open=angle*Rad2Deg/22;
                float correction=(.5f*radius-.53f*(39.1f+3.4f*purse))*Sin(angle)-.49f*(1-Cos(angle));
                float Corner(float mm){
                    float dy=mm-correction;
                    return Clamp(dy/((dy<0?5.56f:7.7f)*(1-.53f*(1-Cos(angle)))+(dy<0?-.38f:.99f)*Sin(angle)),-1,1);
                }
                x=Corner(corners.x);y=Corner(corners.y);
                float spanLeft=span-4.34f*(Max(0,x)+Max(0,y))+.65f*(Max(0,-x)+Max(0,-y));
                width=Clamp(spanLeft/(spanLeft<0?15.84f:19.79f),-1,1);
            }
            return new FacePose{
                innerL=Brow(inside.x),innerR=Brow(inside.y),
                outerL=Outer(outside.x,inside.x),
                outerR=Outer(outside.y,inside.y),
                eyeL=Eye(apertures.x),eyeR=Eye(apertures.y),
                cornerL=x,cornerR=y,cheekL=Clamp01(x),cheekR=Clamp01(y),
                width=width,
                open=open,flare=Clamp((nostrilSpan-.065f*span+.01f*(corners.x+corners.y))/6f,-1,1)
            };
        }
    }

    public sealed partial class FaceRig {
        [Header("Human expression")]
        public Expression expression;
        [Range(0,1)] public float intensity=1;
        [Min(.05f)] public float duration=2.4f;
        public bool holdExpression,loopExpression;
        [Tooltip("Scream eye recovery. Zero sustains a squint. One reopens the eyes after the attack.")]
        [Range(0,1)] public float screamEyeRecovery;
        [Tooltip("Blend towards a restrained speaking performance. Drive speech separately via viseme.")]
        [Range(0,1)] public float dialogue;
        [ContextMenu("Replay human expression")]
        public void ReplayExpression(){StartExpression();}
        [Tooltip("Additional controls or an external motion capture pose.")]
        public FacePose performance;
        [Range(0,1)] public float performanceWeight;
        public FacePose CurrentPose {get;private set;}
        Expression active;
        FacePose outgoing,animated;
        float elapsed,transition;
        bool playing,seekEyes;

        public void PlayExpression(Expression next,float seconds=2.4f,float strength=1,bool hold=false){
            expression=next;duration=Max(seconds,.05f);intensity=Clamp01(strength);holdExpression=hold;
            StartExpression();
        }
        void StartExpression(){
            outgoing=animated;transition=elapsed=0;active=expression;playing=true;
        }
        void ResetExpression(){
            playing=false;transition=elapsed=0;active=Expression.Neutral;
            outgoing=animated=CurrentPose=default;
        }
        public void SampleExpression(Expression value,float phase,float strength=1){
            expression=active=value;intensity=Clamp01(strength);
            elapsed=Max(.05f,duration)*Clamp01(phase);transition=1;playing=true;
            seekEyes=true;
            try{Step(0);}finally{seekEyes=false;}
        }
        FacePose AdvanceExpression(float dt){
            if(!playing||active!=expression)StartExpression();
            elapsed+=dt;transition+=dt;
            float phase=elapsed/Max(.05f,duration);
            if(!seekEyes){
                if(holdExpression)phase=Min(.54f,phase);
                else if(loopExpression)phase=Repeat(phase,1);
            }
            phase=Clamp01(phase);
            var pose=EvaluateExpression(active,phase,intensity,dialogue);
            if(active==Expression.Scream){
                float release=SmoothStep(0,1,InverseLerp(.21f,.4f,phase))*Clamp01(screamEyeRecovery);
                pose.eyeL*=1-.92f*release;pose.eyeR*=1-.81f*release;
                pose.innerL*=1-.74f*release;pose.innerR*=1-.61f*release;
            }
            animated=FacePose.Lerp(outgoing,pose,SmoothStep(0,1,transition/Min(.17f,Max(.05f,duration)*.23f)));
            CurrentPose=FacePose.Lerp(animated,performance,performanceWeight);
            return CurrentPose;
        }
        public static FacePose EvaluateExpression(Expression e,float phase,float strength=1,float dialogue=0){
            if(e==Expression.Neutral||phase<=0||phase>=1||strength<=0)return default;
            float t=Clamp01(phase);
            float Rise(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
            float Pulse(float a,float b,float c,float d)=>Rise(a,b)*(1-Rise(c,d));
            float Beat(float frequency)=>.5f+.5f*Cos((t-.54f)*frequency*PI*2);
            bool quick=e==Expression.Startle||e==Expression.Gasp||e==Expression.Surprise||e==Expression.Sneeze;
            bool slow=e==Expression.LowMood||e==Expression.Grief||e==Expression.Loneliness||e==Expression.Exhaustion;
            float onset=quick?.14f:slow?.47f:.32f;
            float brow=Pulse(0,onset*.78f,.58f,.94f);
            float eyes=Pulse(.012f,onset*.91f,.65f,.96f);
            float mouth=Pulse(.052f,onset+.044f,.70f,1);
            float gaze=Pulse(0,onset*.62f,.72f,.98f);
            float tongue=Pulse(.214f,.51f,.568f,.804f);
            var p=new FacePose();
            void Brows(float inner,float outer){p.innerL=p.innerR=inner;p.outerL=p.outerR=outer;}
            void Eyes(float aperture){p.eyeL=p.eyeR=aperture;}
            void Look(float x,float y){p.yaw=x;p.pitch=y;}
            void Lips(float corners,float jaw=0,float stretch=0){
                p.cornerL=p.cornerR=corners;p.open=jaw;p.width=stretch;
            }
            void Cheeks(float amount){p.cheekL=p.cheekR=amount;}
            switch(e){
                case Expression.Joy:
                    Brows(.18f,.18f);Eyes(-.20f);Cheeks(.76f);Lips(.84f,.34f,.23f);p.upper=.32f;break;
                case Expression.Delight:
                    Brows(.49f,.65f);Eyes(.22f);Cheeks(.95f);Lips(.90f,.62f,.24f);p.upper=.49f;p.flare=.35f;break;
                case Expression.Laugh:
                    Brows(.23f,.10f);Eyes(-.4f-.43f*Beat(3));Cheeks(1);Lips(.96f,.54f+.36f*Beat(5.2f),.21f);
                    p.upper=.48f;p.lower=.35f;p.flare=.58f;break;
                case Expression.Relief:
                    Brows(.34f,.04f);Eyes(-Pulse(.1f,.26f,.48f,.78f));Lips(.29f,.31f*(1-Rise(.45f,.77f)),-.24f);Look(0,7);break;
                case Expression.Contentment: Eyes(-.18f);Lips(.39f);Cheeks(.29f);p.press=.17f;break;
                case Expression.Affection: Brows(.22f,.06f);Eyes(-.12f);Cheeks(.43f);Lips(.5f,.07f);p.cornerR=.62f;Look(4,-4);break;
                case Expression.Pride: Brows(.05f,.24f);Eyes(-.19f);Lips(.36f);p.dimpleR=.61f;Look(0,4);break;
                case Expression.Amusement: Brows(.27f,.28f);Eyes(-.29f);Cheeks(.62f);Lips(.68f,.03f);p.press=.24f;p.outerR=.6f;break;
                case Expression.Gratitude: Brows(.44f,.13f);Eyes(-.37f);Cheeks(.52f);Lips(.52f,.09f);Look(0,6);break;
                case Expression.Hope: Brows(.47f,.24f);Eyes(.26f);Lips(.27f,.15f);Look(-5,-8);break;
                case Expression.Awe: Brows(.69f,.56f);Eyes(.55f);Lips(.13f,.61f,-.21f);Look(6,-11);break;
                case Expression.Surprise: Brows(.88f,.95f);Eyes(.91f);Lips(0,.74f,-.36f);break;
                case Expression.Startle: Brows(.74f,.79f);Eyes(.75f-1.75f*Pulse(.01f,.06f,.095f,.18f));Lips(-.12f,.4f);Look(-9,-2);break;
                case Expression.Fear: Brows(.76f,.29f);Eyes(.87f);Lips(-.43f,.45f,.36f);p.lower=.38f;p.flare=.45f;break;
                case Expression.Panic: Brows(.86f,.42f);Eyes(1);Lips(-.47f,.65f+.2f*Beat(3),.54f);p.upper=.29f;p.flare=.82f;Look(12-24*Rise(.34f,.42f),-4);break;
                case Expression.Anxiety: Brows(.43f,.14f);Eyes(.23f);Lips(-.3f,.03f,.25f);p.chin=.3f;p.press=.44f;Look(-10+18*Rise(.5f,.57f),3);break;
                case Expression.Worry: Brows(.65f,.04f);Eyes(.05f);Lips(-.35f,.13f);p.chin=.4f;Look(3,5);break;
                case Expression.Sadness: Brows(.71f,-.29f);Eyes(-.19f);Lips(-.86f,.04f);p.chin=.52f;Look(-3,6);break;
                case Expression.Grief: Brows(.82f,-.27f);Eyes(-.48f-.48f*Pulse(.36f,.5f,.63f,.78f));Lips(-.93f,.28f,.22f);p.chin=.69f;Look(0,9);break;
                case Expression.Sob:
                    Brows(.83f,-.32f);Eyes(-.69f-.3f*Beat(2.6f));Cheeks(.59f);Lips(-.96f,.21f+.34f*Beat(3.7f),.34f);
                    p.chin=.68f+.24f*Beat(11);p.flare=.74f;p.upper=.26f;Look(1,8);break;
                case Expression.LowMood: Brows(.15f,-.17f);Eyes(-.34f);Lips(-.30f,.02f);Look(-5,12);break;
                case Expression.Disappointment: Brows(.29f,0);Eyes(-.29f);Lips(-.52f);p.press=.54f;p.chin=.46f;Look(0,9);break;
                case Expression.Loneliness: Brows(.27f,.03f);Eyes(-.18f);Lips(-.36f,.14f);Look(16,9);break;
                case Expression.Shame: Brows(.36f,0);Eyes(-.51f);Lips(-.32f);p.press=.58f;Look(10,18);break;
                case Expression.Guilt: Brows(.5f,0);Eyes(-.12f);Lips(-.42f,.04f,-.2f);p.chin=.3f;Look(-12,10);break;
                case Expression.Embarrassment: Brows(.21f,.14f);Eyes(-.25f);Lips(.28f);Cheeks(.42f);p.cornerL=.53f;p.press=.4f;Look(14,12);break;
                case Expression.Anger: Brows(-.85f,0);Eyes(-.13f);Lips(-.35f,0,.13f);p.flare=.76f;p.press=.72f;p.chin=.28f;break;
                case Expression.Rage: Brows(-1,0);Eyes(.25f);Lips(-.48f,.42f,.41f);p.sneerL=p.sneerR=.75f;p.upper=.62f;p.lower=.68f;p.flare=1;break;
                case Expression.Frustration: Brows(-.66f,0);Eyes(-.48f);Lips(-.49f,0,.36f);p.press=.67f;p.jawSide=.68f;Look(5,-6);break;
                case Expression.Irritation: Brows(-.54f,0);Eyes(-.21f);Lips(-.26f);p.innerR=-.19f;p.press=.51f;Look(-8,2);break;
                case Expression.Disgust: Brows(-.68f,0);Eyes(-.32f);Cheeks(.34f);Lips(-.46f,.23f);
                    p.sneerL=1;p.sneerR=.66f;p.upper=.73f;p.chin=.61f;p.flare=.48f;break;
                case Expression.Contempt: Brows(-.14f,.02f);Eyes(-.16f);p.dimpleL=.91f;p.cornerL=.55f;p.sneerL=.52f;p.outerR=.47f;Look(9,0);break;
                case Expression.Envy: Brows(-.32f,0);Eyes(-.3f);Lips(-.21f);p.dimpleR=.44f;p.press=.51f;Look(14,-2);break;
                case Expression.Jealousy: Brows(-.5f,0);Eyes(-.22f);Lips(-.39f,0,.18f);p.sneerR=.46f;Look(-13,0);break;
                case Expression.Suspicion: Brows(-.59f,0);Eyes(-.26f);p.eyeR=-.43f;p.innerL=.05f;p.outerL=.41f;p.press=.41f;Look(11,0);break;
                case Expression.Doubt: Brows(-.28f,0);p.outerR=.87f;p.innerR=.23f;p.eyeL=-.28f;Lips(-.2f,0,-.17f);p.jawSide=-.65f;break;
                case Expression.Confusion: Brows(-.4f,0);p.outerL=.75f;p.innerL=.32f;p.eyeR=-.28f;Lips(-.18f,.19f);Look(4,-3);break;
                case Expression.Curiosity: Brows(.28f,.48f);p.outerR=.79f;Eyes(.42f);Lips(.13f,.17f);Look(-7,-3);break;
                case Expression.Concentration: Brows(-.43f,0);Eyes(-.14f);Lips(0,0,-.15f);p.press=.43f;Look(0,5);break;
                case Expression.Determination: Brows(-.64f,0);Eyes(-.24f);Lips(-.08f,0,.18f);p.press=.77f;p.chin=.41f;p.flare=.24f;break;
                case Expression.Boredom: Eyes(-.4f);Lips(-.19f,.11f);Look(13,-8);break;
                case Expression.Exhaustion: Brows(.17f,0);Eyes(-.48f-.45f*Pulse(.42f,.54f,.6f,.68f));Lips(-.13f,.19f+.08f*Beat(1.6f));Look(2,11);break;
                case Expression.Pain: Brows(-.82f,0);Eyes(-.88f);Cheeks(.79f);Lips(-.64f,.35f,.37f);p.upper=.67f;p.sneerL=.56f;p.sneerR=.5f;break;
                case Expression.Strain: Brows(-.82f,0);Eyes(-.6f);Cheeks(.71f);Lips(-.34f,.02f,.42f);p.lower=.54f;p.upper=.62f;p.flare=.86f;break;
                case Expression.Compassion: Brows(.54f,0);Eyes(-.15f);Lips(.06f,.08f);p.cornerR=.24f;Look(1,4);break;
                case Expression.Smirk: p.cornerR=.82f;p.cheekR=.65f;p.dimpleR=.39f;p.outerL=.39f;p.eyeR=-.23f;break;
                case Expression.WinkLeft: case Expression.WinkRight:
                    float wink=Pulse(.17f,.27f,.52f,.68f);
                    if(e==Expression.WinkLeft){p.eyeL=-wink;p.cornerL=.65f;p.cheekL=.92f;p.outerR=.53f;}
                    else {p.eyeR=-wink;p.cornerR=.65f;p.cheekR=.92f;p.outerL=.53f;}
                    eyes=1;break;
                case Expression.Blink: Eyes(-Pulse(.12f,.33f,.54f,.96f));eyes=1;break;
                case Expression.Squint: Eyes(-.66f);Cheeks(.67f);Brows(-.19f,0);break;
                case Expression.WideEyes: Eyes(1);Brows(.59f,.69f);break;
                case Expression.RaisedBrow: p.innerR=.55f;p.outerR=.95f;p.eyeR=.24f;break;
                case Expression.Scream:
                    // Lip separation leads the large jaw movement. The
                    // mouth corners stay apart into the release.
                    float inhalation=Pulse(.018f,.14f,.16f,.32f);
                    float attack=Pulse(.068f,.387f,.652f,.972f);
                    float strain=Pulse(.372f,.49f,.537f,.709f);
                    float effort=Pulse(.106f,.247f,.765f,.901f);
                    float release=Pulse(.508f,.68f,.78f,.938f);
                    mouth=eyes=brow=1;
                    float alert=Pulse(.02f,.09f,.105f,.186f);
                    Brows(.04f*alert-.42f*effort,-.30f*effort-.088f*release);
                    p.innerR-=.075f*effort;
                    Eyes(.044f*alert-.753f*effort+.042f*release);
                    p.eyeL-=.052f*effort;
                    Cheeks(.69f*effort);p.cheekR-=.085f*strain;
                    Lips(-.13f*attack,Min(1,.17f*inhalation+attack*(1-.042f*strain-.079f*release)),
                        .98f*Pulse(.111f,.284f,.766f,.936f));
                    p.jawSide=.071f*strain-.048f*release;
                    p.chin=.13f*release;p.dimpleR=.17f*effort;
                    p.cornerR-=.064f*effort;
                    p.jawTravel=Pulse(.148f,.377f,.628f,.923f)*(1-.05f*strain-.094f*release);
                    p.upper=.91f*Pulse(.034f,.242f,.724f,.935f);
                    p.lower=(.78f-.078f*strain)*Pulse(.092f,.311f,.671f,.956f);
                    p.sneerL=.31f*effort;p.sneerR=.22f*effort;
                    p.flare=.72f*Pulse(.07f,.258f,.712f,.91f);
                    Look(-2,-2*alert+2*release);break;
                case Expression.Shout:
                    Brows(-.71f,0);Eyes(-.28f);Cheeks(.27f);
                    float stress=Pulse(.19f,.38f,.46f,.68f);
                    Lips(-.13f,.61f+.26f*stress,.16f);p.upper=.71f;p.lower=.39f;
                    p.jawTravel=.38f*stress;p.flare=.6f;break;
                case Expression.Gasp: Brows(.72f,.71f);Eyes(.91f);Lips(0,.5f,-.57f);break;
                case Expression.TongueOut: case Expression.TongueLeft: case Expression.TongueRight:
                    Brows(.26f,.15f);Eyes(-.15f);Lips(.19f,.735f,.12f);
                    p.tongue=tongue;
                    float sweep=Pulse(.374f,.515f,.61f,.727f);
                    p.side=e==Expression.TongueOut?0:e==Expression.TongueLeft?-sweep:sweep;
                    p.tip=e==Expression.TongueOut
                        ?.67f*Pulse(.356f,.469f,.58f,.684f)-.086f*Pulse(.52f,.574f,.593f,.635f)
                        :-.45f*Pulse(.401f,.537f,.581f,.68f);
                    p.curl=(e==Expression.TongueOut?.27f:.045f)*Pulse(.395f,.494f,.58f,.705f);
                    break;
                case Expression.LipLick:
                    Lips(.05f,.712f,.03f);
                    float lateral=-1+2*Rise(.394f,.646f);
                    p.tongue=Pulse(.203f,.402f,.66f,.807f)*(.726f-.021f*lateral*lateral);
                    p.tip=-.445f;p.curl=.32f+.075f*lateral*lateral;p.side=.79f*lateral;
                    p.cornerL+=.065f*Max(-lateral,0);p.cornerR+=.065f*Max(lateral,0);
                    break;
                case Expression.Kiss: Eyes(-.99f);Lips(.04f,0,-1);p.press=.38f;p.chin=.27f;break;
                case Expression.Whistle: Lips(0,.18f,-.86f);p.puff=.39f;break;
                case Expression.PuffCheeks: Lips(0,0,-.32f);p.puff=1;p.press=.81f;Eyes(.19f);break;
                case Expression.Clench: Brows(-.51f,0);Eyes(-.25f);Lips(-.13f,0,.48f);p.upper=.84f;p.lower=.89f;break;
                case Expression.Yawn: Brows(.45f,0);Eyes(-.46f-.54f*Pulse(.24f,.4f,.64f,.79f));Lips(-.18f,1,-.28f);p.lower=.87f;p.upper=.41f;break;
                case Expression.Sneeze: Brows(-.55f,0);Eyes(-Pulse(.19f,.37f,.61f,.77f));p.sneerL=p.sneerR=.9f;
                    Lips(-.22f,.27f+.59f*Pulse(.38f,.46f,.54f,.62f));p.flare=.86f;break;
                case Expression.Cough: Brows(-.5f,0);Eyes(-.49f);Lips(-.11f,.19f+.54f*Beat(3.7f),-.26f);break;
                case Expression.Chew: p.open=.095f*Beat(4);p.jawSide=.81f*Sin(8*PI*t);p.puff=.27f;p.press=.82f;break;
                case Expression.Swallow: p.chin=Pulse(.16f,.31f,.42f,.66f);p.press=.63f;p.width=-.27f;Eyes(-.25f);break;
            }
            // Keep the mouth available for the separate speech track. A conversational
            // reaction often changes which muscles engage as well as their amplitude.
            if(dialogue>0&&(int)e<(int)Expression.WinkLeft){
                var action=p;
                p=FacePose.Lerp(default,p,.48f);
                p.open=0;p.press*=.34f;p.upper*=.34f;p.lower*=.34f;
                p.pitch=action.pitch*.6f;p.yaw=action.yaw*.8f;
                switch(e){
                    case Expression.Contentment:
                        // Maintain a subtle expression through syllable boundaries.
                        float phrase=Pulse(0,.098f,.918f,1);
                        brow=Lerp(brow,phrase,dialogue);eyes=Lerp(eyes,phrase,dialogue);
                        mouth=Lerp(mouth,phrase,dialogue);
                        Brows(.068f+.048f*Pulse(.24f,.46f,.59f,.781f),.10f);
                        Eyes(-.079f);Lips(.27f+.037f*Beat(2),0,.06f+.025f*Beat(4));
                        p.flare=.17f;p.press=0;Cheeks(.16f);break;
                    case Expression.Joy:
                        Brows(.13f,.10f);Eyes(-.14f);Cheeks(.68f);
                        Lips(.72f,0,.22f);p.flare=.45f;break;
                    case Expression.Sadness:
                        Brows(.09f,-.33f);Eyes(-.06f);Lips(-.15f,0,.04f);
                        p.chin=.13f;p.flare=.12f;break;
                    case Expression.Anger:
                        Brows(-.71f,-.04f);Eyes(.04f);Lips(-.12f,0,-.04f);
                        p.press=.1f;p.flare=.15f;break;
                    case Expression.Fear:
                        Brows(.16f,-.09f);Eyes(.36f);Lips(-.09f,0,.06f);
                        p.flare=.12f;break;
                    case Expression.Disgust:
                        Brows(-.93f,-.13f);Eyes(-.23f);Lips(-.11f,0,.04f);
                        p.sneerL=.55f;p.sneerR=.38f;p.flare=.39f;break;
                    case Expression.Surprise:
                        Brows(.19f,.13f);Eyes(.44f);Lips(-.04f,0,-.06f);p.flare=.11f;break;
                }
                p=FacePose.Lerp(action,p,dialogue);
            }
            // Slightly offset the two sides during onset and release. A blink
            // or wink still closes fully, and a neutral endpoint stays exact.
            float lag=1-.12f*Pulse(.05f,.12f,.18f,.33f)-.09f*Pulse(.70f,.76f,.85f,.97f);
            p.cornerR*=lag;p.outerL*=lag;p.innerL*=lag;
            p.innerL*=brow;p.innerR*=brow;p.outerL*=brow;p.outerR*=brow;
            p.eyeL*=eyes;p.eyeR*=eyes;p.cheekL*=eyes;p.cheekR*=eyes;
            p.yaw*=gaze;p.pitch*=gaze;
            p.open*=mouth;p.cornerL*=mouth;p.cornerR*=mouth;p.width*=mouth;
            p.upper*=mouth;p.lower*=mouth;p.puff*=mouth;p.press*=mouth;p.chin*=mouth;
            p.dimpleL*=mouth;p.dimpleR*=mouth;p.jawSide*=mouth;p.side*=mouth;p.tip*=mouth;
            p.flare*=brow;p.sneerL*=brow;p.sneerR*=brow;
            return FacePose.Lerp(default,p,strength);
        }
    }
}
