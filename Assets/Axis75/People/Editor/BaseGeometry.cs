using UnityEngine;
using Axis75.Animals;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Axis75.Editor
{
    // Bare stylized adult body. Continuous implicit surface from neck to toes.
    public static class BaseGeometry
    {
        static float E(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
        static float G(float a,float w)=>Exp(-a*a/(w*w));
        static BoneWeight Pair(int a,int b,float t){
            if(t>.5f){(a,b)=(b,a);t=1-t;}
            return new BoneWeight{boneIndex0=a,weight0=1-t,boneIndex1=b,weight1=t};
        }
        static BoneWeight Three(int i,int j,int k,float a,float b,float c){
            if(b>a){(i,j)=(j,i);(a,b)=(b,a);}
            if(c>b){(j,k)=(k,j);(b,c)=(c,b);}
            if(b>a){(i,j)=(j,i);(a,b)=(b,a);}
            return new BoneWeight{boneIndex0=i,boneIndex1=j,boneIndex2=k,weight0=a,weight1=b,weight2=c};
        }
        static BoneWeight Weights(Vector3 p){
            float x=Abs(p.x),y=p.y,z=p.z;int s=p.x<0?0:34;
            if(y<1.082f){
                if(y<.139f){
                    if(z>.126f)return Pair(s+39,s+40,E(.165f,.204f,z));
                    if(y<.09f)return Pair(s+38,s+39,E(.082f,.135f,z));
                    return Pair(s+37,s+38,E(.142f,.076f,y));
                }
                if(y<.292f)return Pair(s+37,s+38,E(.231f,.08f,y));
                if(y<.472f)return Pair(s+37,s+36,E(.307f,.466f,y));
                if(y<.561f)return Pair(s+36,s+34,E(.465f,.565f,y));
                if(y<.701f)return Pair(s+34,s+35,E(.58f,.701f,y));
                // Weight the saddle of the pelvis before assigning a side. The two
                // medial thigh surfaces separate lower down and can move independently.
                float medial=1-E(.006f,.095f,x);
                float mid=E(.749f,.867f,y);
                float h=.901f+.036f*E(.0f,.139f,x)+.018f*E(-.066f,.08f,z)-.057f*medial;
                float limb=(1-E(h-.158f,h+.131f,y))*(1-mid*(1-E(.001f,.076f,x)));
                float twist=1-E(.701f,.79f,y);
                float lumbar=E(1.0f,1.116f,y);
                if(y>1.0f)return Three(0,s+34,1,(1-limb)*(1-lumbar),limb,(1-limb)*lumbar);
                return Three(0,s+34,s+35,1-limb,limb*(1-twist),limb*twist);
            }
            if(y>1.49f&&x<.089f)return y<1.537f?Pair(3,4,E(1.48f,1.533f,y)):Pair(4,5,E(1.536f,1.6f,y));
            if(y>1.292f&&x<.281f){
                float under=1-E(1.345f,1.487f,y);
                float arm=E(.106f+.038f*under,.294f-.032f*under,x)*E(1.31f,1.39f,y);
                float collar=E(.022f,.183f,x)*E(1.275f,1.451f,y);
                float neck=E(1.476f,1.547f,y)*(1-E(.043f,.10f,x));
                if(neck>0)return Three(3,4,s+9,(1-collar)*(1-neck),neck,collar*(1-neck));
                if(y<1.37f&&arm<.0001f)return Three(2,3,s+9,(1-collar)*(1-E(1.236f,1.369f,y)),(1-collar)*E(1.236f,1.369f,y),collar);
                return Three(s+10,s+9,3,arm,(1-arm)*collar,(1-arm)*(1-collar));
            }
            if(x>=.281f&&y>1.33f){
                if(x<.35f)return Pair(s+10,s+11,E(.274f,.35f,x));
                if(x<.434f)return Pair(s+11,s+10,E(.35f,.434f,x));
                if(x<.532f)return Pair(s+10,s+12,E(.43f,.534f,x));
                if(x<.641f)return Pair(s+12,s+13,E(.53f,.641f,x));
                return Pair(s+13,s+14,E(.695f,.749f,x));
            }
            if(y<1.116f)return Pair(0,1,E(1.0f,1.116f,y));
            if(y<1.236f)return Pair(1,2,E(1.116f,1.236f,y));
            if(y<1.369f)return Pair(2,3,E(1.236f,1.369f,y));
            return Pair(3,s+9,E(.044f,.15f,x)*E(1.347f,1.439f,y));
        }
        public static Mesh Build(Mesh template){
            var field=new AnimalSurface(new Vector3(-.801f,-.024f,-.218f),new Vector3(.801f,1.699f,.263f),.0076f);
            void Ball(float x,float y,float z,float a,float b,float c,float k=.031f)=>field.Ball(new Vector3(x,y,z),a,b,c,k);
            Ball(0,.956f,0,.161f,.115f,.116f,.031f);
            Ball(0,1.081f,.005f,.143f,.196f,.102f,.061f);
            Ball(0,1.258f,-.005f,.157f,.202f,.104f,.048f);
            Ball(0,1.383f,-.008f,.164f,.114f,.092f,.049f);
            Ball(0,1.546f,-.012f,.056f,.112f,.055f,.036f);
            for(int side=-1;side<=1;side+=2){
                Vector3 P(float x,float y,float z=0)=>new Vector3(x*side,y,z);
                void Link(Vector3 a,Vector3 b,float ra,float rb,float k=.016f,float wide=1,float deep=1)=>field.Link(a,b,ra,rb,k,wide,deep);
                Ball(side*.082f,.927f,-.048f,.084f,.105f,.078f,.02f);
                Ball(side*.074f,1.333f,.041f,.084f,.082f,.055f,.018f);
                Link(P(.028f,1.485f,-.017f),P(.171f,1.442f,-.006f),.048f,.052f,.026f,1,1.23f);
                Link(P(.179f,1.441f),P(.24f,1.438f),.064f,.059f,.015f,1,1.08f);
                Link(P(.236f,1.439f),P(.481f,1.44f),.059f,.04f,.012f,1,.95f);
                Ball(side*.348f,1.423f,.01f,.098f,.044f,.043f,.012f);
                Link(P(.473f,1.442f),P(.563f,1.44f),.038f,.045f,.014f,1,.97f);
                Link(P(.558f,1.44f),P(.733f,1.438f),.045f,.023f,.004f,1,1.17f);
                Link(P(.095f,.920f),P(.093f,.721f,.012f),.084f,.073f,.018f,.963f,1.17f);
                Link(P(.093f,.723f,.012f),P(.092f,.51f,.015f),.074f,.049f,.005f,.96f,1.14f);
                Ball(.092f*side,.523f,.048f,.036f,.039f,.033f,.01f);
                Link(P(.092f,.509f,.017f),P(.092f,.362f,-.007f),.047f,.056f,.012f,.91f,1.12f);
                Link(P(.092f,.36f,-.007f),P(.092f,.098f),.056f,.032f,.004f,.87f,1.08f);
                Link(P(.092f,.107f),P(.092f,.044f,-.009f),.033f,.042f,.012f,.88f,1.16f);
                Link(P(.092f,.062f),P(.092f,.033f,.128f),.043f,.033f,.015f,1,.96f);
                Ball(.092f*side,.031f,.131f,.05f,.03f,.056f,.008f);
                for(int toe=0;toe<5;toe++){
                    float cx=.056f+toe*.0182f,r=.0145f-toe*.00151f;
                    Link(P(cx,.025f,.154f),P(cx+(toe-1.6f)*.002f,.017f,.201f-.002f*toe*toe),r+.004f,r,.003f,.88f,1.13f);
                }
            }
            field.CarveSaddle();
            var v=new List<Vector3>();var indices=new List<int>();field.Emit(v,indices);
            var accum=new Vector3[v.Count];var hits=new int[v.Count];
            for(int j=0;j<indices.Count;j++)hits[indices[j]]+=2;
            for(int pass=0;pass<14;pass++){
                System.Array.Clear(accum,0,v.Count);
                for(int j=0;j<indices.Count;j+=3){
                    int a=indices[j],b=indices[j+1],c=indices[j+2];
                    accum[a]+=v[b]+v[c];accum[b]+=v[a]+v[c];accum[c]+=v[b]+v[a];
                }
                for(int j=0;j<v.Count;j++)if(hits[j]>0&&v[j].y>.105f)
                    v[j]=Vector3.Lerp(v[j],accum[j]/hits[j],.61f);
            }
            var weights=new List<BoneWeight>();var uv=new List<Vector2>();
            for(int j=0;j<v.Count;j++){
                var p=v[j];float x=Abs(p.x),y=p.y;
                float front=E(.033f,.092f,p.z);
                p.x*=1+.047f*G(y-1.11f,.144f)-.025f*G(y-.916f,.135f);
                p.z-=.007f*front*G(x,.012f)*G(y-1.068f,.011f);
                p.z+=.009f*G(x,.019f)*G(y-.916f,.091f)*E(-.04f,-.117f,p.z);
                p.z+=.005f*front*G(y-1.449f+x*.086f,.011f)*G(x-.088f,.065f);
                if(y<.014f)p.y=Max(.001f,y*.89f);
                v[j]=p;weights.Add(Weights(p));uv.Add(new Vector2(.5f+p.x*.505f,p.y/1.82f));
            }
            // Reuse the existing articulated fingers and palm only.
            var hand=template.vertices;var bw=template.boneWeights;var map=new Dictionary<int,int>();
            var src=template.GetTriangles(2);
            for(int j=0;j<src.Length;j+=3)if(Abs(hand[src[j]].x)>.691f&&hand[src[j]].y>1.30f){
                for(int i=0;i<3;i++){
                    int orig=src[j+i];
                    if(!map.TryGetValue(orig,out int k)){
                        k=v.Count;map[orig]=k;var p=hand[orig];
                        v.Add(p);weights.Add(bw[orig]);uv.Add(new Vector2(.5f+p.x*.505f,p.y/1.82f));
                    }
                    indices.Add(k);
                }
            }
            Mesh m=new Mesh{name="Axis Base Body"};
            if(v.Count>65534)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);m.SetUVs(0,uv);m.boneWeights=weights.ToArray();m.bindposes=template.bindposes;
            m.SetTriangles(indices,0);m.RecalculateNormals();m.RecalculateBounds();
            return BodyGeometry.AddProfiles(m,v);
        }
    }
}
