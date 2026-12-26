using UnityEngine;
using static UnityEngine.Mathf;
namespace Axis75.Animals
{
    public sealed partial class AnimalMesh
    {
        AnimalMesh(){ }
        static readonly float[,] Profile={
            {1.56f,.017f,.025f,.061f},{1.566f,.034f,.043f,.046f},{1.578f,.048f,.064f,.024f},{1.59f,.0565f,.077f,.011f},
            {1.61f,.0635f,.087f,.002f},{1.63f,.068f,.094f,-.004f},{1.66f,.0734f,.099f,-.007f},
            {1.683f,.077f,.101f,-.009f},{1.706f,.079f,.104f,-.011f},{1.732f,.078f,.101f,-.012f},
            {1.755f,.074f,.095f,-.014f},{1.775f,.066f,.084f,-.015f},{1.792f,.053f,.066f,-.015f},
            {1.804f,.029f,.038f,-.015f},{1.809f,.004f,.005f,-.015f}};
        static float Gauss(float x,float s)=>Exp(-x*x/(s*s));
        static float Prof(float y,int col){
            int i=0,last=Profile.GetLength(0)-1;
            while(i<last-1&&Profile[i+1,0]<y)i++;
            int j=Min(i+2,last),h=Max(i-1,0);
            float l=Profile[i+1,0]-Profile[i,0],t=Clamp01((y-Profile[i,0])/l),u=1-t;
            float m0=(Profile[i+1,col]-Profile[h,col])/(Profile[i+1,0]-Profile[h,0]);
            float m1=(Profile[j,col]-Profile[i,col])/(Profile[j,0]-Profile[i,0]);
            return (1+2*t)*u*u*Profile[i,col]+t*t*(3-2*t)*Profile[i+1,col]+l*t*u*(u*m0-t*m1);
        }
        static float Contour(float x,float y,float female){
            float a=Abs(x),nose=1-.09f*female;
            // Separate the malar pad, tear trough and medial orbital rim.
            float crest=1.673f-.0034f*Gauss(a-.031f,.013f);
            return .00126f*Gauss(a-.039f,.023f)*Gauss(y-1.660f,.010f)
             -.00061f*Gauss(a-.023f,.0095f)*Gauss(y-crest,.0034f)
             +.00084f*Gauss(a-.015f,.0057f)*Gauss(y-1.680f,.011f)
             -.00069f*Gauss(a-.025f,.012f)*Gauss(y-1.693f,.0047f)
             +.00047f*Gauss(a-.004f,.003f)*Gauss(y-1.625f,.0074f)
             -.00032f*Gauss(a,.003f)*Gauss(y-1.626f,.0074f)
             -.00108f*Gauss(a-.0172f,.0027f)*Gauss(y-1.641f,.0062f)
             +.00135f*Gauss(a-.0089f,.0041f)*Gauss(y-1.6408f,.0049f)
             +.00076f*Gauss(a,.0048f)*Gauss(y-1.6362f,.0057f)
             +.00694f*Gauss(a-.037f,.027f)*Gauss(y-1.652f,.022f)
             +.0019f*Gauss(a-.037f,.024f)*Gauss(y-1.618f,.024f)
             +.0011f*Gauss(a-.016f,.020f)*Gauss(y-1.594f,.018f)
             +.00056f*Gauss(a-.047f,.025f)*Gauss(y-1.645f,.027f)*Sin(x*41)
             -.00057f*Gauss(a-.018f,.0027f)*Gauss(y-1.644f,.0057f)
             -.00042f*Gauss(a-.028f,.014f)*Gauss(y-1.672f,.0038f)
             -.00088f*Gauss(a-.018f-.39f*(1.637f-y),.0044f)*Gauss(y-1.629f,.011f)
             -.002f*Gauss(a-.032f,.018f)*Gauss(y-1.683f,.013f)
             +.0043f*Gauss(a-.045f,.017f)*Gauss(y-1.675f,.016f)
             +.0035f*Gauss(a-.036f,.026f)*Gauss(y-1.702f+.078f*a,.011f)
             +nose*(.0119f*Gauss(a,.0114f)*Gauss(y-1.663f,.032f)
             +.01172f*Gauss(a,.0106f)*Gauss(y-1.6473f,.0104f)
             +.0079f*Gauss(a-.0112f,.0063f)*Gauss(y-1.6418f,.00625f)
             -.00109f*Gauss(a-.0084f,.0041f)*Gauss(y-1.6379f,.0037f))
             +.004f*Gauss(a,.026f)*Gauss(y-1.613f,.016f)
             +.00082f*Gauss(a-.004f,.003f)*Gauss(y-1.629f,.0085f)
             -.00100f*Gauss(a-.023f,.0046f)*Gauss(y-1.616f,.010f)
             +.0033f*Gauss(a,.025f)*Gauss(y-1.58f,.016f)
             -.00092f*Gauss(a,.022f)*Gauss(y-1.597f,.006f)
             +.00048f*Gauss(a-.029f,.019f)*Gauss(y-1.667f,.0048f)
             -.00052f*Gauss(a-.016f,.007f)*Gauss(y-1.634f,.0045f)
             +.00085f*Gauss(a-.051f,.015f)*Gauss(y-1.598f,.024f);
        }
        static float Front(float x,float y){float r=x/Prof(y,1);return Prof(y,3)+Prof(y,2)*Sqrt(Max(0,1-r*r))+Contour(x,y,0);}
        void BrowShape(int k,float x,float weight){
            string side=x<0?"L":"R";
            float u=E(.017f,.048f,Abs(x));
            Morph("Inner"+side,k,new Vector3(-Sign(x)*.0012f,.009f,.0009f)*((1-u)*weight));
            Morph("Outer"+side,k,new Vector3(Sign(x)*.0004f,.008f,.0006f)*(u*weight));
            Morph("LowOuter"+side,k,new Vector3(0,-.0056f,.0003f)*(u*weight));
            Morph("Knit"+side,k,new Vector3(-Sign(x)*.0032f*(1-u),-.006f+.002f*u,.0011f)*weight);
        }
        // Identity morphs are independent of actions. Surface details share
        // their host field. Preserve sockets, oral aperture and scalp anchors.
        void HeadProportions(int i,float x,float y,float z,float front){
            float a=Abs(x),s=Sign(x);
            float mandible=E(1.664f,1.608f,y)*E(.019f,.062f,a)*E(-.064f,-.020f,z);
            float chin=Gauss(a,.042f)*E(1.605f,1.572f,y)*E(.012f,.056f,z);
            float angle=Gauss(y-1.602f,.026f)*Gauss(a-.059f,.024f)*E(-.043f,.001f,z);
            float malar=Gauss(y-1.65f,.026f)*E(1.68f,1.66f,y)*E(.021f,.055f,a);
            float hollow=Gauss(y-1.625f,.023f)*Gauss(a-.047f,.018f)*E(.024f,.043f,a)*front;
            float nose=Gauss(a,.017f)*Gauss(y-1.65f,.025f)*E(1.621f,1.636f,y)*front;
            float temple=Gauss(y-1.701f,.032f)*E(1.755f,1.714f,y)*E(.052f,.076f,a)*E(-.035f,.002f,z);
            void Pair(string plus,string minus,Vector3 delta){
                Morph(plus,i,delta);Morph(minus,i,-delta);
            }
            Pair("JawBroad","JawFine",X*(s*.0084f*mandible));
            Pair("JawAngle","JawRound",new Vector3(.0031f*s,-.0046f,.0019f)*angle);
            Pair("MalarWide","MalarFine",new Vector3(.0036f*s,.0012f,.0027f*front)*(malar*E(-.028f,.018f,z)));
            Pair("CheekFull","CheekLean",new Vector3(.0038f*s,.0004f,.0062f)*hollow);
            Pair("ChinLong","ChinShort",-Y*(.0075f*chin));
            Pair("ChinWide","ChinFine",X*(s*.006f*E(0,.026f,a)*Gauss(a-.03f,.022f)*E(1.608f,1.571f,y)*E(.008f,.041f,z)));
            Pair("ChinOut","ChinIn",Z*(.0061f*chin));
            Pair("BridgeHigh","BridgeLow",Z*(.0061f*nose));
            Pair("NoseBroad","NoseFine",X*(s*.0047f*nose*E(0,.010f,a)));
            Pair("TempleWide","TempleFine",X*(.004f*s*temple));
        }

        void Sculpt(int k,float x,float y,float front,float corner,float cheek){
            float a=Abs(x),s=Sign(x);
            string side=s<0?"L":"R";
            float forehead=Gauss(a-.032f,.035f)*Gauss(y-1.702f,.013f)*front;
            BrowShape(k,x,forehead);
            float lip=Gauss(a,.023f)*front;
            float upper=Gauss(y-1.617f,.011f)*lip*E(1.611f,1.614f,y);
            float lower=Gauss(y-1.606f,.011f)*lip*E(1.614f,1.611f,y);
            float nostril=Gauss(a-.011f,.008f)*Gauss(y-1.638f,.008f)*front;
            float fold=Gauss(a-(.0155f+.45f*(1.638f-y)),.0038f)*Gauss(y-1.629f,.011f)*front;
            float ridge=Gauss(a,.012f)*Gauss(y-1.667f,.009f)*front;
            Morph("Lift"+side,k,new Vector3(s*.0047f,.0083f,-.002f)*corner+Z*(.0012f*fold));
            Morph("Drop"+side,k,new Vector3(-s*.0007f,-.006f,.0008f)*corner);
            Morph("Dimple"+side,k,new Vector3(.0038f*s,.0006f,-.0031f)*corner);
            Morph("Cheek"+side,k,new Vector3(s*.001f,.0047f,.0037f)*cheek-Z*.0015f*fold);
            Morph("UpperLip",k,new Vector3(0,.005f,.001f)*upper);
            Morph("LowerLip",k,new Vector3(0,-.0048f,.0004f)*lower);
            Morph("Sneer"+side,k,new Vector3(s*.001f,.0044f,-.001f)*(nostril+upper*E(.001f,.012f,a))
                +Z*(.00043f*ridge*Sin((y-1.658f)*980)*E(0,.006f,a)-.0018f*fold));
            float chin=Gauss(a,.021f)*Gauss(y-1.590f,.016f)*front;
            Morph("Chin",k,new Vector3(0,.0036f,.002f)*(chin+lower*.53f));
            Morph("Stretch",k,X*(s*E(.001f,.025f,a)*.010f*Gauss(a-.025f,.022f)*Gauss(y-1.613f,.020f)*front));
            Morph("Purse",k,new Vector3(-.49f*x,0,.0056f)*Gauss(a,.038f)*Gauss(y-1.612f,.018f)*front);
            Morph("Crease",k,Z*forehead*(.00048f*Sin((y-1.701f)*1220)*E(1.707f,1.715f,y)
                +.00056f*Gauss(a-.006f,.0022f)*Gauss(y-1.699f,.009f)));
        }
        // The rim follows a sphere. Blend to the socket outside the lash line.
        readonly int[] lashBase=new int[2];
        void HumanLids(Vector3 c,float side,float r,BoneWeight head){
            const int cols=48,rows=16;
            lashBase[side<0?0:1]=pos.Count;
            string suffix=side<0?"L":"R";
            for(int half=0;half<2;half++){
                bool upper=half==0;
                float sign=upper?1:-1;
                for(int j=0;j<=rows;j++)for(int k=0;k<=cols;k++){
                    float a=PI*(k/(float)cols-.5f),u=Sin(a),v=j/(float)rows;
                    float t=Pow(v,1.13f);
                    float envelope=Cos(a),edge=side*u;
                    Vector3 Surface(float blink){
                        float baseY=upper?.369f-.050f*edge-.094f*u*u:-.286f-.031f*edge+.052f*u*u;
                        baseY+=.018f*side*(1-u*u)*sign;
                        float opening=(baseY+((-.075f-.016f*sign)-baseY)*blink)*envelope+.066f*edge;
                        float dx=u*(1.028f+.56f*t);
                        float dy=Lerp(opening,sign*1.19f*envelope+.066f*edge,t);
                        float x=c.x+r*dx,y=c.y+r*dy;
                        float skin=Front(x,y);
                        float zz=c.z+r*Sqrt(Max(0,1.127f-dx*dx-dy*dy));
                        float h=E(0,upper?.77f:.61f,v);
                        float eyelid=c.z+r*Sqrt(Max(0,1.127f-u*u*1.07f-opening*opening));
                        // Carry the orbital transition past the edge of the globe.
                        float z=Max(zz,Lerp(eyelid,skin,h)+(upper?.00098f:.00048f)*Sin(PI*v)*envelope);
                        z=Lerp(z,skin-.00045f,E(.94f,1.40f,Abs(dx))*E(.04f,.46f,v));
                        if(upper)z-=.00073f*Gauss(v-.57f,.093f)*envelope;
                        else z+=.00036f*Gauss(v-.28f,.135f)*envelope;
                        z=Lerp(z,skin-.00036f,E(.57f,1,v));
                        return new Vector3(x,y,z);
                    }
                    var pt=Surface(0);
                    // Keep the lid crease, waterline and inner canthus on
                    // the animated skin even during a half blink.
                    var sw=new Vector2((upper?.25f:.75f)+edge*.23f,(94.5f+19*v)/1024);
                    int id=Add(pt,head,sw);
                    // Both lids move together to keep the closure line intact.
                    float canthus=(.78f*edge+.035f*envelope)*.00114f*(1-SmoothStep(0,1,v));
                    Morph("SoftFace",id,new Vector3(.00031f*u*(1-v),canthus,.00022f*(1-v)));
                    Morph("LidHalf"+suffix,id,Surface(.55f)-pt);
                    Morph("Blink"+suffix,id,Surface(1)-pt);
                    Morph("EyeWide"+suffix,id,Surface(-.42f)-pt);
                    if(!upper)Morph("Cheek"+suffix,id,Y*(.00133f*envelope*Sin(v*PI)));
                    if(k>0&&j>0)Quad(id-cols-2,id-cols-1,id-1,id,!upper);
                }
            }
        }
        void OralCavity(BoneWeight head,BoneWeight jaw){
            // Paired lip rims wrap inside the opening. The dark lining runs
            // from each rim behind the teeth, closing on a common rear seam.
            const int cols=64,rows=12;
            for(int half=0;half<2;half++){
                bool upper=half==0;
                float dir=upper?1:-1;
                for(int j=0;j<=rows+9;j++)for(int k=0;k<=cols;k++){
                    float t=k/32f-1,x=t*.0265f,ax=Abs(x),d=1-t*t;
                    float v=Clamp01((rows-j)/(float)rows);
                    float inside=Max(0,(j-rows)/9f);
                    float border=1.612f+.0012f*Gauss(ax-.023f,.006f)-.00021f*Gauss(ax,.003f)+.00033f*Gauss(ax-.008f,.005f);
                    float thickness=(upper?.0054f+.0023f*Gauss(ax-.0062f,.0053f):.0086f)*d;
                    float y=border+dir*thickness*(v-.039f);
                    float z=Front(x,y)+(.00177f*(1-v)+(.00100f+.00037f*(upper?1:0))*Sin(PI*v))*d+.00006f-.00043f*Gauss(v-1,.28f);
                    float w=Lerp(.53f,upper?0:1,E(.0251f,.0178f,ax));
                    z-=.00156f*E(.020f,.0265f,ax);
                    if(inside>0){
                        // Both halves approach the same rear tangent and
                        // side edges, even at full jaw displacement.
                        float seam=1-Cos(PI*.5f*inside*inside);
                        x*=1-.32f*inside*inside;
                        // Turn the free lip rim towards the gum before the
                        // incisor plane. Leave room below the tongue body.
                        float bend=Pow(Clamp01(Sin(PI*inside)),.62f);
                        float depth=upper?.0071f:.0138f;
                        y=Lerp(y+dir*depth*d*bend,1.608f,seam);
                        z=Lerp(z,.039f,Sin(PI*.5f*inside));w=Lerp(w,.5f,seam);
                    }
                    // Upper and lower vermilion share a strip with
                    // the wet line and the dark inner lining.
                    float strip=795.5f+j+1.26f*E(0,.15f,inside);
                    var color=new Vector2((upper?.25f:.75f)+t*.235f,strip/1024);
                    int id=Add(new Vector3(x,y,z),Skin(5,6,w),color);
                    HumanExpression(id,x,y,z,1-E(.28f,.84f,inside));
                    float area=d*(1-E(.24f,.89f,inside));
                    Morph(upper?"UpperLip":"LowerLip",id,new Vector3(0,dir*.0051f,.0007f)*area);
                    shapes[upper?"LowerLip":"UpperLip"].Remove(id);
                    Morph("Press",id,new Vector3(0,dir*-.0013f,-.0013f)*area);
                    var fullness=new Vector3(0,dir*.0021f*v,.00128f*Sin(PI*v))*area;
                    if(j<=rows){
                        var lipDetail=fullness*(upper?.49f:.40f);
                        shapes["SoftFace"].TryGetValue(id,out var baseSoft);
                        Morph("SoftFace",id,baseSoft+lipDetail);
                    }
                    Morph("LipFull",id,fullness);Morph("LipFine",id,-fullness);
                    if(!upper)Morph("VoiceFloor",id,-Y*.010f*d*Sin(inside*PI));
                    if(!upper&&inside>0){
                        // Lower the lining behind the incisors during extension.
                        foreach(string key in new[]{"TongueRaise","TonguePass","TongueMid","TongueReach","Tongue"})
                            Morph(key,id,-Y*.008f*d*Sin(PI*inside));
                    }
                    if(upper)shapes["Chin"].Remove(id);
                    else Morph("Chin",id,Y*.0018f*area);
                    if(k>0&&j>0){
                        // Share the posterior row to keep normals continuous.
                        int end=!upper&&j==rows+9?id-(rows+10)*(cols+1):id;
                        Quad(id-cols-2,id-cols-1,end-1,end,upper);
                    }
                }
            }
            for(int half=0;half<2;half++){
                bool upper=half==0;
                for(int k=-5;k<5;k++){
                    float t=(k+.5f)*.00685f;
                    float x=.031f*Sin(t/.031f),z=.085f-.032f*(1-Cos(t/.031f));
                    float height=(upper?.00525f:.0041f)-.0008f*Abs(t/.032f)
                        -.00041f*Gauss(Abs(t)-.0102f,.003f);
                    float y=upper?1.6154f:1.6061f;
                    Tube(12,18,(j,a)=>{
                        float phi=(j/11f-.5f)*PI;
                        float Round(float f)=>Sign(f)*Pow(Abs(f),.49f);
                        var pt=new Vector3(.00339f*Round(Cos(a))*Round(Cos(phi)),height*Round(Sin(a))*Round(Cos(phi)),.002f*Round(Sin(phi)));
                        return new Vector3(x,y,z)+Quaternion.Euler(0,t/.031f*Rad2Deg,0)*pt;
                    },(j,b)=>upper?head:jaw,(j,b)=>D(12));
                }
            }
            // Absolute targets along a curved path over the lower incisors.
            // Retraction samples the same sections in reverse.
            int start=pos.Count;
            Vector3 TonguePoint(int j,float a,float reach){
                float u=j/30f;
                float taper=Sqrt(Max(.0005f,1-Pow(Clamp01((u-.745f)/.255f),2)));
                float x=(.0148f-.0038f*u)*Cos(a)*taper;
                // Narrow the blade as it lengthens.
                x*=1-.14f*Max(reach,0)*E(.25f,.82f,u);
                float z=.054f+u*.0245f+Max(0,reach)*.039f*Pow(u,1.16f);
                float y=reach<0?1.598f+.0035f*Sin(PI*u)+.0048f*Sin(a)*taper:
                    1.601f+.01375f*E(.060f,.082f,z)-.0083f*E(.090f,.119f,z)+.0032f*Sin(a)*taper
                    +.0032f*Gauss(z-.096f,.007f);
                y-=.00135f*Gauss(x,.0024f)*E(.18f,.85f,Sin(a))*Sin(PI*u);
                return new Vector3(x,y,z);
            }
            Tube(31,36,(j,a)=>TonguePoint(j,a,-1),(j,b)=>jaw,(j,b)=>
                new Vector2(E(8,31,j)*(.79f+.21f*E(1.596f,1.604f,b.y)),104.5f/128));
            for(int i=start;i<pos.Count;i++){
                int index=i-start;
                int j=index<1116?index/36:index==1116?0:30;
                float a=(index%36)*PI*2/36;
                void Key(string key,float fraction){
                    var target=TonguePoint(j,a,fraction);
                    if(index>=1116){target.x=0;target.y=TonguePoint(j,0,fraction).y;}
                    Morph(key,i,target-pos[i]);
                }
                Key("TongueRaise",0);Key("TonguePass",.24f);Key("TongueMid",.52f);
                Key("TongueReach",.78f);Key("Tongue",1);
                float u=j/30f;
                float tip=E(.64f,1,u);
                float bend=E(.57f,1,u);
                // Speech dorsum and blade are independent of protrusion.
                Morph("TongueBody",i,Y*(.010f*Gauss(u-.39f,.31f)));
                Morph("TongueCup",i,Y*(.0094f*E(.52f,.95f,u)));
                // Retraction lowers the anterior blade during rounded vowels.
                Morph("TongueBack",i,-Z*(.006f*E(.038f,.431f,u))-Y*(.00225f*E(.48f,.89f,u)));
                Morph("TongueCurl",i,new Vector3(0,.0034f,-.0068f)*E(.60f,.86f,u));
                Morph("VoiceFloor",i,new Vector3(pos[i].x*.40f*Gauss(u-.36f,.29f),.009f*Gauss(u-.41f,.34f),-.013f*(1-u)));
                Morph("TipUp",i,Y*.0142f*tip);
                Morph("TipDown",i,-Y*.009f*tip);
                Morph("TipL",i,-X*.019f*bend);
                Morph("TipR",i,X*.019f*bend);
            }
        }
        void HumanExpression(int k,float x,float y,float z,float front){
            float ax=Abs(x),mouth=Gauss(ax,.034f)*Gauss(y-1.613f,.018f)*front;
            float corner=Gauss(ax-.023f,.013f)*Gauss(y-1.613f,.014f)*front;
            float eyebrow=Gauss(ax-.034f,.022f)*Gauss(y-1.701f,.0095f)*front;
            float cheek=Gauss(ax-.038f,.02f)*Gauss(y-1.652f,.017f)*front;
            float sign=Sign(x);
            Sculpt(k,x,y,front,corner,cheek);
            HeadProportions(k,x,y,z,front);
            float hollow=Gauss(ax-.038f,.017f)*Gauss(y-1.616f,.026f)*front;
            Morph("DeepCheek",k,new Vector3(-sign*.0021f,0,-.0031f)*hollow);

            Morph("Smile",k,new Vector3(sign*corner*.005f,corner*.008f,-corner*.002f));
            Morph("Frown",k,new Vector3(-sign*corner*.002f,-corner*.005f,0));
            Morph("Round",k,new Vector3(-x*.53f*mouth,0,.009f*mouth));
            Morph("Wide",k,new Vector3(x*.39f*mouth,0,0));
            Morph("Puff",k,Z*cheek*.008f+X*sign*cheek*.004f);
            Morph(sign<0?"BrowL":"BrowR",k,Y*.009f*eyebrow);
            Morph("BrowDown",k,new Vector3(-sign*.002f,-.005f,.001f)*eyebrow);
            Morph("Nose",k,new Vector3(sign*.003f,.002f,.002f)*Gauss(ax-.013f,.009f)*Gauss(y-1.64f,.009f)*front);
            Morph("NarrowNose",k,new Vector3(-sign*.003f,0,0)*Gauss(ax-.013f,.009f)*Gauss(y-1.64f,.009f)*front);
            // Adult soft profile. The jaw angle blends into the cheek,
            // keeping the lip seam, ear roots and eye centres independent.
            float lower=E(1.649f,1.572f,y)*E(.007f,.049f,ax);
            float gonion=Gauss(y-1.602f,.024f)*E(.039f,.063f,ax)*E(-.064f,-.004f,z);
            float tip=Gauss(y-1.568f,.025f)*E(.001f,.057f,z);
            float pad=Gauss(ax-.039f,.022f)*Gauss(y-1.645f,.022f)*front;
            float buccal=Gauss(ax-.043f,.025f)*Gauss(y-1.617f,.024f)*E(-.016f,.052f,z);
            float rim=Gauss(ax-.029f,.022f)*Gauss(y-1.667f,.009f)*front;
            float arch=Gauss(ax-.032f,.037f)*Gauss(y-1.701f,.010f)*front;
            float bridge=Gauss(ax,.015f)*Gauss(y-1.658f,.025f)*front;
            float alar=Gauss(ax-.010f,.008f)*Gauss(y-1.642f,.011f)*front;
            float cheekbone=Gauss(y-1.656f,.018f)*E(.036f,.07f,ax)*E(-.018f,.045f,z);
            float round=Gauss(y-1.721f,.020f)*Gauss(ax,.048f)*front;
            float chin=Gauss(y-1.578f,.019f)*Gauss(ax,.029f)*front;
            float noseTip=Gauss(ax,.012f)*Gauss(y-1.644f,.008f)*front;
            float jawArc=Gauss(y-1.576f,.029f)*Gauss(ax-.038f,.032f)*E(-.044f,.017f,z);
            var delta=new Vector3(
                sign*(-.0103f*lower-.00305f*gonion-.0017f*alar*E(0,.01f,ax)
                    +.00045f*cheekbone+.00135f*pad+.00182f*buccal+.00228f*jawArc),
                .0103f*tip+.0019f*jawArc+.0029f*gonion+.0009f*pad+.00065f*noseTip,
                .0047f*pad+.00092f*cheekbone-.0024f*arch+.0021f*round
                    +.00255f*buccal+.00161f*rim
                    -.00520f*bridge-.00135f*alar+.00014f*noseTip-.00243f*chin);
            Morph("SoftFace",k,delta);
        }
        // A cupped pinna with a recessed concha and an antihelix that
        // folds into the lobe. Keep the existing three ring allocations.
        void Auricle(float side,BoneWeight head){
            var ear=new Vector3(.0713f*side,1.656f,-.005f);
            Vector3 Local(float x,float y,float z)=>ear+
                new Vector3(side*(x+.064f*y-.24f*z),1.145f*y,z-.205f*y);
            Tube(14,26,(j,a)=>{
                float phi=(j/13f-.5f)*PI*.98f;
                float y=.028f*Sin(a)*Cos(phi),z=.0147f*Sin(phi)*(.94f+y*6);
                float cup=Gauss(y-.001f,.014f)*Gauss(z-.002f,.009f);
                float x=.010f*Cos(a)*Cos(phi)-.0063f*cup*Max(0,Cos(a))
                    +.0055f*Gauss(y+.005f,.0055f)*Gauss(z-.009f,.004f)*Max(0,Cos(a))
                    +.0034f*Gauss(y-.010f,.008f)*Gauss(z+.001f,.004f)
                    *Max(0,Cos(a))-.0030f*Gauss(y+.002f,.004f)*Gauss(z-.004f,.003f)*Max(0,Cos(a));
                return Local(x,y,z);
            },(j,v)=>head,(j,v)=>AnimalCoat.Mix(.105f+.77f*Gauss(v.y-ear.y+.002f,.010f)*Gauss(v.z-ear.z-.003f,.0062f),0),side<0);
            Tube(13,24,(j,t)=>{
                float f=j/12f,a=Lerp(-.77f,3.66f,f);
                float r=.0027f*(.36f+.64f*Sin(PI*f));
                return Local(.0069f-.0055f*Pow(2*f-1,4)+r*Sin(t),(.0145f+r*Cos(t))*Cos(a)-.001f,
                    -(.007f+r*Cos(t))*Sin(a)+.002f);
            },(j,v)=>head,(j,v)=>AnimalCoat.Mix(.22f,0),side<0);
            Tube(52,10,(j,t)=>{
                float f=j/51f,a=Lerp(-1.18f,3.36f,f);
                float r=.0029f*(.44f+.56f*Sin(PI*Pow(f,.74f)));
                return Local(.0060f+r*Sin(t)-.0047f*Pow(2*f-1,4),(.0221f+r*Cos(t))*Cos(a),
                    -(.01035f+r*Cos(t))*Sin(a)*(1+.20f*Cos(a)));
            },(j,v)=>head,(j,v)=>AnimalCoat.Mix(.12f,0),side<0);
        }
        void HumanHead()
        {
            // Keep the original indices stable for serialized facial animation curves.
            foreach(string channel in new[]{"SoftFace","Round","Wide","Smile","Frown","Puff","Nose","BrowL","BrowDown","BrowR",
                "Press","Tongue","Pupil","LidHalfL","BlinkL","LidHalfR","BlinkR",
                "InnerL","InnerR","OuterL","OuterR","KnitL","KnitR","EyeWideL","EyeWideR",
                "LiftL","LiftR","DropL","DropR","DimpleL","DimpleR","CheekL","CheekR",
                "UpperLip","LowerLip","SneerL","SneerR","Chin","Stretch","Purse","Crease",
                "TipUp","TipDown","TipL","TipR","LowOuterL","LowOuterR","NarrowNose","TongueRaise","TonguePass","TongueMid","TongueReach",
                "TongueBody","TongueCup","TongueBack","TongueCurl","VoiceFloor","DeepCheek",
                "JawBroad","JawFine","JawAngle","JawRound","MalarWide","MalarFine",
                "CheekFull","CheekLean","ChinLong","ChinShort","ChinWide","ChinFine",
                "ChinOut","ChinIn","BridgeHigh","BridgeLow","NoseBroad","NoseFine",
                "LipFull","LipFine","ArchHigh","ArchLow","TempleWide","TempleFine"})
                shapes.Add(channel,new System.Collections.Generic.Dictionary<int,Vector3>());
            const int rows=147,n=144;
            int first=pos.Count;
            var jaw=Skin(6);var head=Skin(5);var skin=AnimalCoat.Mix(0,0);
            for(int j=0;j<=rows;j++){
                float h=j<=39?Lerp(1.56f,1.612f,j/39f):j<=118?Lerp(1.612f,1.715f,(j-40f)/78f):Lerp(1.715f,1.809f,(j-118f)/(rows-118));
                float rx=Prof(h,1),rz=Prof(h,2),z0=Prof(h,3);
                for(int l=0;l<n;l++){
                    float t=(l/(float)n-.5f)*PI*2;
                    t-=.47f*Sin(t);
                    float x=Sin(t)*rx,front=E(.14f,.78f,Cos(t)),ax=Abs(x);
                    float y=h+(.0012f*Gauss(ax-.023f,.006f)-.00021f*Gauss(ax,.003f)+.00033f*Gauss(ax-.008f,.005f))*Gauss(h-1.612f,.009f)*front;
                    float z=z0+Cos(t)*rz+front*Contour(x,h,0);
                    // Trim occipital depth and vertex height without
                    // shifting the facial skeleton or the eye pivots.
                    z+=.014f*E(-.016f,-.111f,z)*E(1.59f,1.67f,h);
                    y-=.012f*E(1.732f,1.809f,h);
                    // Round the underside of the chin into the existing jaw rings.
                    y+=.0027f*E(1.570f,1.56f,h)*(1-Max(0,Cos(t)));
                    float socket=E(1.36f,.88f,Sqrt(Pow((ax-.032f)/.0141f,2)+Pow((y-1.684f)/.0069f,2)))*front;
                    z=Lerp(z,.074f-(ax-.032f)*.33f,socket);
                    float lip=E(.0251f,.018f,ax)*front;
                    float open=j>39?0:1;
                    float weight=E(1.637f,1.586f,h)*E(-.064f,.026f,z);
                    weight=Lerp(weight,open,lip*E(.022f,.005f,Abs(h-1.612f)));
                    var skinUV=new Vector2(l/(float)n,.12f+.65f*InverseLerp(1.56f,1.809f,h));
                    int id=Add(new Vector3(x,y,z),Skin(5,6,weight),skinUV);
                    HumanExpression(id,x,y,z,front);
                    // The two skin rows at the oral fissure must separate
                    // with the vermilion, including when the jaw is closed.
                    float influence=E(.018f,.004f,Abs(h-1.612f))*E(.028f,.018f,ax)*front;
                    if(influence>0){
                        bool above=j>=40;
                        float area=Max(0,1-x*x/(.0265f*.0265f));
                        void Blend(string name,Vector3 value){
                            shapes[name].TryGetValue(id,out var before);
                            shapes[name][id]=Vector3.Lerp(before,value,influence);
                        }
                        Blend(above?"LowerLip":"UpperLip",Vector3.zero);
                        Blend(above?"UpperLip":"LowerLip",Y*((above?.0056f:-.0056f)*area));
                        if(!above){
                            Blend("Chin",Y*.0018f*area);
                            Blend(x<0?"SneerL":"SneerR",Vector3.zero);
                        }
                    }
                    if(j>0&&!(j==40&&front>.5f&&ax<.0227f)){int next=first+j*n+(l+1)%n;Quad(id-n,next-n,id,next);}
                }
            }
            OralCavity(head,jaw);
            for(int i=0;i<2;i++){
                float sign=i==0?-1:1;
                Vector3 eye=new Vector3(sign*.032f,1.684f,.0716f);
                Eye(eye,sign,i==0?7:41,5,.0133f,skin,-.5f,.442f,false,false,true);
                Vector3 nostril=new Vector3(.009f*sign,1.6382f,Front(.009f,1.6382f)+.00055f);
                int noseStart=pos.Count;
                Oval(nostril,new Vector3(.00369f,.00177f,.00147f),head,11,n:16,rot:Quaternion.Euler(28,0,sign*-20));
                for(int k=noseStart;k<pos.Count;k++)HumanExpression(k,pos[k].x,pos[k].y,pos[k].z,1);
                int brow=pos.Count;
                Tube(32,10,(j,t)=>{
                    float v=j/31f,x=sign*(.013f+.041f*v),y=1.6997f+.0047f*Sin(PI*v*.935f)-.0033f*v+.00049f*sign;
                    float fat=(.06f+.94f*Sin(PI*Pow(v,.63f)))*(1-.59f*v)*(.96f+.06f*Sin(91*v));
                    return new Vector3(x,y+.00244f*Cos(t)*fat,Front(x,y)+.00049f+Sin(t)*.00105f*fat);
                },(j,v)=>head,(j,v)=>D(13),sign<0);
                for(int k=brow;k<pos.Count;k++){
                    Morph(i==0?"BrowL":"BrowR",k,Y*.008f);
                    BrowShape(k,pos[k].x,1);
                    float u=E(.015f,.054f,Abs(pos[k].x));
                    float density=E(.012f,.026f,Abs(pos[k].x))*(1-.82f*E(.038f,.054f,Abs(pos[k].x)));
                    uv[k]=new Vector2(.12f+.68f*density,118.5f/1024);
                    var arc=Y*(.0038f*Sin(u*PI)-.001f);
                    Morph("ArchHigh",k,arc);Morph("ArchLow",k,-arc);
                    float shape=.00166f+.00223f*Sin(PI*u*.91f);
                    Morph("SoftFace",k,new Vector3(0,shape-.00043f*Cos((k-brow)*PI*.2f)*Sin(PI*u),-.0011f));
                }
                for(int k=brow;k<pos.Count;k++)Morph("BrowDown",k,new Vector3(-.002f*sign,-.004f,.001f));
                Auricle(sign,head);
            }
            // Stagger the hairline of the brows and carry each fiber with its host.
            for(int side=-1;side<=1;side+=2)for(int j=0;j<68;j++){
                float sign=side,u=(j+.4f)/68;
                float x0=sign*(.013f+.0405f*u);
                float drift=.0017f+.0035f*u;
                float grow=.0051f*(1-u)-.0018f*u;
                float jitter=.00060f*Sin(j*21.55f);
                int start=pos.Count;
                Tube(3,4,(l,a)=>{
                    float t=l*.5f;
                    float x=x0+sign*drift*t;
                    float fade=(1-t*.88f)*(1-u*.5f);
                    float y=1.6997f+.0047f*Sin(PI*u*.935f)-.0033f*u+.00049f*sign+(t-.43f)*grow+jitter+.00024f*fade*Cos(a);
                    return new Vector3(x,y,Front(x,y)+.00180f+.00019f*Sin(a)*fade);
                },(l,p)=>head,(l,p)=>new Vector2(.64f+.31f*Sin(PI*u),118.5f/1024),sign<0);
                for(int id=start;id<pos.Count;id++){
                    BrowShape(id,pos[id].x,1);
                    Morph(side<0?"BrowL":"BrowR",id,Y*.008f);
                    Morph("BrowDown",id,new Vector3(-.002f*sign,-.004f,.001f));
                    float w=E(.015f,.054f,Abs(pos[id].x));
                    var arc=Y*(.0038f*Sin(w*PI)-.001f);
                    Morph("ArchHigh",id,arc);Morph("ArchLow",id,-arc);
                    Morph("SoftFace",id,new Vector3(0,.00166f+.00223f*Sin(w*PI*.91f),-.0011f));
                }
            }
            // Append to preserve the established lip, lid and brow indices.
            for(int side=0;side<2;side++)for(int k=4;k<=44;k++){
                int root=lashBase[side]+k;
                float u=Sin((k/48f-.5f)*PI);
                float edge=(side==0?-1:1)*u;
                float len=(.0041f+.00092f*Sin(29*k)+.00143f*edge)*Sqrt(1-u*u);
                var dir=new Vector3(u*.54f+.12f*Sin(k*31),.35f+.24f*edge,1);
                int start=pos.Count;
                Tube(3,4,(j,a)=>{
                    float t=.5f*j;
                    var curve=dir*(len*t)+Y*(.00141f*t*t-.00095f*t);
                    var rim=(X*Cos(a)+Y*Sin(a))*(.000235f*(1-.91f*t));
                    return pos[root]+curve+rim;
                },(j,t)=>head,(j,t)=>D(13),true);
                for(int id=start;id<pos.Count;id++){
                    float t=Clamp01((id-start)/4*.5f);
                    foreach(var pair in shapes){
                        if(!pair.Value.TryGetValue(root,out var move))continue;
                        if(pair.Key=="SoftFace")move+=dir*(.00139f*t)+Y*(.00089f*t*t);
                        if(pair.Key==(side==0?"BlinkL":"BlinkR"))move-=Y*(.004f*t);
                        if(pair.Key==(side==0?"LidHalfL":"LidHalfR"))move-=Y*(.0016f*t);
                        pair.Value[id]=move;
                    }
                }
            }
        }
        // Keep the original swatches for lids, eyes and the mouth. The
        // forehead and cheeks use an independent cylindrical skin map.
        static Texture2D SkinMap(Texture2D ramp){
            const int size=1024;
            var map=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var colors=new Color32[size*size];
            var skin=ramp.GetPixelBilinear(.04f,.04f);
            var warmth=new Color(.078f,-.044f,-.046f);
            var shadow=new Color(.106f,.101f,.081f);
            for(int j=0;j<size;j++){
                float v=(j+.5f)/size;
                float y=1.56f+.249f*Clamp01((v-.12f)/.65f);
                float rx=Prof(y,1);
                for(int i=0;i<size;i++){
                    float u=(i+.5f)/size;
                    if(j>=116&&j<=121){
                        colors[j*size+i]=Color.Lerp(skin,AnimalBreeds.Hex("381f18"),.18f+.80f*u);
                        continue;
                    }
                    if(j>=92&&j<=115){
                        bool upper=u<.5f;
                        float edge=(u-(upper?.25f:.75f))/.23f;
                        float f=Clamp01((j-94)/19f);
                        float tearDuct=E(-.52f,-.90f,edge)*Gauss(f,.33f);
                        float rim=upper?.95f*Gauss(f,.125f):.28f*Gauss(f,.075f);
                        float crease=upper?.35f*Gauss(f-.56f,.095f):.095f*Gauss(f-.48f,.093f);
                        var tint=skin-shadow*((upper?.52f:.24f)*(1-f)+.34f*edge*edge*(1-f));
                        tint=Color.Lerp(tint,AnimalBreeds.Hex("973f3c"),tearDuct*.74f);
                        tint=Color.Lerp(tint,AnimalBreeds.Hex("492522"),Clamp01(rim+crease));
                        if(!upper)tint+=new Color(.073f,.046f,.037f)*Gauss(f-.087f,.055f);
                        tint.a=1;colors[j*size+i]=tint;continue;
                    }
                    if(j>=793&&j<=818){
                        float t=(u-(u<.5f?.25f:.75f))/.235f;
                        float lip=Clamp01((j-795)/12f);
                        float ridge=Sin(105*t+3*lip*Sin(12*t))*.024f+.022f*Sin(222*t);
                        float light=Sin(PI*lip)*(1-t*t);
                        var red=Color.Lerp(AnimalBreeds.Hex("a35e59"),AnimalBreeds.Hex("ec9b91"),
                            (u<.5f?.37f:.59f)*light+.22f+ridge*light);
                        red=Color.Lerp(red,skin,.95f*Gauss(lip,.26f)+.53f*E(.62f,1,Abs(t)));
                        red=Color.Lerp(red,AnimalBreeds.Hex("441d22"),.29f*E(.83f,1,lip));
                        if(u>.5f)red+=new Color(.066f,.054f,.045f)*light*Gauss(lip-.53f,.12f)*(.72f+.28f*Sin(135*t));
                        colors[j*size+i]=Color.Lerp(red,AnimalBreeds.Hex("180b12"),E(807,810,j));
                        continue;
                    }
                    if(v<.09f||v>.80f){colors[j*size+i]=ramp.GetPixelBilinear(u,v);continue;}
                    float a=2*PI*(u-.5f);a-=.47f*Sin(a);
                    float x=Abs(Sin(a)*rx);
                    float front=E(.18f,.76f,Cos(a));
                    float Spot(float cx,float cy,float sx,float sy)=>Gauss(x-cx,sx)*Gauss(y-cy,sy)*front;
                    float cheek=Spot(.042f,1.652f,.021f,.017f);
                    float orbit=Spot(.033f,1.682f,.023f,.015f);
                    float nose=Spot(.005f,1.643f,.013f,.009f);
                    float fold=Spot(.016f+.45f*(1.638f-y),1.628f,.0038f,.014f);
                    float tear=Spot(.023f,1.671f,.010f,.0041f);
                    float temple=Spot(.063f,1.686f,.012f,.026f);
                    float trough=Spot(.027f,1.671f-.002f*Gauss(x-.029f,.009f),.013f,.0034f);
                    float philtrum=Spot(0,1.626f,.0029f,.0058f);
                    float ala=Spot(.0175f,1.641f,.0029f,.005f);
                    float shadowing=.62f*orbit+.32f*Spot(.038f,1.700f,.020f,.0057f)
                        +.36f*Spot(.047f,1.684f,.0047f,.0028f)
                        +.15f*Spot(.021f,1.607f,.006f,.004f)+.18f*tear+.13f*trough+.23f*philtrum+.44f*ala
                        +.28f*Spot(.009f,1.6378f,.0046f,.0028f)
                        +.27f*Spot(.035f,1.693f,.018f,.005f)
                        +.26f*Spot(.027f,1.613f,.0026f,.0027f)
                        +.19f*Spot(.015f,1.683f,.007f,.008f)+.17f*temple+.18f*fold+.28f*Spot(.007f,1.635f,.013f,.003f)
                        +.32f*Spot(0,1.599f,.016f,.0036f)+.23f*Spot(.027f,1.614f,.005f,.006f);
                    float warm=1.04f*cheek+.77f*nose+.15f*orbit+.17f*Spot(0,1.611f,.035f,.017f);
                    float mottling=(Mathf.PerlinNoise(i*.088f,j*.074f)-.5f)*.068f;
                    float grain=(Mathf.PerlinNoise(i*.537f+.06f,j*.61f)-.5f)*.099f;
                    float freckle=E(.722f,.9f,Mathf.PerlinNoise(.316f*i,.334f*j))*(cheek+.62f*nose);
                    float flush=(PerlinNoise(i*.029f+9,j*.037f)-.48f)*.60f;
                    float pores=E(.58f,.87f,PerlinNoise(i*.77f+.4f,j*.69f))*(.48f+cheek+.83f*nose);
                    float highlights=.038f*Spot(.038f,1.662f,.016f,.0078f)+.037f*Spot(.002f,1.65f,.005f,.015f);
                    Color c=skin+warmth*(.83f*warm+flush)-shadow*(shadowing+1.92f*freckle+.59f*pores)
                        +new Color(.13f,.069f,.029f)*Gauss(y-1.609f,.009f)*Spot(0,1.612f,.028f,.018f)*.29f
                        +Color.white*highlights
                        +Color.white*(.38f*grain+.45f*mottling+.025f*Spot(0,1.678f,.008f,.026f));
                    c.a=1;colors[j*size+i]=c;
                }
            }
            map.SetPixels32(colors);map.Apply();return map;
        }
        public static Mesh CreateHead(Matrix4x4[] bindposes,out Texture2D texture){
            var b=new AnimalMesh();b.HumanHead();
            var mesh=new Mesh{name="Axis Face"};
            mesh.SetVertices(b.pos);mesh.SetTriangles(b.tri,0);mesh.SetUVs(0,b.uv);
            mesh.boneWeights=b.weights.ToArray();
            bindposes[7]=Matrix4x4.Translate(new Vector3(.032f,-1.684f,-.0716f));
            bindposes[41]=Matrix4x4.Translate(new Vector3(-.032f,-1.684f,-.0716f));
            mesh.bindposes=bindposes;
            mesh.RecalculateNormals();b.ApplyShapes(mesh,1);
            texture=new AnimalCoat(new AnimalFrame(new AnimalShape{coat=AnimalBreeds.Hex("bd987e"),contrast=AnimalBreeds.Hex("954f4b"),iris=AnimalBreeds.Hex("538788")})).Texture();
            // Separate gum, lip and tongue shadows from the skin ramp.
            Color[] accents={AnimalBreeds.Hex("140910"),AnimalBreeds.Hex("763e41"),AnimalBreeds.Hex("b45960"),
                AnimalBreeds.Hex("cb7a77"),AnimalBreeds.Hex("be6d6a"),AnimalBreeds.Hex("3b101f")};
            int[] slots={0,1,4,5,6,7};
            for(int j=0;j<accents.Length;j++)
                for(int u=0;u<8;u++)for(int v=111;v<128;v++)texture.SetPixel(8*slots[j]+u,v,accents[j]);
            for(int u=0;u<128;u++)for(int v=0;v<=3;v++)
                texture.SetPixel(u,v,Color.Lerp(AnimalBreeds.Hex("38201b"),
                    texture.GetPixel(u,5),.22f*v));
            for(int u=123;u<128;u++)for(int v=4;v<=6;v++)
                texture.SetPixel(u,v,Color.Lerp(texture.GetPixel(122,5),
                    AnimalBreeds.Hex("140910"),(u-122)/5f));
            for(int u=0;u<128;u++)for(int v=103;v<=105;v++)
                texture.SetPixel(u,v,Color.Lerp(AnimalBreeds.Hex("481622"),
                    AnimalBreeds.Hex("d77879"),u/127f));
            // Isolated iris ramp to avoid interpolating through unrelated
            // palette entries on the way from pupil to limbal ring.
            for(int u=0;u<128;u++)for(int v=106;v<111;v++)
                texture.SetPixel(u,v,Color.Lerp(AnimalBreeds.Hex("12141a"),
                    AnimalBreeds.Hex("68958b"),E(9,124,u)));
            for(int u=64;u<72;u++)for(int v=111;v<128;v++)
                texture.SetPixel(u,v,AnimalBreeds.Hex("ccbdb5"));
            for(int u=64;u<73;u++)for(int v=111;v<114;v++)
                texture.SetPixel(u,v,Color.Lerp(AnimalBreeds.Hex("ddd3cc"),AnimalBreeds.Hex("9b776e"),E(65,72,u)));
            texture.Apply();
            var palette=texture;texture=SkinMap(palette);
            if(Application.isPlaying)Object.Destroy(palette);else Object.DestroyImmediate(palette);
            texture.name="Face Palette";return mesh;
        }
    }
}
