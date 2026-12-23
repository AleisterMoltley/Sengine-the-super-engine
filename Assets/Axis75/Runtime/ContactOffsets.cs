using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75 {
    // Additional translations in the skinning palette, shared by renderers using
    // the same joints. Physics, authored rest lengths and source assets stay intact.
    internal sealed class ContactOffsets {
        sealed class Node {
            public Transform source,output;
            public float need,amount;
            public Node parent;
            public float length;
        }
        struct Touch { public int vertex;public float lift;public Vector3 point; }
        sealed class Binding {
            public SkinnedMeshRenderer skin;
            public Mesh asset;
            public Transform[] original,render;
            public Node[] nodes;
            public BoneWeight[] weights;
            public readonly List<Touch> hits=new List<Touch>(256);
            public Mesh copy;
            public Matrix4x4[] bind;
            public Vector3[] source,vertices;
            public bool dirty;
            public void Clear(){
                if(skin&&copy&&skin.sharedMesh==copy)skin.sharedMesh=asset;
                if(copy){
                    if(Application.isPlaying)Object.Destroy(copy);else Object.DestroyImmediate(copy);
                }
                dirty=false;copy=null;
            }
        }
        readonly Dictionary<Transform,Node> map=new Dictionary<Transform,Node>();
        readonly List<Node> nodes=new List<Node>();
        readonly List<Binding> bindings=new List<Binding>();
        Binding current;
        bool active;
        public float Peak{get;private set;}
        public float Offset(Transform joint)=>active&&joint&&map.TryGetValue(joint,out var n)?n.amount:0;
        public void Begin(){
            Peak=0;Residual=0;
            foreach(var b in bindings){
                b.hits.Clear();
                if(b.dirty&&b.copy)b.copy.SetVertices(b.source);
                b.dirty=false;
            }
            foreach(var n in nodes){
                n.need=0;
                if(n.output)n.output.localPosition=Vector3.zero;
            }
        }
        public bool Bind(SkinnedMeshRenderer skin){
            current=null;
            if(!skin||!skin.sharedMesh||!skin.sharedMesh.isReadable)return false;
            Binding b=null;
            foreach(var entry in bindings)if(entry.skin==skin){b=entry;break;}
            bool fresh=b==null;
            if(fresh){
                b=new Binding{skin=skin,original=skin.bones};
                int count=b.original.Length;
                if(count==0)return false;
                b.nodes=new Node[count];b.render=new Transform[count];
                for(int i=0;i<count;i++){
                    var t=b.original[i];
                    if(!t)continue;
                    if(!map.TryGetValue(t,out var n)){
                        var obj=new GameObject("Contact offset"){hideFlags=HideFlags.DontSave};
                        obj.transform.SetParent(t,false);
                        n=new Node{source=t,output=obj.transform};
                        nodes.Add(n);map.Add(t,n);
                    }
                    b.nodes[i]=n;b.render[i]=n.output;
                }
                foreach(var n in nodes){
                    if(n.source.parent&&map.TryGetValue(n.source.parent,out var parent)){
                        n.parent=parent;n.length=Vector3.Distance(parent.source.position,n.source.position);
                    }
                }
                bindings.Add(b);
            }
            if(b.asset!=skin.sharedMesh&&(!b.copy||skin.sharedMesh!=b.copy)){
                b.Clear();
                b.asset=skin.sharedMesh;b.weights=b.asset.boneWeights;
            }
            if(b.weights.Length!=b.asset.vertexCount)return false;
            if(!active||fresh)b.skin.bones=b.render;
            current=b;return true;
        }
        public void Require(int index,float lift,Vector3 point,float jointLift=float.PositiveInfinity){
            if(current==null||lift<=0)return;
            current.hits.Add(new Touch{vertex=index,lift=lift,point=point});
            // Only the shared vertical component belongs in the bone palette.
            // Keep the full depth above for the local vertex pass.
            lift=Min(lift,jointLift);
            BoneWeight w=current.weights[index];
            var table=current.nodes;
            Mark(table[w.boneIndex0],w.weight0,lift);
            Mark(table[w.boneIndex1],w.weight1,lift);
            Mark(table[w.boneIndex2],w.weight2,lift);
            Mark(table[w.boneIndex3],w.weight3,lift);
        }
        static void Mark(Node n,float weight,float lift){
            if(weight>0&&n!=null)n.need=Max(n.need,lift);
        }
        public float Residual{get;private set;}
        internal delegate Vector3 Correction(Vector3 p,float depth);
        public void Apply(float common,float dt,Correction correction=null){
            // Limit the change in displacement across adjacent bones. In particular
            // keep fingertips with the palm and face parts with the skull.
            for(int j=nodes.Count-1;j>=0;j--){
                Node n=nodes[j];if(n.parent==null)continue;
                n.parent.need=Max(n.parent.need,n.need-n.length*.34f);
            }
            foreach(var n in nodes){
                if(n.parent!=null)n.need=Max(n.need,n.parent.need-n.length*.34f);
                float desired=Max(0,n.need-common);
                if(correction!=null&&dt>0){
                    float next=Lerp(n.amount,desired,1-Exp(-dt*25));
                    n.amount=MoveTowards(n.amount,next,.29f*Min(.04f,dt));
                }else n.amount=Max(desired,dt>0?n.amount*Exp(-dt*20):0);
                if(n.amount<.00002f)n.amount=0;
                Peak=Max(Peak,n.amount);
                n.output.position=n.source.position+Vector3.up*n.amount;
            }
            active=true;
            if(correction!=null)foreach(var b in bindings)FixResidual(b,common,correction);
        }
        // Invert the blended skin transform only at vertices still inside the surface.
        // Changes are private to this instance and discarded before the next sample.
        void FixResidual(Binding b,float common,Correction correction){
            foreach(var hit in b.hits){
                var w=b.weights[hit.vertex];var t=b.nodes;
                float shift=common+t[w.boneIndex0].amount*w.weight0+t[w.boneIndex1].amount*w.weight1+
                    t[w.boneIndex2].amount*w.weight2+t[w.boneIndex3].amount*w.weight3;
                float depth=hit.lift-shift;
                if(depth<=0)continue;
                if(!b.dirty){
                    if(!b.copy){
                        b.copy=Object.Instantiate(b.asset);b.copy.hideFlags=HideFlags.HideAndDontSave;
                        b.copy.name="Contact surface";b.copy.MarkDynamic();
                        b.bind=b.asset.bindposes;b.source=b.asset.vertices;b.vertices=new Vector3[b.source.Length];
                    }
                    if(b.skin.sharedMesh!=b.copy)b.skin.sharedMesh=b.copy;
                    System.Array.Copy(b.source,b.vertices,b.source.Length);
                    b.dirty=true;
                }
                Vector3 motion=correction(hit.point+Vector3.up*shift,depth);
                Vector3 x=Vector3.zero,y=x,z=x;
                void Add(int i,float a){
                    if(a<=0)return;
                    var m=b.original[i].localToWorldMatrix*b.bind[i];
                    x+=new Vector3(m.m00,m.m01,m.m02)*a;
                    y+=new Vector3(m.m10,m.m11,m.m12)*a;
                    z+=new Vector3(m.m20,m.m21,m.m22)*a;
                }
                Add(w.boneIndex0,w.weight0);Add(w.boneIndex1,w.weight1);
                Add(w.boneIndex2,w.weight2);Add(w.boneIndex3,w.weight3);
                var yz=Vector3.Cross(y,z);float det=Vector3.Dot(x,yz);
                Vector3 delta=Abs(det)>.0000001f?(yz*motion.x+Vector3.Cross(z,x)*motion.y+
                    Vector3.Cross(x,y)*motion.z)/det:y*depth/Max(.000001f,y.sqrMagnitude);
                b.vertices[hit.vertex]+=delta;
                Residual=Max(Residual,motion.magnitude);
            }
            if(b.dirty)b.copy.SetVertices(b.vertices);
        }
        public void Reset(){
            if(!active)return;
            foreach(var b in bindings)if(b.skin){
                b.skin.bones=b.original;
                if(b.copy&&b.skin.sharedMesh==b.copy)b.skin.sharedMesh=b.asset;
                if(b.dirty&&b.copy)b.copy.SetVertices(b.source);
                b.dirty=false;b.hits.Clear();
            }
            foreach(var n in nodes){n.amount=n.need=0;if(n.output)n.output.localPosition=Vector3.zero;}
            active=false;Peak=0;
        }
        public void Dispose(){
            Reset();
            foreach(var n in nodes)if(n.output){
                if(Application.isPlaying)Object.Destroy(n.output.gameObject);
                else Object.DestroyImmediate(n.output.gameObject);
            }
            foreach(var b in bindings)b.Clear();
            nodes.Clear();map.Clear();bindings.Clear();current=null;
        }
    }
}
