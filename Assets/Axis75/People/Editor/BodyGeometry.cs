using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Axis75.Editor
{
    public static class BodyGeometry
    {
        static float G(float a,float w)=>Exp(-(a*a)/(w*w));
        static float E(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
        public static Mesh Build(Mesh source){
            var v=source.vertices.ToList();var uv=source.uv.ToList();var weights=source.boneWeights.ToList();
            var sub=Enumerable.Range(0,source.subMeshCount).Select(j=>source.GetTriangles(j).ToList()).ToArray();
            // The new head is an independent skin on the same head, jaw and eye joints.
            var removed=new HashSet<int>();
            for(int i=0;i<v.Count;i++)if(v[i].y>1.654f)removed.Add(i);
            // Remove whole connected components for skull and ears, preserving the neck.
            var adj=new List<int>[v.Count];for(int i=0;i<v.Count;i++)adj[i]=new List<int>();
            var skin=sub[2];
            for(int i=0;i<skin.Count;i+=3)for(int j=0;j<3;j++){
                int a=skin[i+j],b=skin[i+(j+1)%3];adj[a].Add(b);adj[b].Add(a);
            }
            var queue=new Queue<int>(removed);
            while(queue.Count>0)foreach(int x in adj[queue.Dequeue()])if(removed.Add(x))queue.Enqueue(x);
            skin.RemoveAll(i=>removed.Contains(i));
            var map=new int[v.Count];int count=0;
            for(int i=0;i<v.Count;i++)if(!removed.Contains(i)){map[i]=count;v[count]=v[i];uv[count]=uv[i];weights[count]=weights[i];count++;}
            v.RemoveRange(count,v.Count-count);uv.RemoveRange(count,uv.Count-count);weights.RemoveRange(count,weights.Count-count);
            foreach(var t in sub)for(int j=0;j<t.Count;j++)t[j]=map[t[j]];
            // Split selected shared edges, including neighbours, without T-junctions.
            for(int pass=0;pass<2;pass++){
                var mids=new Dictionary<long,int>();
                int Mid(int a,int b){
                    long key=((long)Min(a,b)<<32)|(uint)Max(a,b);if(mids.TryGetValue(key,out int k))return k;
                    Vector3 p=(v[a]+v[b])*.5f;
                    if(Abs(p.x)>.195f||!(p.z>.032f&&p.y>1.158f&&p.y<1.475f||p.z<-.028f&&p.y>.77f&&p.y<1.05f))return -1;
                    var sums=new Dictionary<int,float>();
                    foreach(int l in new[]{a,b}){
                        var t=weights[l];
                        void Add(int i,float w){if(w<=0)return;sums.TryGetValue(i,out float old);sums[i]=old+w;}
                        Add(t.boneIndex0,t.weight0);Add(t.boneIndex1,t.weight1);Add(t.boneIndex2,t.weight2);Add(t.boneIndex3,t.weight3);
                    }
                    var entries=sums.OrderByDescending(x=>x.Value).Take(4).ToList();float total=entries.Sum(x=>x.Value);
                    var w0=entries.ElementAtOrDefault(0);var w1=entries.ElementAtOrDefault(1);var w2=entries.ElementAtOrDefault(2);var w3=entries.ElementAtOrDefault(3);
                    var bw=new BoneWeight{boneIndex0=w0.Key,boneIndex1=w1.Key,boneIndex2=w2.Key,boneIndex3=w3.Key,
                        weight0=w0.Value/total,weight1=w1.Value/total,weight2=w2.Value/total,weight3=w3.Value/total};
                    k=v.Count;mids[key]=k;v.Add(p);uv.Add((uv[a]+uv[b])*.5f);weights.Add(bw);return k;
                }
                for(int s=0;s<sub.Length;s++){
                    var t=sub[s];var output=new List<int>();
                    void F(int a,int b,int c){output.Add(a);output.Add(b);output.Add(c);}
                    for(int i=0;i<t.Count;i+=3){
                        int a=t[i],b=t[i+1],c=t[i+2],x=Mid(a,b),y=Mid(b,c),z=Mid(c,a);
                        if(x<0&&y<0&&z<0){F(a,b,c);continue;}
                        if(x>=0&&y>=0&&z>=0){F(a,x,z);F(b,y,x);F(c,z,y);F(x,y,z);continue;}
                        for(int k=0;k<3&&(x<0||z>=0);k++){(a,b,c)=(b,c,a);(x,y,z)=(y,z,x);}
                        F(a,x,c);
                        if(y<0)F(x,b,c);else{F(x,b,y);F(x,y,c);}
                    }
                    sub[s]=output;
                }
            }
            Mesh m=new Mesh{name="Axis Adaptive Body"};
            if(v.Count>65534)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);m.SetUVs(0,uv);m.boneWeights=weights.ToArray();m.bindposes=source.bindposes;
            m.subMeshCount=sub.Length;
            for(int s=0;s<sub.Length;s++)m.SetTriangles(sub[s],s);
            m.RecalculateNormals();m.RecalculateBounds();
            return AddProfiles(m,v);
        }
        public static Mesh AddProfiles(Mesh m,List<Vector3> v){
            var baseN=m.normals;
            string[] keys={"Female","Lean","Mass","Muscle","Bust","Glutes","LeftX+","LeftX-","LeftY+","LeftY-","LeftZ+","LeftZ-","RightX+","RightX-","RightY+","RightY-","RightZ+","RightZ-"};
            for(int key=0;key<keys.Length;key++){
                var delta=new Vector3[v.Count];var posed=new Vector3[v.Count];
                for(int j=0;j<v.Count;j++){
                    Vector3 point=v[j];float x=point.x,y=point.y,z=point.z,ax=Abs(x),sign=Sign(x);
                    float trunk=E(.219f,.149f,ax)*E(.75f,.91f,y)*E(1.53f,1.43f,y);
                    float back=E(-.016f,-.09f,z),front=E(.028f,.105f,z);
                    float mid=G(y-1.105f,.165f),hip=G(y-.932f,.157f);
                    float shoulder=G(y-1.377f,.112f),arm=E(.182f,.265f,ax)*E(.747f,.486f,ax);
                    float thigh=G(y-.75f,.22f)*E(.25f,.152f,ax)*(1-E(.788f,.945f,y))*(.21f+.79f*E(.009f,.076f,ax));
                    float side=x/Sqrt(x*x+.00055f);
                    float left=G(x+.079f,.069f),right=G(x-.079f,.069f);
                    float volume=front*E(.203f,.133f,ax)*G(y-1.317f,.074f);
                    float zShape=(left+right)*volume;zShape=zShape*(1.36f-.36f*zShape);
                    Vector3 d=Vector3.zero;
                    if(key==0)d=new Vector3(x*trunk*(.086f*hip-.152f*mid-.068f*shoulder),-arm*.08f*(y-1.44f),-.071f*mid*trunk*z-.104f*arm*z+.022f*zShape);
                    if(key==1)d=new Vector3(-x*trunk*.139f-.128f*thigh*(x-side*.092f),-.12f*arm*(y-1.44f),-z*(.129f*trunk+.128f*arm+.121f*thigh));
                    if(key==2)d=new Vector3(x*trunk*(.28f+.24f*mid)+.266f*thigh*(x-side*.092f),.31f*arm*(y-1.44f),z*(trunk*(.26f+.71f*mid*front)+.32f*arm+.31f*thigh));
                    if(key==3)d=new Vector3(.145f*x*shoulder*trunk+.17f*thigh*(x-side*.092f),.26f*arm*(y-1.44f),z*(.21f*arm+.10f*thigh+.15f*shoulder*trunk));
                    if(key==4)d=new Vector3(.008f*(right-left)*volume,-.021f*zShape,.09f*zShape);
                    if(key==5){float g=G(y-.904f,.106f)*G(ax-.082f,.091f)*back;d=new Vector3(.012f*g*side,0,-.055f*g*(.35f+.65f*E(0,.06f,ax)));}
                    if(key>=6){int k=(key-6)%6;float l=key<12?left:right;d[k/2]=(k%2==0?.05f:-.05f)*l*volume;}
                    delta[j]=d;posed[j]=point+d;
                }
                m.SetVertices(posed);m.RecalculateNormals();var normals=m.normals;
                for(int j=0;j<v.Count;j++)normals[j]-=baseN[j];
                m.SetVertices(v);m.normals=baseN;
                m.AddBlendShapeFrame(keys[key],100,delta,normals,null);
            }
            m.RecalculateBounds();return m;
        }
    }
}
