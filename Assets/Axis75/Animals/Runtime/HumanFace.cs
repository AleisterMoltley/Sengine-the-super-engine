using UnityEngine;
using static UnityEngine.Mathf;
namespace Axis75.Animals
{
    public sealed partial class AnimalMesh
    {
        AnimalMesh(){ }
        static readonly float[,] Profile={
            {1.56f,.014f,.025f,.061f},{1.566f,.034f,.043f,.046f},{1.578f,.049f,.064f,.024f},{1.59f,.059f,.077f,.011f},
            {1.61f,.065f,.087f,.002f},{1.63f,.068f,.094f,-.004f},{1.66f,.075f,.099f,-.007f},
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
            return .009f*Gauss(a-.036f,.023f)*Gauss(y-1.653f,.018f)
             -.0015f*Gauss(a-.032f,.018f)*Gauss(y-1.683f,.013f)
             +.005f*Gauss(a-.036f,.022f)*Gauss(y-1.702f+.078f*a,.009f)
             +nose*(.014f*Gauss(a,.0094f)*Gauss(y-1.663f,.032f)
             +.014f*Gauss(a,.0102f)*Gauss(y-1.6445f,.008f)
             +.012f*Gauss(a-.0108f,.006f)*Gauss(y-1.6405f,.0062f)
             -.003f*Gauss(a-.007f,.003f)*Gauss(y-1.636f,.003f))
             +.004f*Gauss(a,.026f)*Gauss(y-1.613f,.016f)
             +.0018f*Gauss(a-.004f,.0028f)*Gauss(y-1.629f,.0085f)
             -.0017f*Gauss(a-.022f,.0035f)*Gauss(y-1.616f,.011f)
             +.0039f*Gauss(a,.021f)*Gauss(y-1.58f,.011f);
        }
        static float Front(float x,float y){float r=x/Prof(y,1);return Prof(y,3)+Prof(y,2)*Sqrt(Max(0,1-r*r))+Contour(x,y,0);}
        void HumanExpression(int k,float x,float y,float z,float front){
            float ax=Abs(x),mouth=Gauss(ax,.034f)*Gauss(y-1.613f,.018f)*front;
            float corner=Gauss(ax-.023f,.013f)*Gauss(y-1.613f,.014f)*front;
            float eyebrow=Gauss(ax-.034f,.022f)*Gauss(y-1.701f,.0095f)*front;
            float cheek=Gauss(ax-.038f,.02f)*Gauss(y-1.652f,.017f)*front;
            float sign=Sign(x);
            Morph("Smile",k,new Vector3(sign*corner*.006f,corner*.008f+cheek*.0037f,-corner*.002f+cheek*.003f));
            Morph("Frown",k,new Vector3(-sign*corner*.002f,-corner*.005f,0));
            Morph("Round",k,new Vector3(-x*.53f*mouth,0,.009f*mouth));
            Morph("Wide",k,new Vector3(x*.39f*mouth,0,0));
            Morph("Puff",k,Z*cheek*.008f+X*sign*cheek*.004f);
            Morph(sign<0?"BrowL":"BrowR",k,Y*.009f*eyebrow);
            Morph("BrowDown",k,new Vector3(-sign*.002f,-.005f,.001f)*eyebrow);
            Morph("Nose",k,new Vector3(sign*.003f,.002f,.002f)*Gauss(ax-.013f,.009f)*Gauss(y-1.64f,.009f)*front);
            float jaw=E(1.652f,1.58f,y)*E(.012f,.056f,ax);
            Morph("SoftFace",k,new Vector3(-.007f*sign*jaw,0,-.002f*Gauss(ax,.017f)*Gauss(y-1.647f,.015f)*front));
        }
        void HumanHead()
        {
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
                    float y=h+(.002f*Gauss(ax-.023f,.006f)-.0007f*Gauss(ax,.003f))*Gauss(h-1.612f,.009f)*front;
                    float z=z0+Cos(t)*rz+front*Contour(x,h,0);
                    float socket=E(1.24f,.71f,Sqrt(Pow((ax-.032f)/.0141f,2)+Pow((y-1.684f)/.0069f,2)))*front;
                    z=Lerp(z,.077f-(ax-.032f)*.39f,socket);
                    float lip=E(.026f,.019f,ax)*front;
                    float open=j>39?0:1;
                    float weight=E(1.631f,1.594f,h)*E(-.064f,.026f,z);
                    weight=Lerp(weight,open,lip*Gauss(h-1.612f,.012f));
                    float blush=.14f*Gauss(ax-.043f,.022f)*Gauss(y-1.65f,.016f)*front;
                    int id=Add(new Vector3(x,y,z),Skin(5,6,weight),AnimalCoat.Mix(blush,0));
                    HumanExpression(id,x,y,z,front);
                    if(j>0&&!(j==40&&front>.5f&&ax<.0248f)){int next=first+j*n+(l+1)%n;Quad(id-n,next-n,id,next);}
                }
            }
            // Upper and lower vermilion strips, bound separately. The opening exposes teeth and tongue.
            for(int half=0;half<2;half++){
                bool upper=half==0;
                for(int j=0;j<=12;j++)for(int k=0;k<=64;k++){
                    float t=k/32f-1,x=t*.0265f,ax=Abs(x),s=Sin(j/12f*PI);
                    float border=1.612f+.002f*Gauss(ax-.023f,.006f)-.0007f*Gauss(ax,.003f);
                    float thickness=(upper?.0057f+.0024f*Gauss(ax-.007f,.005f):.0081f)*(1-t*t);
                    float y=border+(upper?1:-1)*thickness*(j/12f-.045f);
                    float z=Front(x,y)+(.0025f*(1-j/12f)+.0027f*s)*(1-t*t)+.00023f;
                    int id=Add(new Vector3(x,y,z),Skin(5,6,Lerp(.53f,upper?0:1,E(.0265f,.019f,ax))),AnimalCoat.Mix(.82f-.14f*s,0));
                    HumanExpression(id,x,y,z,1);
                    Morph("Press",id,Y*(upper?-.0014f:.0014f)*(1-t*t));
                    if(k>0&&j>0)Quad(id-66,id-65,id-1,id,!upper);
                }
            }
            Oval(new Vector3(0,1.603f,.076f),new Vector3(.026f,.017f,.012f),Skin(5,6,.45f),11,n:34);
            int tongue=pos.Count;
            Oval(new Vector3(0,1.602f,.075f),new Vector3(.015f,.005f,.011f),jaw,5,n:28);
            for(int i=tongue;i<pos.Count;i++)Morph("Tongue",i,new Vector3(0,.0017f,.0095f)*E(.076f,.09f,pos[i].z));
            for(int j=0;j<2;j++)for(int nTooth=-3;nTooth<3;nTooth++){
                float t=(nTooth+.5f)*.0065f;
                Oval(new Vector3(t,j==0?1.6148f:1.6069f,.0855f-21*t*t),new Vector3(.0036f,.0047f,.0025f),j==0?head:jaw,12,n:14);
            }
            for(int i=0;i<2;i++){
                float sign=i==0?-1:1;
                Vector3 eye=new Vector3(sign*.032f,1.684f,.0716f);
                Eye(eye,sign,i==0?7:41,5,.0133f,skin,12,.456f,false,false,true);
                Vector3 nostril=new Vector3(.009f*sign,1.6382f,Front(.009f,1.6382f)-.00022f);
                Oval(nostril,new Vector3(.0031f,.00154f,.0014f),head,11,n:16,rot:Quaternion.Euler(0,0,sign*-17));
                int brow=pos.Count;
                Tube(32,10,(j,t)=>{
                    float v=j/31f,x=sign*(.013f+.041f*v),y=1.6995f+.0049f*Sin(PI*v)-.003f*v;
                    float fat=(.42f+.58f*Sin(PI*Pow(v,.65f)))*(1-.67f*v);
                    return new Vector3(x,y+.0039f*Cos(t)*fat,Front(x,y)+.0012f+Sin(t)*.00165f*fat);
                },(j,v)=>head,(j,v)=>D(13),sign<0);
                for(int k=brow;k<pos.Count;k++)Morph(i==0?"BrowL":"BrowR",k,Y*.008f);
                for(int k=brow;k<pos.Count;k++)Morph("BrowDown",k,new Vector3(-.002f*sign,-.004f,.001f));
                var ear=new Vector3(.075f*sign,1.658f,-.006f);
                Oval(ear,new Vector3(.011f,.032f,.018f),head,n:26,color:skin);
                Oval(ear+new Vector3(.009f*sign,0,.005f),new Vector3(.003f,.019f,.009f),head,n:24,color:AnimalCoat.Mix(.51f,0));
                for(int j=0;j<26;j++){
                    Vector3 Curve(int k)=>ear+new Vector3(sign*.0078f,.026f*Cos(k*.212f),.014f*Sin(k*.212f));
                    Line(Curve(j),Curve(j+1),.0025f,.0025f,head,4,8);
                }
            }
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
            texture=new AnimalCoat(new AnimalFrame(new AnimalShape{coat=AnimalBreeds.Hex("c6b5a3"),contrast=AnimalBreeds.Hex("9d534f"),iris=AnimalBreeds.Hex("538788")})).Texture();
            texture.name="Face Palette";return mesh;
        }
    }
}
