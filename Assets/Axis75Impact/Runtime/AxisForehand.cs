using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75.Gameplay {
    // Right-handed groundstroke. Times are seconds relative to the drive.
    // The keys describe direction and bend independently of segment length.
    public sealed partial class AxisActivity {
        [Range(0,1),Tooltip("Shorten the hitting arm during a forehand. Zero uses the regular stroke, one a bent-arm return.")]
        public float compactForehand;
        public enum ForehandStyle { Drive, Topspin, Slice, Volley }
        public ForehandStyle forehandStyle;
        [System.Serializable]
        public struct SwingFit {
            public bool enabled;
            [Range(45,115)] public float ready;
            [Range(50,120)] public float load;
            [Range(25,115)] public float drop;
            [Range(24,92)] public float strike;
            [Range(25,120)] public float follow;
            [Range(40,120)] public float finish;
            [Tooltip("Optional unit vectors from the hitting shoulder to the wrist, in player space. Leave zero for default paths.")]
            public Vector3 takeBack,followThrough;
            public Vector3 Offset(float t){
                Vector3 Bias(Vector3 direction,Vector3 reference){
                    if(direction.sqrMagnitude<.01f)return Vector3.zero;
                    return Vector3.ClampMagnitude(direction.normalized-reference.normalized,.52f);
                }
                return .78f*Bias(takeBack,new Vector3(.82f,-.15f,-.26f))*Pulse(t,-.85f,-.4f,-.01f)
                     + .72f*Bias(followThrough,new Vector3(-.78f,.24f,-.11f))*Pulse(t,.045f,.32f,.588f);
            }
            public float Elbow(float t){
                float a=Clamp(ready,45,115),b=Clamp(load,50,120),c=Clamp(drop,25,115),
                    d=Clamp(strike,24,92),e=Clamp(follow,25,120),f=Clamp(finish,40,120);
                if(t<-.48f)return Lerp(a,b,E(t,-.85f,-.48f));
                if(t<-.11f)return Lerp(b,c,E(t,-.48f,-.11f));
                if(t<0)return Lerp(c,d,E(t,-.11f,0));
                if(t<.145f)return Lerp(d,e,E(t,0,.145f));
                if(t<.36f)return Lerp(e,f,E(t,.145f,.36f));
                return Lerp(f,a,E(t,.36f,.59f));
            }
        }
        [Tooltip("Optional elbow flexion profile in degrees. Overrides compactForehand when enabled.")]
        public SwingFit swingFit=new SwingFit { ready=77,load=87,drop=47,strike=53,follow=65,finish=78 };
        float DriveFlex=>swingFit.enabled?swingFit.Elbow(0):Lerp(53,89,compactForehand);

        Stroke ShapeReturn(Stroke s){
            float t=s.time;
            // Adjust the climb of the string bed independently of hand lag.
            float ramp=Clamp(t/.09f,-1,1)*Pulse(t,-.25f,0,.26f);
            float strength=Pulse(t,-.78f,-.19f,.43f);
            switch(forehandStyle){
                case ForehandStyle.Topspin:
                    s.hit.y+=.21f*ramp;
                    s.shaft.y+=.37f*ramp;
                    s.bends.z+=.012f*strength;
                    break;
                case ForehandStyle.Slice:
                    s.hit.y+=.13f*strength-.51f*ramp;
                    s.shaft.y-=.86f*ramp;
                    s.body.y*=1-.22f*strength;
                    s.shaft=Vector3.Lerp(s.shaft,new Vector3(.94f,.03f,.25f),.58f*Pulse(t,.06f,.22f,.54f));
                    break;
                case ForehandStyle.Volley:
                    // Keep the head above the gripping hand and shorten both arcs.
                    float load=Pulse(t,-.87f,-.18f,.18f);
                    float punch=Pulse(t,-.09f,.055f,.32f);
                    float active=Pulse(t,-.85f,-.14f,.58f);
                    s.hit=new Vector3(.1f+.48f*load-.12f*punch,-.70f+.45f*active,.63f-.22f*load+.44f*punch);
                    s.guide=Vector3.Lerp(new Vector3(.44f,-.55f,.68f),new Vector3(-.69f,-.35f,.48f),active);
                    s.shaft=new Vector3(-.25f+1.12f*active,1-.56f*active,.27f-.58f*load+.35f*punch);
                    s.pole=new Vector3(.65f-.66f*active,-.52f-.23f*active,-.67f);
                    s.freePole=new Vector3(-.76f,-.6f,-.1f-.43f*active);
                    s.body=new Vector3(4+16*load-23*punch,8+32*load-34*punch,.03f*load-.035f*punch);
                    s.bends=new Vector3(82-20*load,77+8*load-29*punch,.048f+.007f*active);
                    break;
            }
            if(forehandStyle==ForehandStyle.Drive){
                s.hit.z+=.105f*Pulse(t,-.51f,-.16f,-.02f);
                if(swingFit.enabled)s.hit+=swingFit.Offset(t);
            }
            return s;
        }
        public const float ForehandDrive=.6f;
        public const float RacketBevel=61;
        // A shorter return changes the forearm angle at contact. Index the
        // racket once for that style, without spinning it during the stroke.
        public float RacketRoll=>RacketBevel+(DriveFlex-53)*.5833333f+
            (forehandStyle switch {ForehandStyle.Slice=>-7,ForehandStyle.Volley=>25,_=>0});
        // Handle centre and string-bed frame. Forward follows the shaft.
        public Pose RacketGrip=>new Pose(RightGrip.position,RightGrip.rotation*Quaternion.AngleAxis(RacketRoll,Vector3.forward));
        struct Stroke {
            public float time;
            public Vector3 body,bends,hit,guide,pole,freePole,shaft;
            public Stroke(float t,Vector3 b,Vector3 a,Vector3 r,Vector3 l,Vector3 p,Vector3 q,Vector3 z){
                time=t;body=b;bends=a;hit=r;guide=l;pole=p;freePole=q;shaft=z;
            }
        }
        // Pelvis yaw, shoulder yaw and lateral displacement. Left and right
        // elbow flexion and pelvis drop. Remaining columns are rig directions.
        static readonly Stroke[] strokes={
            new(-.888f,new(4,8,0),new(82,77,.048f),new(.1f,-.7f,.63f),new(.44f,-.55f,.68f),new(.65f,-.52f,-.67f),new(-.76f,-.6f,-.1f),new(-.25f,1,.27f)),
            new(-.62f,new(28,36,.036f),new(80,87,.045f),new(.61f,-.44f,.42f),new(.72f,-.31f,.52f),new(.2f,-.52f,-.84f),new(-.45f,-.73f,.45f),new(-.25f,1,.05f)),
            new(-.4f,new(35,52,.057f),new(65,81,.057f),new(.82f,-.28f,-.26f),new(.68f,-.42f,.55f),new(-.41f,-.46f,-.78f),new(-.65f,-.55f,.52f),new(.19f,.8f,-.65f)),
            new(-.27f,new(35,53,.061f),new(58,65,.062f),new(.69f,-.36f,-.45f),new(.38f,-.55f,.65f),new(-.6f,-.43f,-.69f),new(-.92f,-.16f,.32f),new(.28f,.36f,-.93f)),
            new(-.16f,new(28,43,.046f),new(62,49,.063f),new(.55f,-.63f,-.4f),new(-.23f,-.61f,.62f),new(-.66f,-.36f,-.66f),new(-.95f,.16f,-.1f),new(.2f,-.15f,-.96f)),
            new(-.09f,new(15,22,.017f),new(72,47,.052f),new(.49f,-.76f,-.24f),new(-.5f,-.63f,.5f),new(-.63f,-.38f,-.7f),new(-.8f,.14f,-.53f),new(.37f,-.22f,-.92f)),
            new(-.05f,new(5,4,-.01f),new(79,48,.047f),new(.43f,-.81f,-.03f),new(-.55f,-.61f,.51f),new(-.51f,-.4f,-.76f),new(-.72f,.04f,-.69f),new(.64f,-.2f,-.74f)),
            new(0,new(-6,-21,-.039f),new(86,53,.039f),new(.25f,-.82f,.41f),new(-.59f,-.54f,.52f),new(-.25f,-.54f,-.8f),new(-.58f,-.17f,-.8f),new(1,.02f,-.01f)),
            new(.05f,new(-15,-39,-.057f),new(91,54,.034f),new(-.15f,-.63f,.67f),new(-.68f,-.43f,.5f),new(.09f,-.81f,-.58f),new(-.47f,-.4f,-.79f),new(.78f,.42f,.51f)),
            new(.11f,new(-21,-47,-.07f),new(101,60,.031f),new(-.53f,-.29f,.71f),new(-.69f,-.36f,.46f),new(.27f,-.94f,-.06f),new(-.36f,-.6f,-.72f),new(.2f,.96f,.32f)),
            new(.2f,new(-27,-58,-.074f),new(110,72,.032f),new(-.83f,.09f,.33f),new(-.6f,-.42f,.37f),new(.09f,-.72f,.68f),new(-.16f,-.83f,-.55f),new(-.19f,.89f,.45f)),
            new(.32f,new(-34,-70,-.064f),new(111,77,.038f),new(-.78f,.24f,-.11f),new(-.5f,-.58f,.26f),new(-.34f,-.43f,.83f),new(.1f,-.8f,-.59f),new(-.64f,.34f,.78f)),
            new(.44f,new(-27,-53,-.043f),new(102,80,.046f),new(-.6f,.09f,.31f),new(-.46f,-.64f,.44f),new(-.35f,-.57f,.73f),new(.21f,-.68f,-.69f),new(.06f,.93f,.69f)),
            new(.592f,new(4,8,0),new(82,77,.048f),new(.1f,-.7f,.63f),new(.44f,-.55f,.68f),new(.65f,-.52f,-.67f),new(-.76f,-.6f,-.1f),new(-.25f,1,.27f))
        };
        static Stroke Forehand(float phase){
            float time=(phase-ForehandDrive)*Duration(Move.Forehand);
            int k=0;
            while(k<strokes.Length-2&&time>strokes[k+1].time)k++;
            var a=strokes[Max(0,k-1)];var b=strokes[k];var c=strokes[k+1];var d=strokes[Min(strokes.Length-1,k+2)];
            float u=InverseLerp(b.time,c.time,time),v=1-u,dt=c.time-b.time;
            float m=k==0?0:dt*u*v*v/(c.time-a.time),n=k+2==strokes.Length?0:dt*u*u*v/(d.time-b.time);
            Vector3 Arc(Vector3 w,Vector3 x,Vector3 y,Vector3 z)=>Vector3.Lerp(x,y,u*u*(3-2*u))+m*(y-w)-n*(z-x);
            return new Stroke(time,Arc(a.body,b.body,c.body,d.body),Arc(a.bends,b.bends,c.bends,d.bends),
                Arc(a.hit,b.hit,c.hit,d.hit),Arc(a.guide,b.guide,c.guide,d.guide),
                Arc(a.pole,b.pole,c.pole,d.pole),Arc(a.freePole,b.freePole,c.freePole,d.freePole),
                Arc(a.shaft,b.shaft,c.shaft,d.shaft));
        }
    }
}
