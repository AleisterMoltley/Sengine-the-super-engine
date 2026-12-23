using UnityEngine;
using static UnityEngine.Mathf;
namespace Axis75.Animals
{
    internal sealed class AnimalCoat
    {
        readonly AnimalFrame f;readonly AnimalShape a;
        public const int Ink=0,Nose=1,Iris=2,Glint=3,Ear=4,Pink=5,Hair=6,Leather=7;
        public AnimalCoat(AnimalFrame frame){f=frame;a=frame.a;}
        // One bilinear swatch carries the coat, the other strip contains face details.
        public static Vector2 Detail(int color)=>new Vector2((color+.5f)/16f,.94f);
        public static Vector2 Mix(float mark,float white)=>new Vector2(.04f+.92f*Clamp01(mark),.04f+.76f*Clamp01(white));
        public Texture2D Texture(){
            const int n=128;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Coat",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var c=new Color32[n*n];
            var swatch=new[]{AnimalBreeds.Hex("17141a"),AnimalBreeds.Hex(f.cat?"b86c69":"2d282a"),a.iris,Color.white,
                AnimalBreeds.Hex(f.cat?"ca8c86":"9e6d5f"),AnimalBreeds.Hex("cc7777"),AnimalBreeds.Hex("e1d6c6"),AnimalBreeds.Hex("52433c"),
                AnimalBreeds.Hex("e9e5d9"),Color.Lerp(a.iris,Color.black,.53f),Color.Lerp(a.iris,Color.white,.37f),AnimalBreeds.Hex("51282a"),
                AnimalBreeds.Hex("ebe3d2"),AnimalBreeds.Hex("48332b"),AnimalBreeds.Hex("99605c"),AnimalBreeds.Hex("121217")};
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=((x+.5f)/n-.04f)/.92f,v=((y+.5f)/n-.04f)/.76f;
                c[y*n+x]=y>=111?swatch[x/8]:Color.Lerp(Color.Lerp(a.coat,a.contrast,u),a.white,v);
            }
            tex.SetPixels32(c);tex.Apply();return tex;
        }
        static float Ramp(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
        static float Gauss(float x,float s)=>Exp(-x*x/(s*s));
        float Noise(float x,float y)=>Mathf.PerlinNoise(x+a.seed*.0311f+32,y+a.seed*.068f+13);
        public Vector2 At(Vector3 v,bool face=false,bool tail=false)
        {
            float x=v.x,y=v.y,z=v.z,ax=Abs(x),s=a.patternScale;
            Vector3 local=v-f.p[6];float u=local.x/f.rx,r=Abs(u),q=local.y/f.ry,d=local.z/f.rz;
            float top=y-f.h,zz=z/f.front;
            float w=0,m=0;
            float noise=Noise(5*x+9*z,8*y-2*z);
            float under=Ramp(-.28f,-.5f,top),leg=Ramp(f.h*.55f,f.h*.24f,y);
            float blaze=Ramp(.22f,.055f,r)*Ramp(.86f,.02f,q)*Ramp(.42f,.79f,d);
            float jaw=Ramp(-.26f,-.68f,q);
            float throat=Ramp(.60f,1.34f,zz)*Ramp(-.04f,-.31f,top);
            float chest=Max(under*.84f,throat);
            float fleck=Noise((z+x*.75f)*9*s,(y+x*.34f)*9*s);
            float tab=Cos((face?u*.68f:z+x*.35f)*s*36+4*noise+2*Sin(11*y));
            switch(a.markings){
              case Markings.Saddle:case Markings.Tricolor:
                m=face?(a.markings==Markings.Saddle?Max(Ramp(.43f,1.34f,d)*Ramp(.3f,-.21f,q),.32f*Ramp(.08f,.64f,q)):0)
                  :Ramp(-.31f,-.23f,top+.08f*noise-.15f*Pow(Abs(zz+.05f),3));
                if(tail)m=.8f;break;
              case Markings.Bicolor:m=.25f*noise;break;
              case Markings.Mask:
                m=face?Max(Ramp(.48f,.78f,q),Ramp(.61f,.22f,r)*Ramp(-.01f,.56f,q)):Ramp(-.23f,-.03f,top)*.71f;
                if(face)w=Max(Ramp(-.04f,-.28f,q),Max(Gauss(r-.53f,.31f)*Gauss(q-.03f,.42f),blaze*.68f));
                else w=Max(chest,leg);break;
              case Markings.Points:
                m=face?Ramp(1.17f,.53f,Sqrt(u*u+(q+.24f)*(q+.24f)))*Ramp(-.1f,.57f,d):Max(leg,.09f+noise*.1f);
                if(tail)m=1;break;
              case Markings.Tabby:
                if(face){m=Max(.62f*Ramp(.15f,.4f,q)*Ramp(-.45f,.39f,tab),.78f*Ramp(.52f,.94f,r)*Ramp(.23f,.58f,Sin(26*q+5*r)));w=jaw*.5f;}
                else m=.13f+.73f*Ramp(-.19f,.6f,leg>.55f?Cos(y*65):tab)*(.4f+.55f*noise);
                if(tail)m=.45f+.55f*Cos((y-z)*39*s);break;
              case Markings.Spots:case Markings.Rosettes:
                m=Ramp(.57f,.69f,fleck);
                if(a.markings==Markings.Rosettes)m*=1-.62f*Ramp(.72f,.81f,fleck);
                break;
              case Markings.Merle:m=Ramp(.48f,.56f,noise+.12f*(fleck-.5f));break;
              case Markings.Calico:
                float patch=Noise(x*3+z*3,y*3-x*2);
                m=Ramp(.5f,.56f,patch);w=Ramp(.445f,.35f,patch);break;
              case Markings.Brindle:m=.85f*Ramp(-.12f,.58f,Sin((z-y*.34f)*58*s+5*noise));break;
              case Markings.Tan:
                m=face?Max(Gauss(q-.30f,.139f)*Gauss(r-.53f,.27f),Ramp(-.16f,-.47f,q)*Ramp(.2f,.72f,d)):Max(leg,chest*.78f);break;
            }
            if(!tail){
                if(a.bib>0)w=Max(w,face?Max(blaze,jaw)*a.bib:Max(throat*1.35f,under*.8f)*a.bib*(1-leg));
                if(a.socks>0&&!face)w=Max(w,Ramp(.078f+a.socks*.29f,.04f+a.socks*.23f,y)*Min(1,a.socks*3f));
            }
            return Mix(m,w);
        }
    }
}
