using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Axis75.Animals
{
    public sealed partial class AnimalMesh
    {
        readonly AnimalFrame f;readonly AnimalShape a;readonly Vector3[] p;
        readonly AnimalCoat coat;readonly List<Vector3> pos=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();readonly List<int> tri=new List<int>();readonly List<BoneWeight> weights=new List<BoneWeight>();
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        public AnimalMesh(AnimalFrame frame){f=frame;a=frame.a;p=f.p;coat=new AnimalCoat(f);}
        static float E(float low,float high,float x)=>SmoothStep(0,1,InverseLerp(low,high,x));
        static BoneWeight Skin(int b,int other=0,float t=0){
            t=Clamp01(t);
            if(t>.5f){int temp=b;b=other;other=temp;t=1-t;}
            return new BoneWeight{boneIndex0=b,boneIndex1=t>0?other:0,weight0=1-t,weight1=t};
        }
        static BoneWeight Mix(BoneWeight root,BoneWeight limb,float t){
            if(t<=0)return root;if(t>=1)return limb;
            float total=Max(.0001f,root.weight0+root.weight1);
            root.weight0/=total;root.weight1/=total;
            var w=new BoneWeight{boneIndex0=root.boneIndex0,boneIndex1=root.boneIndex1,boneIndex2=limb.boneIndex0,boneIndex3=limb.boneIndex1,
                weight0=root.weight0*(1-t),weight1=root.weight1*(1-t),weight2=limb.weight0*t,weight3=limb.weight1*t};
            void Order(ref int ai,ref int bi,ref float av,ref float bv){if(av<bv){(ai,bi)=(bi,ai);(av,bv)=(bv,av);}}
            int i=w.boneIndex0,j=w.boneIndex1,k=w.boneIndex2,l=w.boneIndex3;
            float b=w.weight0,c=w.weight1,d=w.weight2,e=w.weight3;
            Order(ref i,ref k,ref b,ref d);Order(ref j,ref l,ref c,ref e);Order(ref j,ref k,ref c,ref d);
            return new BoneWeight{boneIndex0=i,boneIndex1=j,boneIndex2=k,boneIndex3=l,weight0=b,weight1=c,weight2=d,weight3=e};
        }
        BoneWeight BodyWeight(Vector3 v){
            float z=v.z,h=f.h,ax=Abs(v.x),y=v.y;
            BoneWeight spine;
            if(z<p[1].z)spine=Skin(0,1,E(p[0].z,p[1].z,z));
            else if(z<0)spine=Skin(1,2,E(p[1].z,0,z));
            else spine=Skin(2,3,E(0,p[3].z,z));
            float neck=E(f.front-.16f,f.front+.17f,z+(y-h)*.51f);
            if(neck>0){
                float along=(y-h)+.69f*(z-f.front);
                var w=along<.129f?Skin(4,5,E(-.145f,.129f,along)):Skin(5,6,E(.129f,.30f,along));
                spine=Mix(spine,w,neck);
            }
            bool front=z>0;
            int k=(front?24:34)+(v.x>0?5:0);
            float dz=Abs(z-(front?f.front:f.rear));
            float side=E(f.bodyR*.12f,f.bodyR*.77f,ax);
            float high=E(h-.08f,h-.35f,y);
            float influence=E(.31f,.105f,dz)*side*high;
            float full=E(h*.64f,h*.43f,y);
            influence=Lerp(influence,E(.265f,.11f,dz),full);
            if(influence<.0001f)return spine;
            BoneWeight limb;
            if(front){
                if(y>p[k+1].y)limb=Skin(k,k+1,E(p[k].y,p[k+1].y,y));
                else if(y>p[k+2].y-.085f*h)limb=Skin(k+1,k+2,E(p[k+2].y+.08f*h,p[k+2].y-.085f*h,y));
                else limb=Skin(k+2,k+3,E(p[k+3].y+.058f*h,p[k+3].y-.056f*h,y));
            }else{
                limb=y>p[k+1].y-.08f*h?Skin(k,k+1,E(p[k+1].y+.112f*h,p[k+1].y-.08f*h,y)):
                    Skin(k+1,k+2,E(p[k+2].y+.062f*h,p[k+2].y-.06f*h,y));
            }
            return Mix(spine,limb,influence);
        }
        void Hull(bool lite)
        {
            var field=new AnimalSurface(f,lite?.034f:.0205f);
            float r=f.bodyR,h=f.h,b=f.front;
            float depth=Min(h*.345f,.247f*a.chest+.018f*a.fluff);
            float waist=depth*Lerp(.93f,.59f,a.tuck);
            field.Ball(new Vector3(0,h-depth,b*.75f),r,depth,.36f+b*.15f,.031f);
            field.Ball(new Vector3(0,h-.215f*b/.427f*.18f-waist,0),r*.81f,waist,b*.91f,.092f);
            field.Ball(new Vector3(0,h-.214f,-b*.92f),r*.92f,Min(.209f,h*.314f),.243f,.078f);
            field.Link(new Vector3(0,h-.114f,-b),new Vector3(0,h-.095f,b),.105f,.109f,.052f,.88f);
            float neck=.125f*a.head+.045f*a.fluff;
            field.Link(p[3],p[6]-Z*.041f,Min(.201f,neck+.049f),neck*.847f,.073f,.92f);
            field.Ball(new Vector3(0,h-.19f,b+.065f),r*.83f,depth*.83f,.145f+.069f*a.fluff,.062f);
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                float width=Clamp(.88f*a.build+.22f*a.fluff,.70f,1.30f);
                int k=i*5+24;
                field.Link(p[k]+X*s*.022f,p[k+1],.083f*width,.094f*width,.052f,.88f,1.26f);
                field.Link(p[k+1],p[k+2],.086f*width,.059f*width,.034f,.88f,1.16f);
                field.Link(p[k+2],p[k+3],.064f*width,.046f*width,.018f,.89f,1.02f);
                field.Link(p[k+3],p[k+4]+Y*.015f,.043f*width,.043f*width,.012f,1.02f);
                k+=10;
                field.Ball(p[k]+new Vector3(0,-.037f,-.015f),.106f*width,.156f,.149f*width,.063f);
                field.Link(p[k],p[k+1],.129f*width,.07f*width,.033f,.806f,1.17f);
                field.Link(p[k+1],p[k+2],.074f*width,.043f*width,.024f,.91f,1.01f);
                field.Link(p[k+2],p[k+3]+Y*.015f,.046f*width,.045f*width,.015f,.95f);
            }
            field.Emit(pos,tri);
            foreach(var pt in pos){weights.Add(BodyWeight(pt));uv.Add(coat.At(pt));}
        }
        int Add(Vector3 v,BoneWeight bone,Vector2 color){
            pos.Add(v);weights.Add(bone);uv.Add(color);return pos.Count-1;
        }
        void Face(int a,int b,int c,bool reverse=false){tri.Add(a);tri.Add(reverse?c:b);tri.Add(reverse?b:c);}
        static Vector2 D(int m)=>AnimalCoat.Detail(m);
        // A right-handed ring frame has cross(U,V) along the positive path.
        void Tube(int rows,int n,Func<int,float,Vector3> point,Func<int,Vector3,BoneWeight> weight,Func<int,Vector3,Vector2> color,bool flip=false){
            int start=pos.Count;
            for(int j=0;j<rows;j++){
                Vector3 centre=Vector3.zero;
                for(int k=0;k<n;k++){
                    var v=point(j,k*PI*2/n);centre+=v;Add(v,weight(j,v),color(j,v));
                    int x=start+j*n+k,y=start+j*n+(k+1)%n;
                    if(j>0){Face(x-n,y-n,x,flip);Face(x,y-n,y,flip);}
                }
            }
            foreach(int j in new[]{0,rows-1}){
                Vector3 centre=Vector3.zero;
                for(int k=0;k<n;k++)centre+=pos[start+j*n+k];
                centre/=n;
                int id=Add(centre,weight(j,centre),color(j,centre));
                for(int k=0;k<n;k++)Face(id,start+j*n+k,start+j*n+(k+1)%n,flip^(j==0));
            }
        }
        void Oval(Vector3 o,Vector3 radii,BoneWeight w,int swatch=-1,bool face=false,int n=16,Quaternion? rot=null,Vector2? color=null)
        {
            int rows=Max(n/2,6);Quaternion rotation=rot??Quaternion.identity;
            Tube(rows+1,n,(j,t)=>{
                float phi=((float)j/rows-.5f)*PI*.981f;
                return o+rotation*new Vector3(radii.x*Cos(t)*Cos(phi),radii.y*Sin(t)*Cos(phi),radii.z*Sin(phi));
            },(j,v)=>w,(j,v)=>color??(swatch<0?coat.At(v,face):D(swatch)));
        }
        void Line(Vector3 a,Vector3 b,float ra,float rb,BoneWeight w,int color,int n=6){
            Vector3 tangent=(b-a).normalized,u=Vector3.Cross(tangent,Abs(tangent.y)>.9f?Z:Y).normalized,v=Vector3.Cross(tangent,u);
            Tube(2,n,(j,t)=>(j==0?a:b)+(u*Cos(t)+v*Sin(t))*(j==0?ra:rb),(j,x)=>w,(j,x)=>D(color));
        }
        void Feet(){
            for(int i=0;i<4;i++){
                bool rear=i>=2;int id=rear?37+(i-2)*5:28+i*5;
                Vector3 foot=p[id];float r=f.paw;
                Oval(foot+Z*.46f*r,new Vector3(1.09f,.985f,1.35f)*r,Skin(id),n:16);
                for(int j=0;j<4;j++){
                    float x=(j-1.5f)*.49f;
                    Vector3 toe=foot+new Vector3(x,-.37f,1.41f-.32f*Abs(x))*r;
                    Oval(toe,new Vector3(.339f,.619f,.71f)*r,Skin(rear?id+1:id),n:10);
                }
            }
        }
        void Tail(){
            float thick=(f.cat?.037f:.04f)*a.tailWidth*(1+.79f*a.fluff)*Lerp(.54f,1,Clamp01(a.tail*3));
            Tube(28,14,(j,t)=>{
                float r=j/27f;int k=Min(j/3,8);float v=j/3f-k;
                Vector3 o=Vector3.Lerp(p[14+k],p[15+k],v);
                Vector3 dir=Vector3.Lerp((p[Min(23,15+k)]-p[Max(14,13+k)]).normalized,(p[Min(23,16+k)]-p[14+k]).normalized,v).normalized;
                Vector3 up=Vector3.Cross(dir,X);
                float radius=thick*(1.16f-.57f*r+.33f*a.fluff*Sin(PI*r))*(1-.89f*E(.91f,1,r));
                return o+radius*(X*Cos(t)+up*Sin(t));
            },(j,v)=>Skin(14+j/3,Min(23,15+j/3),(j%3)/3f),(j,v)=>
                j>=25&&(a.markings==Markings.Tricolor||a.markings==Markings.Bicolor)?AnimalCoat.Mix(0,1):coat.At(v,false,true));
        }
        void Ears(){
            for(int i=0;i<2;i++){
                int k=10+i*2;float s=i==0?-1:1;bool drop=a.ears==EarForm.Drop,fold=a.ears==EarForm.Fold,rose=a.ears==EarForm.Rose;
                float len=f.ry*a.earSize*(drop?1.53f:rose?.81f:fold?1.16f:.86f);
                float wid=f.rx*(drop?.53f:.39f)*Sqrt(a.earSize);
                Vector3 At(float v,float lateral,float depth){
                    float spread,up,z;
                    if(drop){spread=.35f*(1-Exp(-v*10))+.08f*v;up=.13f*Sin(v*PI*1.5f)-v;z=.28f*v;}
                    else if(fold||rose){spread=(rose?.62f:.48f)*v;up=.52f*Sin(PI*v)-.26f*v;z=(rose?-.32f:.82f)*v;}
                    else{spread=.22f*v;up=v-.106f;z=-.18f*v;}
                    float radius=drop?Sqrt(Clamp01(1-Pow(v,5))):Pow(1-v,.71f);
                    radius=Max(.02f,radius);
                    Vector3 cross=drop?new Vector3(s*.23f,0,.98f):new Vector3(.94f,-.14f*s,-.30f*s);
                    if(drop)cross*=s;
                    Vector3 normal=drop?new Vector3(s*.98f,0,-.23f):Z;
                    return p[k]+new Vector3(s*f.rx*spread,len*up,f.rz*z)+wid*radius*(cross*lateral+normal*depth);
                }
                Tube(14,18,(j,t)=>At(j/13f,Cos(t),Sin(t)*(drop?.26f:.39f)),(j,v)=>Skin(k,k+1,E(.25f,.76f,j/13f)),(j,v)=>{
                    if(a.markings==Markings.Points||a.markings==Markings.Tan||a.markings==Markings.Mask||a.markings==Markings.Saddle)return AnimalCoat.Mix(a.markings==Markings.Tan?0:.93f,0);
                    return coat.At(v,true);
                },true);
                if(!drop&&!fold&&!rose){
                    Tube(10,12,(j,t)=>{
                        float v=j/9f;return At(.158f+.716f*v,Cos(t)*.57f*(.65f+.35f*Sin(v*PI)),.392f+Sin(t)*.086f);
                    },(j,v)=>Skin(k,k+1,j/9f),(j,v)=>D(AnimalCoat.Ear),true);
                    if(a.ears==EarForm.Tuft)for(int j=0;j<3;j++)
                        Line(At(.94f,0,0),At(1,0,0)+new Vector3(.012f*s*(j+1),.027f+.014f*j,-.015f),.007f,.0008f,Skin(k+1),0);
                }
            }
        }
        void FaceDetails(bool lite){
            bool cat=f.cat;Vector3 head=p[6];float x=f.rx,y=f.ry,z=f.rz;
            BoneWeight cran=Skin(6),jaw=Skin(7);
            int skullBegin=pos.Count;
            Oval(head,new Vector3(x,y,z),cran,face:true,n:lite?28:74);
            for(int s=-1;s<=1;s+=2){
                Oval(head+new Vector3(s*.47f*x,-.23f*y,.426f*z),new Vector3(.48f*x,.52f*y,.43f*z),cran,face:true,n:lite?16:36);
                Oval(head+new Vector3(s*.438f*x,.262f*y,.657f*z),new Vector3(.331f*x,.166f*y,.222f*z),cran,face:true,n:lite?16:32);
            }
            for(int j=skullBegin;j<pos.Count;j++){
                var d=pos[j]-head;
                float side=Sign(d.x),u=Abs(d.x)/x,v=d.y/y,w=d.z/z;
                float brow=Exp(-Pow((u-.46f)/.34f,2)-Pow((v-.305f)/.174f,2))*E(.34f,.78f,w);
                Morph(side<0?"BrowL":"BrowR",j,Y*y*.12f*brow);
                Morph("BrowDown",j,(-Y*y*.085f-X*x*side*.029f)*brow);
                float soft=Exp(-Pow((u-.62f)/.4f,2)-Pow((v+.31f)/.4f,2))*E(.06f,.53f,w);
                Morph("Puff",j,(X*x*side*.14f+Z*z*.069f)*soft);
            }
            float muzzle=f.snout;
            float baseWidth=cat?.59f:Lerp(.78f,.51f,Clamp01(a.muzzle));
            float snoutY=cat?-.29f:-.283f;
            Vector3 tip=head+new Vector3(0,y*snoutY,muzzle);
            Tube(12,44,(j,t)=>{
                float v=j/11f;
                float w=x*baseWidth*(1.21f-.48f*v)*(1-.39f*E(.89f,1,v));
                float h=y*(.4f-.09f*v)*(1-.41f*E(.85f,1,v));
                return head+new Vector3(w*Cos(t),y*(snoutY-.04f)*v-.12f*y*(1-v)+h*Sin(t),Lerp(.27f*z,muzzle,v));
            },(j,v)=>cran,(j,v)=>coat.At(v,true));
            Vector3 lower=tip-Y*y*.346f;
            Oval(Vector3.Lerp(p[7],lower,.62f)-Y*y*.078f,new Vector3(x*baseWidth*.85f,y*.231f,Max(.165f*z,(muzzle-.11f*z)*.473f)),jaw,face:true,n:30);
            Oval(lower-Z*z*.143f+Y*.035f*y,new Vector3(x*baseWidth*.74f,y*.042f,z*.172f),jaw,AnimalCoat.Ink,n:18);
            float eye=(cat?.209f:.146f)*a.eyes*Min(x,y);
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;int joint=8+i;
                var baseColor=coat.At(p[joint],true);
                Eye(p[joint],s,joint,6,eye,baseColor,cat?17:22,cat?.75f:.65f,cat,lite);
                Vector3 cheek=tip+new Vector3(s*x*baseWidth*.39f,-y*.12f,-z*.11f);
                Oval(cheek,new Vector3(x*baseWidth*.493f,y*.21f,z*.174f),cran,face:true,n:20);
                if(cat&&!lite)for(int n=0;n<4;n++){
                    Vector3 start=cheek+new Vector3(s*x*.158f,y*(n-1.5f)*.044f,z*.13f);
                    Vector3 end=start+new Vector3(s*x*(.97f-.032f*n),y*(n-2.1f)*.139f,-.034f);
                    Line(start,end,.00143f,.00025f,cran,AnimalCoat.Hair,5);
                }
            }
            Muzzle(tip,lower,cran,jaw,x,y,z,baseWidth);
            Vector3 nose=tip+Y*y*(cat?.044f:.086f)+Z*z*.024f;
            float nw=(cat?.20f:.295f)*x;
            int nasal=pos.Count;
            Oval(nose,new Vector3(nw,nw*.667f,nw*.67f),cran,AnimalCoat.Nose,n:22);
            for(int s=-1;s<=1;s+=2)Oval(nose+new Vector3(.51f*s,.008f,.56f)*nw,new Vector3(.187f,.194f,.092f)*nw,cran,0,n:10);
            for(int j=nasal;j<pos.Count;j++){
                Vector3 v=pos[j]-nose;
                Morph("Nose",j,X*(v.x*.14f)+Y*(nw*.092f)+Z*(nw*.061f));
            }
            Line(nose-Y*nw*.32f,tip-Y*y*.254f+Z*z*.06f,.0041f,.0029f,cran,0);
        }
        public Mesh Build(bool lite,out Texture2D texture)
        {
            Hull(lite);Feet();Tail();FaceDetails(lite);Ears();
            for(int i=0;i<pos.Count;i++)pos[i]*=f.unit;
            var m=new Mesh{name="Axis "+a.species};
            if(pos.Count>65534)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(pos);m.SetTriangles(tri,0);m.SetUVs(0,uv);m.boneWeights=weights.ToArray();
            var bind=new Matrix4x4[AnimalFrame.Count];
            for(int i=0;i<bind.Length;i++)bind[i]=Matrix4x4.Translate(-p[i]*f.unit);
            m.bindposes=bind;m.RecalculateNormals();m.RecalculateBounds();ApplyShapes(m,f.unit);texture=coat.Texture();
            return m;
        }
    }
}
