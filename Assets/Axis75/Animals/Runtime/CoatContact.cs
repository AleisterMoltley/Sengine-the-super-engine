using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75.Animals {
    // Deform each ribbon as one continuous guide in world space. Keep the
    // renderer skinned, including its material, LOD and four wind shapes.
    internal sealed class CoatContact {
        readonly List<Vector4> surface=new(),binding=new();
        readonly List<Vector3> skin=new();
        Mesh original,copy;
        SkinnedMeshRenderer layer;
        BoneWeight[] weights;
        Vector3[] source,output,memory;
        Transform[] bones;
        Matrix4x4[] bind,world;
        public float MaxDeflection{get;private set;}
        public float MaxStretch{get;private set;}
        public int Contacts{get;private set;}
        public void Release(){
            if(copy){
                if(layer&&layer.sharedMesh==copy)layer.sharedMesh=original;
                if(Application.isPlaying)Object.Destroy(copy);else Object.DestroyImmediate(copy);
                weights=null;source=output=memory=null;bones=null;bind=world=null;
                surface.Clear();binding.Clear();
            }
            layer=null;original=copy=null;Contacts=0;MaxDeflection=MaxStretch=0;
        }
        public bool Bind(SkinnedMeshRenderer r,SkinnedMeshRenderer body){
            if(!r||!r.enabled||!r.sharedMesh||!r.sharedMesh.isReadable){Release();return false;}
            if(layer==r&&copy&&(r.sharedMesh==copy||r.sharedMesh==original))return true;
            Release();
            var mesh=r.sharedMesh;
            if(!body||!body.sharedMesh||!body.sharedMesh.isReadable||mesh.blendShapeCount<4||
               !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord2)||
               mesh.GetVertexAttributeDimension(UnityEngine.Rendering.VertexAttribute.TexCoord2)!=4)return false;
            int vertices=body.sharedMesh.vertexCount;
            mesh.GetUVs(1,surface);mesh.GetUVs(2,binding);
            if(surface.Count!=mesh.vertexCount||binding.Count!=mesh.vertexCount||surface.Count==0)return false;
            for(int i=0;i<surface.Count;){
                var t=surface[i];
                if(!(t.x>=0&&t.x<vertices&&t.y>=0&&t.y<vertices&&t.z>=0&&t.z<vertices))return false;
                int count=(int)t.w;
                if(count<4||count>8||count%2!=0||i+count>surface.Count)return false;
                i+=count;
            }
            weights=mesh.boneWeights;bones=r.bones;bind=mesh.bindposes;
            if(weights.Length!=surface.Count||bind.Length==0||bones.Length<bind.Length)return false;
            layer=r;original=mesh;
            copy=Object.Instantiate(mesh);copy.hideFlags=HideFlags.HideAndDontSave;
            copy.name="Coat contact";copy.MarkDynamic();
            source=mesh.vertices;
            output=new Vector3[source.Length];memory=new Vector3[source.Length/2];
            world=new Matrix4x4[bind.Length];
            return true;
        }
        Matrix4x4 Frame(BoneWeight w){
            var m=world[w.boneIndex0];
            if(w.weight0>=.999999f)return m;
            var a=world[w.boneIndex1];var b=world[w.boneIndex2];var c=world[w.boneIndex3];
            for(int i=0;i<16;i++)m[i]=m[i]*w.weight0+a[i]*w.weight1+b[i]*w.weight2+c[i]*w.weight3;
            return m;
        }
        static Vector3 Outside(Vector3 p,ContactField field){
            float gap=field.Gap(p);
            if(gap>=0)return p;
            var q=p+field.NearestTread(p,-gap+.00015f);
            return q+Vector3.up*Max(0,-field.Gap(q)+.00003f);
        }
        static bool Clear(Vector3 p,Vector3 half,ContactField field)=>
            field.Gap(p-half)>=0&&field.Gap(p+half)>=0&&field.Gap(p)>=0;
        // Project both sides together. At a sharp corner shorten the guide
        // towards its last supported section instead of stretching its tip.
        static void Constrain(ref Vector3 center,ref Vector3 half,Vector3 anchor,float reach,ContactField field){
            var a=Outside(center-half,field);var b=Outside(center+half,field);
            var mid=Outside((a+b)*.5f,field);
            if(reach>0)mid=anchor+Vector3.ClampMagnitude(mid-anchor,reach);
            var side=Vector3.ClampMagnitude((b-a)*.5f,half.magnitude);
            if(!Clear(mid,side,field)){
                if(reach>0&&field.Gap(mid)<0){
                    float lo=0,hi=1;
                    for(int i=0;i<7;i++){
                        float t=(lo+hi)*.5f;
                        if(field.Gap(Vector3.Lerp(anchor,mid,t))<0)hi=t;else lo=t;
                    }
                    mid=Vector3.Lerp(anchor,mid,lo);
                }
                mid=Outside(mid,field);
                for(int i=0;i<5&&!Clear(mid,side,field);i++)side*=.5f;
                if(!Clear(mid,side,field))side=Vector3.zero;
            }
            center=mid;half=side;
        }
        public void Apply(SkinnedMeshRenderer body,Mesh baked,ContactField field,float dt){
            Contacts=0;MaxDeflection=MaxStretch=0;
            body.BakeMesh(baked,true);baked.GetVertices(skin);
            var matrix=body.localToWorldMatrix;
            for(int i=0;i<world.Length;i++)world[i]=bones[i].localToWorldMatrix*bind[i];
            float Weight(int n)=>layer.GetBlendShapeWeight(n)*.01f;
            var wind=new Vector3(Weight(0)-Weight(1),.13f*(Weight(0)+Weight(1))+.19f*(Weight(2)+Weight(3)),Weight(2)-Weight(3));
            float release=dt>0&&dt<.15f?Exp(-dt*29):0;
            for(int k=0;k<source.Length;){
                var tri=surface[k];var bary=binding[k];
                int end=k+(int)tri.w;
                var root=matrix.MultiplyPoint3x4(skin[(int)tri.x]*bary.x+skin[(int)tri.y]*bary.y+skin[(int)tri.z]*bary.z);
                var m=Frame(weights[k]);
                var inv=m.inverse;
                if(Abs(m.determinant)<.000001f){
                    System.Array.Copy(source,k,output,k,end-k);k=end;continue;
                }
                var basePoint=(source[k]+source[k+1])*.5f;
                var solved=root;var prior=root;
                for(int j=k;j<end;j+=2){
                    Vector3 motion=wind*binding[j].w;
                    var rest=(source[j]+source[j+1])*.5f;
                    var half=m.MultiplyVector((source[j+1]-source[j])*.5f);
                    var free=root+m.MultiplyVector(rest-basePoint+motion);
                    float length=Vector3.Distance(free,prior);
                    var point=j==k?root:free+memory[j/2]*release;
                    if(j!=k)point=solved+Vector3.ClampMagnitude(point-solved,length);
                    if(!Clear(point,half,field)){
                        Constrain(ref point,ref half,solved,length,field);
                        Contacts++;
                    }
                    if(j!=k){
                        MaxStretch=Max(MaxStretch,Vector3.Distance(point,solved)-length);
                        MaxDeflection=Max(MaxDeflection,Vector3.Distance(point,free));
                    }
                    memory[j/2]=point-free;prior=free;solved=point;
                    var local=inv.MultiplyPoint3x4(point)-motion;
                    var width=inv.MultiplyVector(half);
                    output[j]=local-width;output[j+1]=local+width;
                }
                k=end;
            }
            copy.SetVertices(output);
            if(layer.sharedMesh!=copy)layer.sharedMesh=copy;
        }
    }
}
