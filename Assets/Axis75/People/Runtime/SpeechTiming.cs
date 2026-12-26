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
        float[] jawTrack;
        float jawHz;

        /// <summary>Pass ordered seconds and end with Rest. Keep the array unchanged during playback.</summary>
        public void PlaySpeech(SpeechCue[] cues)=>PlaySpeech(cues,null,0);

        /// <summary>Optional uniformly sampled jaw opening in [0,1] at the stated rate.
        /// Sample zero corresponds to time zero. Keep both arrays unchanged during playback.</summary>
        public void PlaySpeech(SpeechCue[] cues,float[] jawOpening,float samplesPerSecond){
            if(!human)return;
            if(cues==null||cues.Length==0){StopSpeech();return;}
            for(int i=0;i<cues.Length;i++)
                if(!float.IsFinite(cues[i].time)||cues[i].time<0||(i>0&&cues[i-1].time>=cues[i].time))
                    throw new System.ArgumentException("Speech cue times must increase.");
            if(cues[cues.Length-1].sound!=SpeechShape.Rest)
                throw new System.ArgumentException("End a speech line with Rest.");
            if(jawOpening!=null){
                if(!float.IsFinite(samplesPerSecond)||samplesPerSecond<=0)
                    throw new System.ArgumentOutOfRangeException(nameof(samplesPerSecond));
                if(jawOpening.Length<2||jawOpening.Length<samplesPerSecond*cues[cues.Length-1].time-.001f)
                    throw new System.ArgumentException("Jaw recording must cover the speech line.");
                foreach(float sample in jawOpening)
                    if(!float.IsFinite(sample)||sample<0||sample>1)
                        throw new System.ArgumentException("Expected normalized jaw samples in [0,1].");
            }
            jawTrack=jawOpening;jawHz=samplesPerSecond;
            line=cues;speechTime=0;manualClock=false;
        }
        public void StopSpeech(){line=null;jawTrack=null;manualClock=false;viseme=SpeechShape.Rest;}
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
        // Use the harmonic mean of successive slopes. At a local maximum
        // the tangent is zero, keeping a measured peak at its sample time.
        float RecordedOpening(float t){
            int last=jawTrack.Length-1;
            float frame=Clamp(t*jawHz,0,last);
            int i=Min(last-1,(int)frame);
            float a=jawTrack[i],b=jawTrack[i+1],u=frame-i;
            float Tangent(float p,float q)=>p*q>0?2*p*q/(p+q):0;
            float left=Tangent(a-jawTrack[Max(0,i-1)],b-a);
            float right=Tangent(b-a,jawTrack[Min(last,i+2)]-b);
            float x=SmoothStep(a,b,u)+u*(1-u)*((1-u)*left-u*right);
            return x*(1-SmoothStep(0,1,(t-line[line.Length-1].time)/.075f));
        }

        static bool Constricts(SpeechShape sound)=>sound==SpeechShape.MBP||sound==SpeechShape.S
            ||sound==SpeechShape.FV||sound==SpeechShape.TDN||sound==SpeechShape.KG;

        // A brief vowel anticipates its next closure. A sustained vowel
        // after a constriction needs longer for the mandible to descend.
        float VowelAccent(int i,float elapsed,float duration){
            var prev=i>0?line[i-1].sound:SpeechShape.Rest;
            var next=line[i+1].sound;
            float context=(Constricts(prev)?.038f:prev==SpeechShape.Rest?-.045f:-.030f)
                +(next==SpeechShape.Rest?.016f:Constricts(next)?-.018f:0);
            float peak=.013f+.39f*Min(.38f,duration)
                +(.018f+context)*SmoothStep(0,1,InverseLerp(.10f,.24f,duration));
            peak=Min(.85f*duration,Max(.024f,peak));
            if(prev==SpeechShape.Rest&&next==SpeechShape.Rest)peak=.5f*duration;
            // Keep a plateau for a sustained note instead of stretching
            // the entire attack or release across the note.
            float rise=Min(.31f,peak+.091f),fall=Min(.29f,duration-peak+.05f);
            return SmoothStep(0,1,(elapsed+.091f)/rise)
                *SmoothStep(0,1,(duration+.05f-elapsed)/fall);
        }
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
                float tongueRate=Constricts(viseme)||viseme==SpeechShape.L?78:54;
                lick=Lerp(lick,a.tip*vol,1-Exp(-tongueRate*dt));
                dorsum=Lerp(dorsum,a.body*vol,1-Exp(-49*dt));
                retract=Lerp(retract,a.back*vol,1-Exp(-64*dt));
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
                    case SpeechShape.AA:x.jaw+=.025f*q;x.part-=.031f*q;break;
                    case SpeechShape.IH:x.jaw-=.004f*q;x.tip-=.05f*q;x.body-=.062f*q;x.part+=.051f*q;break;
                    case SpeechShape.OH:x.jaw+=.015f*q;x.part-=.058f*q;break;
                    case SpeechShape.OO:x.jaw-=.035f*q;x.body-=.171f*q;x.part+=.101f*q;x.tip+=.30f*q;break;
                    case SpeechShape.EE:x.jaw-=.019f*q;x.tip-=.124f*q;x.body-=.214f*q;x.part+=.104f*q;break;
                    case SpeechShape.L:x.tip-=.017f*q;x.part-=.015f*q;x.body+=.036f*q;break;
                    case SpeechShape.TDN:x.jaw-=.069f*q;x.part+=.135f*q;x.tip-=.233f*q;x.body-=.145f*q;break;
                    case SpeechShape.KG:x.jaw-=.08f*q;x.part+=.146f*q;x.tip+=.226f*q;x.body-=.085f*q;break;
                    case SpeechShape.R:x.jaw-=.047f*q;x.body-=.314f*q;x.tip-=.191f*q;x.part+=.086f*q;break;
                    case SpeechShape.S:x.jaw-=.015f*q;x.tip-=.077f*q;x.body-=.086f*q;x.part+=.064f*q;break;
                }
                // The blade forms brief consonant contacts, while the
                // dorsum starts to move towards the following vowel.
                float blade=Lerp(Band(.016f,.142f),Band(.001f,.032f),.42f);
                float body=Lerp(Band(.035f,.154f),Band(.002f,.041f),.45f);
                float lips=Weight(.056f,.103f,.50f);
                // Give the jaw its own anticipation and closure windows.
                // A short vowel keeps a distinct accent even between two stops.
                var sound=line[i].sound;
                float span=i+1<line.Length?line[i+1].time-line[i].time:0;
                bool stressed=sound==SpeechShape.OH||sound==SpeechShape.IH;
                float amount=x.jaw;
                if(stressed)amount*=1+.21f*SmoothStep(0,1,InverseLerp(.16f,.055f,span));
                if(sound==SpeechShape.L){
                    amount*=.88f;
                    blade=Lerp(Band(.030f,.120f),Band(.007f,.031f),.56f);
                }
                float jaw=stressed?Lerp(Band(.008f,.144f),Band(.004f,.057f),.68f)
                    :Lerp(Band(.008f,.144f),Band(.004f,.059f),.64f);
                // Let the lower incisors reach their low point after
                // the lips part. Short vowels still get a distinct accent.
                if(sound==SpeechShape.AA){
                    float baseJaw=Lerp(Band(.046f,.185f),Band(-.024f,.080f),.53f);
                    float accent=VowelAccent(i,a,span)*vol;
                    float stress=SmoothStep(0,1,InverseLerp(.16f,.055f,span));
                    jaw=Lerp(baseJaw*(1+.21f*stress),accent*(1-.10f*stress),.40f);
                }
                speechOpen+=jaw*amount;
                jawSeal+=Band(.013f,.034f)*x.seal;
                lipJaw+=Weight(.008f,.124f,.59f)*x.jaw;
                speechWide+=lips*x.wide;speechRound+=lips*x.round;
                press+=Weight(.039f,.050f,.61f)*x.seal;
                lick+=blade*x.tip;dorsum+=body*x.body;
                // The tongue releases a contact earlier than the jaw.
                // Keep the retraction and the vertical lift independent.
                float pull=Lerp(Band(.012f,.106f),Band(.003f,.015f),.81f);
                float back=x.back;
                if(sound==SpeechShape.L)back=.08f;
                if(sound==SpeechShape.KG)back=.44f;
                if(sound==SpeechShape.S||sound==SpeechShape.TDN)back=.026f;
                if(sound==SpeechShape.AA)back=.086f;
                float withdraw=back*pull;
                if(sound==SpeechShape.L||sound==SpeechShape.TDN||sound==SpeechShape.S){
                    float release=Envelope(b+.021f,.018f)-Envelope(b-.013f,.018f);
                    withdraw+=.79f*vol*release*SmoothStep(0,1,span/.065f);
                }
                retract+=withdraw;
                lick+=.26f*(withdraw-x.back*blade);
                aperture+=lips*(x.part+1.93f*x.jaw);
            }
            // Let the lips part before the jaw arrives. Preserve closure on
            // bilabials even when the surrounding vowels are both open.
            float seal=1-SmoothStep(0,1,Min(1,press*1.35f));
            float closing=SmoothStep(0,1,Min(1,jawSeal*1.68f));
            if(jawTrack!=null){
                // Lips can meet with a small inter-incisor space. Retain
                // measured motion up to the lip compression available.
                float measured=RecordedOpening(speechTime)*vol;
                speechOpen=Lerp(measured,Min(measured,.11f*press),closing);
            }else speechOpen*=1-closing;
            lipJaw*=seal;
            lipsApart=Clamp01(aperture-1.93f*Lerp(lipJaw,speechOpen,.985f));
            if(!manualClock&&speechTime>line[line.Length-1].time+.24f)StopSpeech();
        }
    }
}
