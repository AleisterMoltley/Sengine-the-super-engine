using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Axis75.HairStyle;

namespace Axis75
{
    public sealed partial class Groom
    {
        // Curves use millimeters in the common reference pose. A style has
        // the same guides at both resolutions, so LOD changes keep momentum.
        sealed class HairBuilder
        {
            readonly Groom g;
            readonly HairStyle cut;
            readonly Matrix4x4[] source;
            readonly List<Vector3> v=new(), normals=new(), guides=new();
            readonly List<Vector2> uv=new();
            readonly List<BoneWeight> weights=new();
            readonly List<int> triangles=new();
            bool low;
            float length,bulk,part;
            System.Random rand;
            static readonly Vector3 O=new Vector3(0,1700,-13), X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
            static readonly BoneWeight head=new BoneWeight{boneIndex0=5,weight0=1};
            const float Circle=2*PI;
            public HairBuilder(Groom groom,Mesh mesh){
                g=groom;cut=g.style;source=mesh.bindposes;scalp=new ScalpSurface(g,mesh);
                length=1000*g.builtLength;bulk=g.volume;part=g.part;
            }
            float R()=>(float)rand.NextDouble();
            float D()=>2*R()-1;
            static float Smooth(float x)=>SmoothStep(0,1,x);
            static Vector3 Direction(float a)=>new Vector3(Sin(a),0,Cos(a));
            static Vector3 Normal(float a,float b)=>Direction(a)*Sin(b)+Y*Cos(b);
            readonly ScalpSurface scalp;
            Vector3 Surface(Vector3 n,float offset=0)=>scalp.Point(n,offset);
            float Edge(float a)=>scalp.Hairline(a);
            int Guide(System.Func<float,Vector3> path){
                int first=guides.Count;
                for(int j=0;j<Nodes;j++)guides.Add(path(j/(Nodes-1f)));
                return first;
            }
            int Add(Vector3 p,Vector3 n,float u,float shade,int guide=-1,float s=0){
                int id=v.Count;v.Add(p*.001f);normals.Add(n.normalized);uv.Add(new Vector2(u,Clamp01(shade)));
                if(guide<0)weights.Add(head);
                else{
                    float t=Clamp01(s)*(Nodes-1);
                    int j=Min(Nodes-2,FloorToInt(t));
                    int b=RootSlots+guide+j;
                    // Pin locks beside the ear to the head through the turn.
                    float fixedPart=Smooth((p.y-1582)/37)*Smooth((75-Abs(p.z+5))/32)
                        *Smooth((Abs(p.x)-38)/19);
                    // Short rooted cuts have no freely hanging section.
                    if(guides[guide+Nodes-1].y>1635)fixedPart=Max(fixedPart,.74f);
                    weights.Add(new BoneWeight{boneIndex0=b,boneIndex1=b+1,boneIndex2=5,
                        weight0=(1-(t-j))*(1-fixedPart),weight1=(t-j)*(1-fixedPart),weight2=fixedPart});
                }
                return id;
            }
            void Quad(int a,int b,int c,int d){
                if(Vector3.Dot(Vector3.Cross(v[b]-v[a],v[c]-v[a]),normals[a])<0)(b,c)=(c,b);
                triangles.Add(a);triangles.Add(b);triangles.Add(c);
                triangles.Add(c);triangles.Add(b);triangles.Add(d);
            }
            // Parallel transport keeps a curl's cross section from flipping.
            void Lock(System.Func<float,Vector3> curve,float width,float depth,int steps,float shade,
                      int guide=-1,float end=.04f,bool round=false,float fixedRoot=0,float arcScale=1,bool rooted=true){
                int sides=low?4:round?8:6;
                steps=low?Max(4,steps*3/5):steps;
                Vector3 lateral=Vector3.zero;
                var start=curve(0);
                var radial=Vector3.Scale(start-O,new Vector3(1f/78,1f/109,1f/101)).normalized;
                // Do not let a broad sweep start below the hairline.
                float azimuth=Atan2(radial.x,radial.z);
                float pole=Min(Acos(Clamp(radial.y,-1,1)),Edge(azimuth)-.049f);
                var root=rooted?Surface(Normal(azimuth,pole),-1.6f):start;
                Vector3 Trace(float s)=>curve(s)+(root-start)*(1-Smooth(s*4.8f));
                for(int i=0;i<=steps;i++){
                    float t=i/(float)steps;
                    var p=Trace(t);
                    var tangent=(Trace(Min(1,t+.005f))-Trace(Max(0,t-.005f))).normalized;
                    if(i==0)lateral=Vector3.Cross(tangent,(p-O).normalized);
                    lateral=Vector3.ProjectOnPlane(lateral,tangent);
                    if(lateral.sqrMagnitude<.00001f)lateral=Vector3.Cross(tangent,Abs(tangent.x)>.8f?Z:X);
                    lateral.Normalize();
                    var n=Vector3.Cross(lateral,tangent);
                    float radius=(.84f+.16f*Sin(t*PI))*Lerp(1,end,Smooth((t-.72f)/.28f));
                    for(int j=0;j<sides;j++){
                        float phi=Circle*j/sides;
                        float x=Sin(phi),y=Cos(phi);
                        float taper=rooted?Lerp(.19f,1,Smooth(t*6)):1;
                        var pt=p+radius*taper*(x*width*lateral+y*depth*n);
                        if(guide>=0&&(!rooted||i>0)&&(guides[guide+Nodes-1].y<1710||
                            (pt.y<1693&&Abs(pt.z+5)<24)))pt=ScalpSurface.ClearEar(pt);
                        var normal=lateral*(x*depth)+n*(y*width);
                        int k=Add(pt,normal,.5f+.48f*x,shade*(.77f+.23f*Sin(t*PI)),guide,arcScale*InverseLerp(fixedRoot,1,t));
                        if(i>0){
                            int next=j==sides-1?k-j:k+1;
                            Quad(k-sides,next-sides,k,next);
                        }
                    }
                }
            }
            float BaseDepth(float a,float b){
                float crown=Smooth((1.32f-b)/.74f);
                if(cut==BuzzCut)return Min(length,14)*.48f;
                if(cut==HighTop)return 2+Smooth((1.21f-b)/.66f)*Min(33,length*.37f);
                if(cut==RoundAfro||cut==ShortCoils)
                    return (cut==RoundAfro?Min(length*.36f,79):Min(length*.21f,19))*(.15f+.85f*Smooth((Edge(a)-b)/.39f));
                if(cut==FauxHawk)crown*=Exp(-Pow(Sin(a)*Sin(b)*3,2));
                return Min(length*.36f,16)*(crown*bulk+.094f);
            }
            void Scalp(){
                int m=low?60:120,n=low?16:30;
                for(int i=0;i<=n;i++)for(int j=0;j<=m;j++){
                    float a=Circle*j/m;
                    float t=i/(float)n,b=t*(Edge(a)+.009f*Sin(a*43)+.006f*Sin(a*75));
                    var dir=Normal(a,b);
                    float thick=BaseDepth(a,b)+.31f*Sin(a*43+.8f*b)*t;
                    if(cut==BuzzCut)thick*=1-.65f*Smooth((t-.58f)/.41f);
                    var pt=Surface(dir,Lerp(thick,-1.15f,Smooth((t-.927f)/.073f)));
                    float tint=.32f+.17f*Pow(Cos(a*21+b),2);
                    if(cut==BuzzCut)tint=.47f+.12f*Sin(j*51f+i*63f)+.06f*Cos(j*19+i);
                    int k=Add(pt,dir,j/(float)m,tint);
                    if(i>0&&j>0)Quad(k-m-2,k-m-1,k-1,k);
                }
            }
            // Radial underlayers follow the skull, with a second layer over the hairline.
            // Clusters on close cropped styles bend only above the rooted cap.
            int[] Crown(int count,float size,float b){
                var ids=new int[count];
                for(int j=0;j<count;j++){
                    float a=Circle*j/count;
                    ids[j]=Guide(t=>{
                        var n=Normal(a,b+.17f*t);
                        return Surface(n,BaseDepth(a,b)+1+size*t);
                    });
                }
                return ids;
            }
            int Sector(int[] ids,float angle)=>ids[RoundToInt(Repeat(angle/Circle,1)*ids.Length)%ids.Length];
            void Crop(){
                bool fade=cut==SidePartFade||cut==SlickUndercut||cut==HighTop||cut==CurlyFade||
                          cut==TopKnot||cut==FauxHawk;
                var zones=Crown(9,Min(55,length*.51f),.65f);
                bool peak=cut==FauxHawk||cut==SpikedTop;
                bool clipped=cut==BuzzCut||cut==CrewCut;
                int count=RoundToInt(g.density*(low?132:558));
                for(int j=0;j<count;j++){
                    float a=j*2.399963f,b=(Edge(a)-.059f)*Sqrt(R()),p=D(),q=R();
                    float lift=Min(length*.30f,13)*(1-Smooth((b-.68f)/.7f));
                    float spike=peak?Min(length*.65f,61)*(.57f+.49f*q):0;
                    if(cut==FauxHawk)spike*=Exp(-Pow(Sin(a)*Sin(b)*3,2));
                    float size=(fade?.09f:.48f)+.52f*Smooth((1.24f-b)/.47f);
                    float reach=Min(length,clipped?26:57)*(.58f+.48f*q)*size;
                    if(cut==HighTop||cut==ShortCoils||cut==RoundAfro||cut==CurlyFade)reach=9;
                    Vector3 Path(float t){
                        float theta=a+(.28f*part+p*.13f)*t*(1-.82f*Smooth((b-1.42f)*2));
                        float limit=Edge(theta)-.046f;
                        float arc=Min(limit,b+t*reach*.009f);
                        var dir=Normal(theta,arc);
                        float h=BaseDepth(theta,arc)*Lerp(1,.80f,Smooth((arc-1.42f)*2.8f))+(.57f+lift*.36f)*Sin(t*PI)+spike*t*size;
                        return Surface(dir,h)+X*(peak?-dir.x*t*spike*.6f:0);
                    }
                    if(cut==BuzzCut){
                        Lock(Path,low?1.8f:.61f,.48f,5,.43f+.41f*R(),Sector(zones,a));continue;
                    }
                    float w=(low?8:3.85f)*(.66f+.56f*q);
                    Lock(Path,w,clipped?.93f:1.31f,6,.29f+.47f*R(),Sector(zones,a));
                }
            }
            void Front(){
                var zones=new int[7];
                for(int j=0;j<7;j++){
                    float a=(j-3)*.33f;
                    zones[j]=Guide(t=>Surface(Normal(a,.51f+t*.84f),10+bulk*9));
                }
                bool sweep=cut==SlickUndercut||cut==Pompadour||cut==Quiff||cut==IvyLeague||cut==SidePartFade;
                bool curtain=cut==Curtains||cut==SurferFlow||cut==WolfCut||cut==Shag;
                bool pixie=cut==Pixie||cut==SidePixie||cut==Bixie;
                int count=RoundToInt((low?27:78)*g.density);
                for(int j=0;j<count;j++){
                    float x=2*(j+R())/count-1,a=x*(curtain?1.27f:1.04f),b=Edge(a);
                    float q=R(),s=D(),dir=Sign(x-part*.56f);
                    float amplitude=Min(1,length/78);
                    Vector3 Path(float t){
                        float az=a,polar,bulge;
                        if(sweep){
                            float lift=cut==Pompadour?55:cut==Quiff?38:cut==SlickUndercut?11:19;
                            float dx=part==0?x*.17f:-part*.67f;
                            float angle=Lerp(b-.044f-.17f*q,-.66f+.3f*q,Smooth(t));
                            float y=Clamp(Sin(a)*.95f*(1-.46f*t)+dx*Sin(PI*t),-.94f,.94f);
                            var vec=new Vector3(y,0,0)+new Vector3(0,Cos(angle),Sin(angle))*Sqrt(Max(.01f,1-y*y));
                            return Surface(vec.normalized,2+lift*amplitude*Pow(Max(0,Sin(PI*Pow(t,.68f))),1.28f)*(.84f+.24f*q)*(1-.46f*x*x));
                        }
                        if(curtain){
                            az=Lerp(part*.61f+x*.58f,dir*(1.15f+.52f*Abs(x)),Smooth(t));
                            polar=Lerp(.09f+.29f*q,(cut==Shag?1.86f:1.55f)+.23f*q,t);
                            bulge=(9+15*bulk)*Sin(PI*t)+7*t;
                        }else{
                            float fringe=cut==CaesarCrop?.113f:cut==FrenchBob?.22f:pixie?.13f:.20f;
                            float rag=cut==CaesarCrop?.026f:cut==FrenchBob?.036f:.12f;
                            float curl=pixie?part*1.14f:part*.36f;
                            az=a+curl*(1-Smooth(t))+.073f*s*Sin(t*PI);
                            polar=Lerp(.29f+.29f*q,Min(1.48f,1.19f+fringe+s*rag+.1f*x*x),t);
                            bulge=(cut==TexturedCrop?22:12)*amplitude*Sin(PI*t)+3.6f;
                        }
                        return Surface(Normal(az,polar),bulge+3.3f*q);
                    }
                    Lock(Path,(low?10:5.7f)*(1+.29f*s),3.7f,15,.36f+.55f*R(),zones[Clamp(RoundToInt(x*3)+3,0,6)],cut==FrenchBob?.39f:.05f);
                }
            }
            void Curls(){
                var zones=Crown(12,Min(61,length*.41f),.83f);
                bool afro=cut==RoundAfro,high=cut==HighTop;
                int n=RoundToInt(g.density*(low?320:1180));
                for(int k=0;k<n;k++){
                    float a=k*2.39996f,b=(afro||cut==ShortCoils?Edge(a):1.21f)*Sqrt(R());
                    var u=Normal(a,b);var side=Direction(a+PI*.5f);var lift=Vector3.Cross(u,side);
                    float r=(afro?10:cut==CurlyFade?7:5)*(.6f+.66f*R()),phase=R()*Circle;
                    float h=BaseDepth(a,b),len=Min(length*.24f,31)*(.4f+.62f*R());
                    Vector3 Path(float t){
                        float phi=phase+t*Circle*1.27f;
                        var p=Surface(u,h+len*t)+r*(side*Sin(phi)+lift*Cos(phi));
                        if(high)p.y=Lerp(p.y,1841+4*Sin(phi),t*Smooth((1.35f-b)/.48f));
                        return p;
                    }
                    Lock(Path,(low?10:5.5f),low?5.4f:3.7f,12,.28f+.50f*R(),Sector(zones,a),.17f);
                }
            }
            void Loose(){
                bool ring=cut==Ringlets,wave=cut==BeachWaves||cut==SurferFlow;
                bool sharp=cut==BluntBob||cut==FrenchBob||cut==AngledBob;
                bool mullet=cut==Mullet;
                int groups=mullet?8:16;
                for(int k=0;k<groups;k++){
                    float baseAngle=Lerp(mullet?1.86f:.985f,Circle-(mullet?1.86f:.985f),(k+.5f)/groups);
                    float side=Abs(Sin(baseAngle));
                    float travel=Max(45,length-91);
                    if(cut==AngledBob)travel*=.70f+.5f*side;
                    if(cut==LongLayers||cut==Shag||cut==WolfCut)travel*=1.03f-.18f*side;
                    if(cut==Bixie)travel*=.8f;
                    Vector3 Fall(float t,float a,float radius,float height){
                        float bend=Smooth(travel*height*t/178);
                        float y=1708-travel*height*t;
                        float flare=Smooth((1583-y)/131);
                        float w=radius+bulk*8+(wave?11:3)*Sin(t*7+a*3)*Smooth(t*6);
                        if(sharp)w-=9*t*t;
                        float x=(84+w+10*bend)*Sin(a)*(1+.12f*flare);
                        float z=-13+(Cos(a)<0?94+w:103+w)*Cos(a)-bend*(5+19*side)-flare*16;
                        // Let the ends follow the slope of the shoulders.
                        if(y<1690)z=Lerp(z,Min(z,-138-18*Smooth((1540-y)/115)),Smooth((1690-y)/165));
                        return new Vector3(x,y,z);
                    }
                    int id=Guide(t=>Fall(t,baseAngle,3,1));
                    int clumps=Max(3,RoundToInt(g.density*(low?6:18)));
                    for(int j=0;j<clumps;j++){
                        float a=baseAngle+D()*(mullet?.20f:.176f);
                        float r=D()*9,phase=Circle*R(),amp=(ring?9:wave?12:3)*(.72f+.42f*R());
                        float height=1+(sharp?.018f:cut==WolfCut||cut==Shag?.18f:.13f)*D();
                        var edge=Fall(0,a,r,height);
                        Vector3 Upper(float t){
                            float hairline=Sign(Sin(a))*.47f*Smooth((Cos(a)+.11f)*2);
                            var u=Normal(a-hairline*Sin(t*PI),t*1.50f);
                            u.x+=part*.3f*(1-t);u.Normalize();
                            return Vector3.Lerp(Surface(u,5+bulk*7+r*.48f),edge,Smooth((t-.60f)/.40f));
                        }
                        Vector3 Lower(float t){
                            float angle=t*travel*(ring?.108f:wave?.044f:.026f)+phase;
                            return Fall(t,a,r,height)+amp*Smooth(t*6)*(Direction(a+PI*.5f)*Sin(angle)+Direction(a)*Cos(angle));
                        }
                        float width=(low?12:5.7f)*(.78f+.37f*R()),tone=.38f+.52f*R();
                        float split=145/(145+travel);
                        Vector3 Flow(float t){
                            float x=(t-split)/(1-split);
                            if(t<split-.075f)return Upper(t/split);
                            if(t>split+.075f)return Lower(x);
                            float blend=.5f+(t-split)/.15f;
                            var h=Upper(1-.075f/split);
                            var b=Lower(.075f/(1-split));
                            return Vector3.Lerp(Vector3.Lerp(h,edge,blend),Vector3.Lerp(edge,b,blend),blend);
                        }
                        Lock(Flow,width,low?6:4,ring?55:37,tone,id,sharp?.78f:.046f,false,split,height);
                    }
                }
            }
            // Finer transition at the forehead and temples.
            void Hairline(){
                if(low||cut==BuzzCut)return;
                for(int i=0;i<232;i++){
                    float a=4.02f*(i+R())/232-2.01f;
                    float b=Edge(a)-.024f+D()*.017f;
                    float graze=.20f+R()*.47f,drift=.141f*(.48f*D()+Sin(a));
                    Vector3 Path(float t){
                        float theta=a+drift*t;
                        float q=Min(Edge(theta)-.014f,b-t*graze);
                        return Surface(Normal(theta,q),.73f+BaseDepth(theta,q)+1.55f*Sin(t*PI));
                    }
                    Lock(Path,.46f,.31f,10,.35f+.48f*R());
                }
            }
            void Gather(){
                bool twin=cut==TwinTails||cut==DoubleBuns||cut==TwinBraids;
                bool bun=cut==ManBun||cut==TopKnot||cut==CrownBun||cut==DoubleBuns;
                bool braid=cut==TwinBraids||cut==LongBraid;
                bool high=cut==HighPony||cut==CrownBun||cut==TopKnot;
                int total=twin?2:1;
                for(int k=0;k<total;k++){
                    float side=twin?(k==0?-1:1):0;
                    Vector3 tie=bun?(cut==ManBun?new Vector3(0,1755,-98):
                        new Vector3(60*side,1795-8*Abs(side),cut==TopKnot?-30:-63)):
                        new Vector3(side*78,high?1758:cut==TwinTails?1723:1647,twin?-56:high?-89:-99);
                    // Flow lines converge toward the tie rather than falling from a fringe.
                    int number=RoundToInt((low?51:164)*g.density/total);
                    for(int i=0;i<number;i++){
                        float a=twin?side*PI*R():PI*D(),b=Edge(a)-R()*.23f;
                        var start=Normal(a,b);
                        var goal=(tie-O).normalized;
                        var mid=(start+goal+Y*1.4f+X*side*.31f).normalized;
                        Vector3 Path(float t){
                            var dir=Vector3.Slerp(Vector3.Slerp(start,mid,t),Vector3.Slerp(mid,goal,t),t);
                            return Vector3.Lerp(Surface(dir,2+5*Sin(PI*t)),tie,Smooth((t-.79f)/.21f));
                        }
                        Lock(Path,low?9:4.1f,2.1f,18,.27f+.51f*R());
                    }
                    if(bun){
                        float radius=(cut==TopKnot?28:twin?33:47)*Clamp(length/315,.5f,1.36f);
                        int top=Guide(t=>tie+Y*radius*(2*t-.82f));
                        for(int j=0;j<(low?19:46);j++){
                            float phi=j*2.4f;
                            Vector3 Wrap(float t){
                                float a=phi+6*t,b=PI*t;
                                return tie+radius*(Direction(a)*Sin(b)+Y*(.3f-.88f*Cos(b)));
                            }
                            Lock(Wrap,low?10:6,5,19,.36f+.48f*R(),top,.46f,rooted:false);
                        }
                        continue;
                    }
                    float distance=Max(50,length-117);
                    Vector3 PathTail(float t){
                        float spread=side*(8*Sin(t*PI)+24*Smooth(t*2));
                        return tie+new Vector3(spread,-distance*t+(high?43:18)*Sin(PI*Min(t*2,1)),
                            -(high?103:87)*Smooth(t*2.5f)-33*Sin(PI*t)-Abs(side)*40*Smooth(t*2));
                    }
                    int guide=Guide(PathTail);
                    int locks=braid?3:low?16:48;
                    for(int j=0;j<locks;j++){
                        float phase=braid?Circle*j/3:j*2.4f;
                        float size=braid?12:7+22*R(),drift=D();
                        Vector3 Tail(float t){
                            float wave=phase+t*(braid?26:1.4f);
                            var axis=(PathTail(Min(1,t+.01f))-PathTail(Max(0,t-.01f))).normalized;
                            var cross=Vector3.Cross(axis,X).normalized;
                            var width=braid?1-.6f*t:.46f+.70f*Smooth(t*4);
                            return PathTail(t)+(X*Sin(wave)+cross*Cos(wave)*(braid?.52f:1))*size*width+
                                (braid?Vector3.zero:axis*drift*35*t);
                        }
                        Lock(Tail,braid?11:low?9:5.6f,braid?9:5,braid?56:24,.38f+.45f*R(),guide,braid?.34f:.06f,true,rooted:false);
                    }
                }
            }
            void Rows(){
                var zones=Crown(6,7,.6f);
                for(int j=-5;j<=5;j++){
                    float angle=j*.236f;
                    for(int i=0;i<3;i++){
                        float phase=i*Circle/3;
                        Vector3 Path(float t){
                            float theta=.966f-3.105f*t,turn=phase+64*t;
                            float pivot=angle+.049f*Sin(turn);
                            var normal=X*Sin(pivot)+(Y*Cos(theta)+Z*Sin(theta))*Cos(pivot);
                            return Surface(normal,7+2.7f*Cos(turn));
                        }
                        Lock(Path,4.2f,3.8f,85,.42f+.18f*i,Sector(zones,angle),.22f);
                    }
                }
            }
            public Mesh Build(bool mid){
                low=mid;rand=new System.Random(g.seed);
                v.Clear();normals.Clear();uv.Clear();triangles.Clear();weights.Clear();guides.Clear();
                Scalp();
                switch(cut){
                    case ManBun:case TopKnot:case CrownBun:case DoubleBuns:case HighPony:case LowPony:
                    case TwinTails:case LongBraid:case TwinBraids:Gather();break;
                    case BraidedRows:Rows();break;
                    case CurlyFade:case HighTop:case ShortCoils:case RoundAfro:Curls();break;
                    case SurferFlow:case Mullet:case Bixie:case FrenchBob:case WolfCut:case Shag:
                        Loose();Front();break;
                    case AngledBob:case BluntBob:case LongBob:case LongLayers:case BeachWaves:case Ringlets:
                        Loose();break;
                    case SpikedTop:case FauxHawk:case CrewCut:case BuzzCut:Crop();break;
                    default:Crop();Front();break;
                }
                Hairline();
                var mesh=new Mesh{name="Salon "+cut+(low?" Mid":" Near")};
                if(v.Count>65534)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(v);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
                var binding=new Matrix4x4[RootSlots+guides.Count];
                System.Array.Copy(source,binding,RootSlots);
                for(int i=0;i<guides.Count;i++)binding[RootSlots+i]=Matrix4x4.Translate(-guides[i]*.001f);
                mesh.bindposes=binding;mesh.boneWeights=weights.ToArray();
                mesh.RecalculateBounds();return mesh;
            }
        }
    }
}
