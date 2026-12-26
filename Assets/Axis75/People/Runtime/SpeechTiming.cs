using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75
{
    [System.Serializable]
    public struct SpeechCue
    {
        [Min(0)] public float time;
        public SpeechShape sound;
        public SpeechCue(float seconds,SpeechShape sound){
            time=seconds;this.sound=sound;
        }
    }

    public sealed partial class FaceRig
    {
        SpeechCue[] line;
        float speechTime;
        bool manualClock;

        /// <summary>Pass ordered seconds and end with Rest. Keep the array unchanged during playback.</summary>
        public void PlaySpeech(SpeechCue[] cues){
            if(!human)return;
            if(cues==null||cues.Length==0){StopSpeech();return;}
            for(int i=0;i<cues.Length;i++)
                if(!float.IsFinite(cues[i].time)||cues[i].time<0||(i>0&&cues[i-1].time>=cues[i].time))
                    throw new System.ArgumentException("Speech cue times must increase.");
            if(cues[cues.Length-1].sound!=SpeechShape.Rest)
                throw new System.ArgumentException("End a speech line with Rest.");
            line=cues;speechTime=0;manualClock=false;
        }
        public void StopSpeech(){line=null;manualClock=false;viseme=SpeechShape.Rest;}
        /// <summary>Keep the current line locked to an external playback clock until StopSpeech.</summary>
        public void SeekSpeech(float seconds){
            if(line==null)return;
            if(!float.IsFinite(seconds))throw new System.ArgumentOutOfRangeException(nameof(seconds));
            manualClock=true;speechTime=Max(0,seconds);
        }
        struct Articulation {
            public float jaw,round,wide,seal,tip,body,back,part;
        }
        Articulation Target(SpeechShape sound){
            float o=0,r=0,w=0,p=0,l=0,body=0,back=0,part=0;
            if(human){
                // Dialogue uses less jaw excursion. The lips still part for
                // vowels with a high tongue. The teeth stay together for MBP.
                float q=Clamp01(dialogue);
                switch(sound){
                    case SpeechShape.MBP:p=1;break;
                    case SpeechShape.AA:o=Lerp(.85f,.393f,q);w=.14f;part=.058f;break;
                    case SpeechShape.EE:o=Lerp(.23f,.019f,q);w=Lerp(.93f,.49f,q);body=.99f;l=.29f;part=.73f;break;
                    case SpeechShape.IH:o=Lerp(.41f,.192f,q);w=.38f;body=.45f;l=.28f;part=.39f;break;
                    case SpeechShape.OH:o=Lerp(.69f,.196f,q);r=Lerp(.78f,.62f,q);back=.95f;part=.37f;break;
                    case SpeechShape.OO:o=Lerp(.32f,.092f,q);r=Lerp(1,.78f,q);body=.42f;back=.96f;part=.55f;break;
                    case SpeechShape.FV:o=.085f;p=.52f;part=.24f;break;
                    case SpeechShape.L:o=Lerp(.45f,.194f,q);l=1;body=.26f;back=.39f;part=.37f;break;
                    case SpeechShape.S:o=Lerp(.15f,.015f,q);w=.27f;body=.35f;l=.48f;part=.64f;break;
                    case SpeechShape.TDN:o=.097f;l=.84f;body=.31f;part=.32f;break;
                    case SpeechShape.KG:o=.189f;body=1;back=.25f;part=.29f;break;
                    case SpeechShape.R:o=.235f;body=.67f;l=.26f;back=.46f;part=.21f;r=.33f;break;
                }
            }
            return new Articulation{jaw=o,round=r,wide=w,seal=p,tip=l,body=body,back=back,part=part};
        }
        // Integral of a compact, smooth window. Adjacent intervals add to
        // one even for short syllables, without a frame-rate dependent filter.
        static float Envelope(float t,float radius)=>SmoothStep(0,1,.5f+.5f*t/radius);
        void SpeechStep(float dt){
            float vol=Clamp01(voice);
            if(line==null){
                var a=Target(viseme);
                float soft=1-Exp(-36*dt),quick=1-Exp(-57*dt);
                // Attack and release follow different rates on the live path.
                float drive=a.jaw*vol;
                float rate=drive>speechOpen?56:a.seal>0?82:43;
                speechOpen=Lerp(speechOpen,drive,1-Exp(-rate*dt));
                speechRound=Lerp(speechRound,a.round*vol,quick);
                speechWide=Lerp(speechWide,a.wide*vol,soft);
                press=Lerp(press,a.seal*vol,quick);
                lick=Lerp(lick,a.tip*vol,soft);dorsum=Lerp(dorsum,a.body*vol,soft);
                retract=Lerp(retract,a.back*vol,soft);
                lipsApart=Lerp(lipsApart,a.part*vol,1-Exp(-94*dt));
                return;
            }
            if(!manualClock)speechTime+=dt;
            // Seek directly to the overlapping intervals on long dialogue tracks.
            int lo=0,hi=line.Length;
            while(lo<hi){
                int mid=(lo+hi)/2;
                if(line[mid].time<speechTime-.24f)lo=mid+1;else hi=mid;
            }
            speechOpen=speechRound=speechWide=press=lick=dorsum=retract=lipsApart=0;
            float aperture=0,lipJaw=0,jawSeal=0;
            for(int i=Max(0,lo-1);i<line.Length;i++){
                float a=speechTime-line[i].time;
                if(a<-.25f)break;
                float b=i+1<line.Length?speechTime-line[i+1].time:-1;
                float Band(float lead,float radius)=>
                    vol*(Envelope(a+lead,radius)-Envelope(b+lead,radius));
                // Blend a brief consonant onset into the slower coarticulation envelope.
                float Weight(float lead,float radius,float fast)=>
                    Lerp(Band(lead,radius),Band(lead,.011f),fast);
                var x=Target(line[i].sound);
                // Keep the jaw closer for high vowels and /s/. Independent
                // lip and tongue targets preserve the audible articulation.
                float q=Clamp01(dialogue);
                switch(line[i].sound){
                    case SpeechShape.AA:x.jaw+=.040f*q;x.part-=.05f*q;break;
                    case SpeechShape.IH:x.jaw-=.009f*q;x.tip-=.056f*q;x.part+=.051f*q;break;
                    case SpeechShape.OH:x.jaw+=.032f*q;x.part-=.092f*q;break;
                    case SpeechShape.OO:x.jaw-=.035f*q;x.body-=.11f*q;x.part+=.101f*q;x.tip+=.23f*q;break;
                    case SpeechShape.EE:x.jaw-=.019f*q;x.tip-=.063f*q;x.body-=.079f*q;x.part+=.104f*q;break;
                    case SpeechShape.L:x.tip-=.11f*q;x.part-=.015f*q;x.body+=.036f*q;break;
                    case SpeechShape.TDN:x.jaw-=.050f*q;x.part+=.099f*q;x.tip-=.20f*q;x.body-=.102f*q;break;
                    case SpeechShape.KG:x.jaw-=.06f*q;x.part+=.11f*q;x.tip+=.21f*q;break;
                    case SpeechShape.R:x.body-=.257f*q;x.tip-=.18f*q;break;
                    case SpeechShape.S:x.jaw-=.015f*q;x.tip-=.102f*q;x.body-=.027f*q;x.part+=.064f*q;break;
                }
                // The blade forms brief consonant contacts, while the
                // dorsum starts to move towards the following vowel.
                float blade=Lerp(Band(.018f,.139f),Band(.003f,.032f),.45f);
                float body=Lerp(Band(.034f,.151f),Band(.008f,.041f),.44f);
                float lips=Weight(.056f,.103f,.50f);
                // Give the jaw its own anticipation and closure windows.
                // A short vowel keeps a distinct accent even between two stops.
                var sound=line[i].sound;
                float span=i+1<line.Length?line[i+1].time-line[i].time:0;
                bool stressed=sound==SpeechShape.AA||sound==SpeechShape.OH||sound==SpeechShape.IH;
                float amount=x.jaw;
                if(stressed)amount*=1+.21f*SmoothStep(0,1,InverseLerp(.16f,.055f,span));
                if(sound==SpeechShape.L){
                    amount*=.88f;
                    blade=Lerp(Band(.029f,.120f),Band(.005f,.036f),.51f);
                }
                if(sound==SpeechShape.OO)amount*=.74f;
                float jaw=stressed?Lerp(Band(.008f,.144f),Band(.004f,.057f),.68f)
                    :Lerp(Band(.008f,.144f),Band(.004f,.059f),.64f);
                // Let the lower incisors reach their low point after
                // the lips part. Short vowels still get a distinct accent.
                if(sound==SpeechShape.AA)
                    jaw=Lerp(Band(.046f,.185f),Band(-.016f,.080f),.53f);
                speechOpen+=jaw*amount;
                jawSeal+=Band(.020f,.051f)*x.seal;
                lipJaw+=Weight(.008f,.124f,.59f)*x.jaw;
                speechWide+=lips*x.wide;speechRound+=lips*x.round;
                press+=Weight(.039f,.050f,.61f)*x.seal;
                lick+=blade*x.tip;dorsum+=body*x.body;
                // Forward and backward shifts can be faster than a change
                // in tongue height, especially across rounded vowels.
                retract+=Lerp(Band(.016f,.123f),Band(.003f,.025f),.51f)*x.back;
                aperture+=lips*(x.part+1.93f*x.jaw);
            }
            // Let the lips part before the jaw arrives. Preserve closure on
            // bilabials even when the surrounding vowels are both open.
            float seal=1-SmoothStep(0,1,Min(1,press*1.35f));
            speechOpen*=1-SmoothStep(0,1,Min(1,jawSeal*1.68f));lipJaw*=seal;
            lipsApart=Clamp01(aperture-1.93f*Lerp(lipJaw,speechOpen,.985f));
            if(!manualClock&&speechTime>line[line.Length-1].time+.24f)StopSpeech();
        }
    }
}
