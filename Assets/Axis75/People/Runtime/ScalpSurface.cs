using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75
{
    public sealed partial class Groom
    {
        // Sample the neutral identity once at grooming time. Expression,
        // blink and speech channels must never move the hairline.
        sealed class ScalpSurface
        {
            const int Columns=144,Last=147;
            readonly Vector3[] skull;
            readonly float soft,top;
            public ScalpSurface(Groom owner,Mesh source){
                var face=owner.GetComponent<FaceRig>();
                soft=face?Clamp01(face.softness):0;top=1809;
                if(!face||!source.isReadable||source.vertexCount<Columns*(Last+1)
                    ||source.GetBlendShapeIndex("SoftFace")<0)return;
                skull=source.vertices;top=1000*skull[Last*Columns].y;
                var delta=new Vector3[skull.Length];
                void Sculpt(string key,float amount){
                    if(amount<=0)return;
                    int id=source.GetBlendShapeIndex(key);
                    if(id<0)return;
                    source.GetBlendShapeFrameVertices(id,0,delta,null,null);
                    for(int i=0;i<Columns*(Last+1);i++)skull[i]+=amount*delta[i];
                }
                Sculpt("SoftFace",soft);
                for(int j=0;j<12;j++){
                    float amount=face.IdentityWeight(j);
                    if(Abs(amount)>.0001f)Sculpt(FaceRig.IdentityKey(j,amount<0),Abs(amount));
                }
            }

            // Polar angles follow the head generator's denser forehead
            // sampling. Interpolate between adjacent rows and columns.
            public Vector3 Point(Vector3 n,float offset){
                if(skull==null)return new Vector3(78*n.x,1700+109*n.y,-13+101*n.z)+n*offset;
                float theta=Atan2(n.x,n.z),u=theta;
                for(int i=0;i<4;i++)u-=(u-.47f*Sin(u)-theta)/(1-.47f*Cos(u));
                float col=Repeat((.5f+u/(2*PI))*Columns,Columns);
                int ix=Min(Columns-1,(int)col),next=(ix+1)%Columns;
                Vector3 Row(int row)=>Vector3.Lerp(skull[row*Columns+ix],skull[row*Columns+next],col-ix)*1000;
                float y=1700+(n.y>0?top-1700:109)*n.y;
                int lo=0,hi=Last;
                while(hi-lo>1){
                    int j=(lo+hi)/2;
                    if(Row(j).y>y)hi=j;else lo=j;
                }
                var a=Row(lo);var b=Row(hi);
                var p=Vector3.Lerp(a,b,InverseLerp(a.y,b.y,y));
                if(y>top-2)p=Vector3.Lerp(p,new Vector3(0,top,-15),InverseLerp(top-2,top,y));
                return p+n*offset;
            }
            public float Hairline(float angle){
                float a=Abs(Atan2(Sin(angle),Cos(angle)));
                float front=Lerp(1758,1761,soft)-3.1f*Exp(-a*a/.009f);
                // Sweep down into the sideburn, then over the helix.
                float h=front-6*SmoothStep(0,1,InverseLerp(.24f,.68f,a))
                    -26*SmoothStep(0,1,InverseLerp(.57f,.99f,a))
                    -28*SmoothStep(0,1,InverseLerp(.97f,1.22f,a))
                    -22*SmoothStep(0,1,InverseLerp(1.12f,1.278f,a))
                    +22*SmoothStep(0,1,InverseLerp(1.28f,1.48f,a))
                    -48*SmoothStep(0,1,InverseLerp(1.66f,1.94f,a))
                    -29*SmoothStep(0,1,InverseLerp(1.88f,2.77f,a));
                return Acos(Clamp((h-1700)/(h>1700?top-1700:109),-1,1));
            }
            // Long loose hair goes over the pinna. The temple cap itself
            // follows the notch above it. Use a smooth lateral clearance.
            public static Vector3 ClearEar(Vector3 p){
                if(Abs(p.x)<49||Abs(p.z+5)>47||Abs(p.y-1656)>63)return p;
                float y=(p.y-1656)/49,z=(p.z+5+.19f*(p.y-1656))/32;
                float q=1-y*y-z*z;
                if(q<=0)return p;
                float reach=72+19*Sqrt(q);
                p.x=Sign(p.x)*Lerp(Abs(p.x),Max(Abs(p.x),reach),SmoothStep(0,1,q*4));
                return p;
            }
        }
    }
}
