using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Axis75.Animals
{
    // All coordinates are normalized before applying the profile's metre scale.
    public sealed class AnimalFrame
    {
        public const int Count=44;
        public readonly Vector3[] p=new Vector3[Count];
        public readonly int[] parent=new int[Count];
        public readonly string[] name=new string[Count];
        public readonly AnimalShape a;
        public readonly bool cat;
        public readonly float h,unit,front,rear,rx,ry,rz,snout,paw,bodyR;
        public AnimalFrame(AnimalShape source)
        {
            a=source.Validated();cat=a.species==Species.Cat;
            h=.42f+.58f*a.legs;unit=a.withers/h;
            front=.427f*a.back;rear=-front;
            bodyR=.182f*a.build+.032f*a.fluff;
            rx=(cat?.185f:.158f)*a.head*a.skull;ry=(cat?.178f:.173f)*a.head;rz=(cat?.161f:.186f)*a.head;
            snout=rz*(.86f+.98f*a.muzzle);
            paw=.053f*a.paws*Lerp(.85f,1.08f,Clamp01(a.build-.5f));
            void J(int id,string n,int par,float x,float y,float z){name[id]=n;parent[id]=par;p[id]=new Vector3(x,y,z);}
            J(0,"Pelvis",-1,0,h-.178f,rear);
            J(1,"Lumbar",0,0,h-.149f,rear*.47f);
            J(2,"Spine",1,0,h-.15f,0);
            J(3,"Chest",2,0,h-.18f,front*.83f);
            J(4,"NeckBase",3,0,h-.095f,front+.036f);
            J(5,"Neck",4,0,h+.016f,front+.141f);
            J(6,"Head",5,0,h+(cat?.092f:.133f),front+(cat?.279f:.283f));
            Vector3 head=p[6];
            J(7,"Jaw",6,0,head.y-.31f*ry,head.z+.25f*rz);
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;string l=i==0?"Left":"Right";
                J(8+i,l+"Eye",6,s*rx*(cat?.465f:.49f),head.y+ry*.061f,head.z+rz*(cat?.739f:.785f));
                bool down=a.ears==EarForm.Drop;
                float ex=(down?.84f:.57f)*rx,ey=(down?.39f:.64f)*ry;
                J(10+i*2,l+"Ear",6,s*ex,head.y+ey,head.z-.115f*rz);
                J(11+i*2,l+"EarTip",10+i*2,s*(ex+rx*.21f),head.y+ey+(down?-.73f:.51f)*ry*a.earSize,head.z);
                float x=s*Max(.076f,Max(bodyR*.61f,paw*1.23f)),bend=Min(.98f,a.legs);
                int b=24+i*5;
                J(b,l+"Scapula",3,s*bodyR*.44f,h-.095f,front-.095f);
                J(b+1,l+"Shoulder",b,x,h-.242f,front+.065f*bend);
                J(b+2,l+"Elbow",b+1,x,h*.49f-.032f,front-.089f*bend);
                J(b+3,l+"Carpus",b+2,x,paw+.137f*h,front+.032f*bend);
                J(b+4,l+"FrontPaw",b+3,x,paw,front+.055f*bend);
                b=34+i*5;
                J(b,l+"Thigh",0,x,h-.191f,rear);
                J(b+1,l+"Stifle",b,x,h*.48f,rear+.167f*bend);
                J(b+2,l+"Hock",b+1,x,paw+.214f*h,rear-.141f*bend);
                J(b+3,l+"RearPaw",b+2,x,paw,rear-.073f*bend);
                J(b+4,l+"RearToes",b+3,x,paw*.69f,rear-.073f*bend+1.15f*paw);
            }
            J(14,"Tail01",0,0,h-.14f,rear-.117f);
            for(int i=1;i<10;i++){
                float t=(i-.5f)/9, curl=a.tailCurl;
                float droop=Lerp(-30,-75,-curl)-22*Sin(t*PI)+18*t;
                float angle=curl<=0?droop:Lerp(-18,70,Min(1,curl*1.75f))+SmoothStep(0,1,InverseLerp(.05f,.98f,t))*((cat?60:186)*Pow(curl,2)-27);
                float length=.807f*a.tail/9;
                Vector3 pt=p[13+i]+new Vector3(0,Sin(angle*Deg2Rad),-Cos(angle*Deg2Rad))*length;
                float slow=SmoothStep(0,1,InverseLerp(.08f,.42f,p[13+i].y));
                if(pt.y<p[13+i].y)pt=p[13+i]+Vector3.Slerp(Vector3.back,(pt-p[13+i]).normalized,slow)*length;
                J(14+i,"Tail"+(i+1).ToString("00"),13+i,pt.x,pt.y,pt.z);
            }
        }
    }

    // Surface nets over a bounded field of ellipsoids and tapered segments.
    // The leg roots and neck share their topology with the trunk.
    public sealed class AnimalSurface
    {
        readonly int nx,ny,nz,sl;
        readonly float[] field;
        readonly Vector3 origin;
        readonly float step;
        static readonly int[] edges={0,1,2,3,4,5,6,7,0,2,1,3,4,6,5,7,0,4,1,5,2,6,3,7};
        public AnimalSurface(Vector3 lower,Vector3 upper,float spacing)
        {
            step=spacing;origin=lower;var size=(upper-lower)/step;
            nx=CeilToInt(size.x)+1;ny=CeilToInt(size.y)+1;nz=CeilToInt(size.z)+1;sl=nx*ny;
            field=new float[sl*nz];Array.Fill(field,10f);
        }
        public AnimalSurface(AnimalFrame f,float spacing)
        {
            step=spacing;float x=.54f,z=f.front+.51f;
            origin=new Vector3(-x,-.15f,-z);
            nx=CeilToInt(x*2/step)+1;ny=CeilToInt((f.h+.57f)/step)+1;nz=CeilToInt(z*2/step)+1;sl=nx*ny;
            field=new float[sl*nz];Array.Fill(field,10f);
        }
        public void Ball(Vector3 centre,float x,float y,float z,float blend) =>
            Stamp(centre,centre,new Vector3(x,y,z),1,blend);
        public void Link(Vector3 a,Vector3 b,float ra,float rb,float blend,float wide=1,float deep=1) =>
            Stamp(a,b,new Vector3(ra*wide,ra,ra*deep),rb/ra,blend);
        void Stamp(Vector3 a,Vector3 b,Vector3 r,float end,float blend)
        {
            Vector3 ext=r*Max(1,end)+Vector3.one*(blend+step*2);
            Vector3 lo=(Vector3.Min(a,b)-ext-origin)/step,hi=(Vector3.Max(a,b)+ext-origin)/step;
            int x0=Max(0,FloorToInt(lo.x)),x1=Min(nx-1,CeilToInt(hi.x)),y0=Max(0,FloorToInt(lo.y)),y1=Min(ny-1,CeilToInt(hi.y));
            int z0=Max(0,FloorToInt(lo.z)),z1=Min(nz-1,CeilToInt(hi.z));
            Vector3 dir=b-a,basePt=origin-a;
            float inv=1/Max(.0000001f,dir.sqrMagnitude),small=Min(r.x,Min(r.y,r.z)),sx=1/r.x,sy=1/r.y,sz=1/r.z;
            for(int z=z0;z<=z1;z++)for(int y=y0;y<=y1;y++){
                float py=basePt.y+y*step,pz=basePt.z+z*step;
                int id=z*sl+y*nx+x0;
                for(int x=x0;x<=x1;x++,id++){
                    float px=basePt.x+x*step,t=Clamp01((px*dir.x+py*dir.y+pz*dir.z)*inv);
                    float dx=(px-dir.x*t)*sx,dy=(py-dir.y*t)*sy,dz=(pz-dir.z*t)*sz;
                    float dist=(Sqrt(dx*dx+dy*dy+dz*dz)-1-t*(end-1))*small;
                    float old=field[id],smooth=Max(0,blend-Abs(old-dist));
                    field[id]=Min(old,dist)-smooth*smooth/(4*blend);
                }
            }
        }
        // Smooth subtraction on the human field only. Keep the pelvis continuous
        // above the adductor insertion and leave two separate inner leg surfaces.
        public void CarveSaddle(){
            for(int j=0;j<ny;j++){
                float y=origin.y+j*step;
                if(y<.685f||y>.93f)continue;
                for(int k=0;k<nz;k++){
                    float z=origin.z+k*step;
                    float top=.873f-.022f*Clamp01(-z/.12f);
                    float radius=.0115f+.009f*Clamp01((.848f-y)/.13f);
                    for(int i=0;i<nx;i++){
                        float x=Abs(origin.x+i*step);if(x>.068f)continue;
                        float dx=x-radius,dy=y-top+radius;
                        float dist=Sqrt(x*x+Max(0,dy)*Max(0,dy))-radius;
                        int index=i+nx*j+sl*k;
                        float a=field[index],b=-dist;
                        float blend=.014f,h=Max(0,blend-Abs(a-b));
                        field[index]=Max(a,b)+h*h/(4*blend);
                    }
                }
            }
        }
        public void Emit(List<Vector3> pos,List<int> tri)
        {
            int[] map=new int[field.Length],offsets={0,1,nx,nx+1,sl,sl+1,sl+nx,sl+nx+1};
            Array.Fill(map,-1);
            void Quad(int id,int u,int v,bool flip){
                int a=map[id],b=map[id-u],c=map[id-u-v],d=map[id-v];
                if(a<0||b<0||c<0||d<0)return;
                if(flip){int tmp=d;d=b;b=tmp;}
                tri.Add(a);tri.Add(b);tri.Add(c);tri.Add(a);tri.Add(c);tri.Add(d);
            }
            for(int z=0;z<nz-1;z++)for(int y=0;y<ny-1;y++)for(int x=0;x<nx-1;x++){
                int id=x+y*nx+z*sl;
                bool inside=field[id]<0;int k=1;
                while(k<8&&(field[id+offsets[k]]<0)==inside)k++;
                if(k==8)continue;
                Vector3 avg=Vector3.zero;int num=0;
                for(int e=0;e<24;e+=2){
                    int a=edges[e],b=edges[e+1];float v=field[id+offsets[a]],w=field[id+offsets[b]];
                    if((v<0)==(w<0))continue;
                    float t=v/(v-w);num++;
                    avg.x+=(a&1)+(e<8?t:0);avg.y+=((a>>1)&1)+(e>=8&&e<16?t:0);avg.z+=(a>>2)+(e>=16?t:0);
                }
                map[id]=pos.Count;pos.Add(origin+(new Vector3(x,y,z)+avg/num)*step);
                if(y>0&&z>0&&(field[id+1]<0)!=inside)Quad(id,nx,sl,!inside);
                if(x>0&&z>0&&(field[id+nx]<0)!=inside)Quad(id,sl,1,!inside);
                if(x>0&&y>0&&(field[id+sl]<0)!=inside)Quad(id,1,nx,!inside);
            }
            Vector3[] sums=new Vector3[pos.Count];int[] hits=new int[pos.Count];
            for(int j=0;j<2;j++){
                Array.Clear(sums,0,sums.Length);Array.Clear(hits,0,hits.Length);
                for(int m=0;m<tri.Count;m+=3)for(int n=0;n<3;n++){
                    int v=tri[m+n];sums[v]+=pos[tri[m+(n+1)%3]]+pos[tri[m+(n+2)%3]];hits[v]+=2;
                }
                for(int m=0;m<pos.Count;m++)if(hits[m]>0)pos[m]=Vector3.Lerp(pos[m],sums[m]/hits[m],.39f);
            }
        }
    }
}
