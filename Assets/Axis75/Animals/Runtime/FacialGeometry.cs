using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Axis75.Animals
{
    public sealed partial class AnimalMesh
    {
        readonly Dictionary<string,Dictionary<int,Vector3>> shapes=new Dictionary<string,Dictionary<int,Vector3>>();
        void Morph(string name,int vertex,Vector3 delta){
            if(delta.sqrMagnitude<1e-14f)return;
            if(!shapes.TryGetValue(name,out var entries))shapes.Add(name,entries=new Dictionary<int,Vector3>());
            entries[vertex]=delta;
        }
        void ApplyShapes(Mesh mesh,float unit){
            if(shapes.Count==0)return;
            var basis=mesh.normals;var work=pos.ToArray();
            foreach(var pair in shapes){
                var delta=new Vector3[pos.Count];
                foreach(var kv in pair.Value){delta[kv.Key]=kv.Value*unit;work[kv.Key]=pos[kv.Key]+delta[kv.Key];}
                mesh.SetVertices(work);mesh.RecalculateNormals();var normals=mesh.normals;
                for(int i=0;i<normals.Length;i++)normals[i]-=basis[i];
                foreach(var kv in pair.Value)work[kv.Key]=pos[kv.Key];
                mesh.SetVertices(pos);mesh.normals=basis;
                mesh.AddBlendShapeFrame(pair.Key,100,delta,normals,null);
            }
            mesh.RecalculateBounds();
        }
        void Quad(int a,int b,int c,int d,bool flip=false){Face(a,b,c,flip);Face(c,b,d,flip);}
        void Eye(Vector3 centre,float sign,int joint,int head,float radius,Vector2 skin,float yaw,float iris,bool feline,bool lite,bool human=false){
            Quaternion orient=Quaternion.Euler(human?-.34f:0,sign*yaw,0);
            Vector3 u=orient*X,w=orient*Z;
            Vector3 Pt(float x,float y,float z)=>centre+radius*(x*u+y*Y+z*w);
            var ball=Skin(joint);var baseSkin=Skin(head);
            Oval(centre,Vector3.one*radius,ball,human?8:9,n:lite?18:40);
            if(human){
                // Use a continuous row of the sclera ramp. The outer
                // corners are warmer and darker than the central field.
                for(int k=pos.Count-842;k<pos.Count;k++){
                    var local=(pos[k]-centre)/radius;
                    uv[k]=new Vector2(.51f+.046f*Clamp01(1.14f*Abs(local.x)+.74f*Max(0,local.y)+.41f*Abs(local.y)),.876f);
                }
            }
            int steps=lite?28:72;
            int first=pos.Count;
            for(int layer=0;layer<9;layer++){
                for(int j=0;j<steps;j++){
                    float a=PI*2*j/steps;
                    float frac=layer==0?.02f:layer==1?(human?.357f:.42f):layer==2?(human?.40f:.455f):layer==3?.51f:layer==4?.64f:layer==5?.84f:layer==6?.93f:layer==7?.96f:1;
                    float dx=Cos(a)*iris*frac*(feline&&layer<3?.53f:1),dy=Sin(a)*iris*frac*(feline&&layer<3?1.55f:1);
                    float depth=Sqrt(Max(0,1.023f-dx*dx-dy*dy));
                    int color=layer<2?15:layer==2?9:layer>6?9:layer==6?2:Sin(13*j+layer*.34f)>.45f?10:Cos(7*j+.31f)>.39f?9:2;
                    float tone=layer<2?.04f:layer==2?.29f:layer>6?.21f:
                        .71f+.18f*Sin(13*j+layer*.34f)+.091f*Cos(7*j+.31f)
                        -.22f*Max(0,Sin(a))+.07f*Sin(3*j+layer);
                    int id=Add(Pt(dx,dy,depth),ball,human?new Vector2(tone,.847f):D(color));
                    if(layer==1||layer==2){
                        float ex=dx*(feline?2:1.39f),ey=dy*(feline?1:1.3f);
                        Morph("Pupil",id,Pt(ex,ey,Sqrt(Max(0,1.025f-ex*ex-ey*ey)))-pos[id]);
                    }
                    int next=first+layer*steps+(j+1)%steps;
                    if(layer>0)Quad(id-steps,id,next-steps,next);
                }
            }
            int cap=Add(Pt(0,0,1.013f),ball,human?new Vector2(.04f,.847f):D(15));
            for(int j=0;j<steps;j++)Face(cap,first+j,first+(j+1)%steps);
            Oval(Pt(-.151f,.175f,.994f),new Vector3(human?.065f:.089f,human?.062f:.078f,.032f)*radius,ball,3,n:12,rot:orient);
            Oval(Pt(.122f,-.076f,1.017f),new Vector3(.032f,.033f,.017f)*radius,ball,3,n:8,rot:orient);
            if(human){
                HumanLids(centre,sign,radius,baseSkin);
                return;
            }
            // Each lid travels over the globe. Intermediate and closed targets preserve its convex outline.
            int cols=lite?14:38,rows=lite?5:12;
            string side=sign<0?"L":"R";
            for(int half=0;half<2;half++){
                int start=pos.Count;float direction=half==0?1:-1;
                for(int j=0;j<=rows;j++)for(int k=0;k<=cols;k++){
                    float a=PI*(k/(float)cols-.5f),x=Sin(a),y=Cos(a),v=j/(float)rows;
                    float aperture=half==0?.66f:.59f;
                    float tilt=sign*x*.104f;
                    Vector3 Surface(float blink){
                        float rim=Lerp(direction*aperture,-.076f,blink)+tilt;
                        float t=Asin(Clamp(rim,-.98f,.98f));
                        float phi=Lerp(t,direction*2.00f,Pow(v,1.20f));
                        float reach=1.052f+.32f*v+.162f*Sin(v*PI);
                        return Pt(x*(1.042f+.37f*v),Sin(phi)*y*reach,Cos(phi)*y*reach);
                    }
                    var pt=Surface(0);
                    var sw=j==0||j==1&&half==0?D(0):skin;
                    int id=Add(pt,baseSkin,sw);
                    Morph("LidHalf"+side,id,Surface(.55f)-pt);
                    Morph("Blink"+side,id,Surface(1)-pt);
                    if(k>0&&j>0)Quad(id-cols-2,id-cols-1,id-1,id,half==1);
                }
            }
        }
        void Muzzle(Vector3 tip,Vector3 lower,BoneWeight head,BoneWeight jaw,float x,float y,float z,float width){
            float len=Max(.14f*z,(tip.z-p[7].z)*.68f);
            var centre=lower-Z*len*.60f;
            Oval(centre-Y*y*.019f,new Vector3(x*width*.72f,y*.086f,len*.69f),Skin(7,6,.45f),11,n:26);
            int first=pos.Count;
            Oval(lower-Y*y*.032f-Z*z*.245f,new Vector3(x*width*.60f,y*.071f,z*.213f),jaw,5,n:28);
            for(int k=first;k<pos.Count;k++){
                float s=E(lower.z-z*.34f,lower.z+z*.10f,pos[k].z);
                Morph("Tongue",k,(Z*.51f-Y*.21f)*z*s);
            }
            for(int j=-1;j<=1;j+=2){
                for(int tooth=0;tooth<4;tooth++){
                    float u=(tooth+.5f)/4,dx=width*x*(.15f+.51f*u);
                    Vector3 pt=lower+new Vector3(j*dx,.089f*y,-z*(.175f+u*.147f));
                    Line(pt,pt-Y*y*(tooth==3?.142f:.098f),.055f*y,.012f*y,head,12,10);
                }
            }
            for(int k=0;k<first;k++){
                var d=pos[k]-tip;float w=E(-z*.41f,-z*.05f,d.z)*E(.14f,-.09f,d.y/y)*E(-.43f,-.19f,d.y/y)*E(.03f,.42f,Abs(d.x)/x);
                if(w>.001f){Morph("Smile",k,Y*(.116f*y*w));Morph("Round",k,Z*(.065f*z*w));
                    Morph("Frown",k,-Y*(.082f*y*w));Morph("Wide",k,X*(Sign(d.x)*.084f*x*w));}
            }
        }
    }
}
