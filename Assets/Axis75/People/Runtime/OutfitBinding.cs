using UnityEngine;
using System.Collections.Generic;
namespace Axis75
{
    /// <summary>For clothes authored against the same rest transforms. Missing shape channels are skipped.</summary>
    [DefaultExecutionOrder(110)]
    public sealed class OutfitBinding:MonoBehaviour
    {
        public BodyProfile wearer;
        public SkinnedMeshRenderer outfit;
        public bool bindOnStart=true;
        [Tooltip("Keep long hair outside the back and collar of this layer.")]
        public bool hairContact=true;
        [Range(0,.06f)] public float hairPadding;
        Groom registered;
        Mesh topology;
        int[] activeIndices;
        // Ignore unused vertices left in a cropped garment, including the
        // original head. Read from the baked mesh for non-readable imports.
        internal int[] SurfaceIndices(Mesh pose){
            if(topology!=outfit.sharedMesh||activeIndices==null||topology.vertexCount!=pose.vertexCount){
                topology=outfit.sharedMesh;
                var used=new bool[pose.vertexCount];
                foreach(int i in pose.triangles)used[i]=true;
                var active=new List<int>();
                for(int i=0;i<used.Length;i++)if(used[i])active.Add(i);
                activeIndices=active.ToArray();
            }
            return activeIndices;
        }
        void Disconnect(){
            if(registered)registered.Detach(this);
            registered=null;
        }
        void OnDisable()=>Disconnect();
        int[] map;
        Mesh src,dst;
        void Start(){if(bindOnStart)Bind();}
        public bool Bind(){
            Disconnect();topology=null;
            if(!wearer)wearer=GetComponentInParent<BodyProfile>();
            if(!outfit)outfit=GetComponent<SkinnedMeshRenderer>();
            if(!wearer||!wearer.Skin||!outfit||!outfit.sharedMesh||outfit==wearer.Skin)return false;
            var body=wearer.Skin;
            var bones=outfit.bones;
            var known=new Dictionary<string,Transform>();
            foreach(var bone in body.bones)known[bone.name]=bone;
            if(bones.Length==0||bones.Length!=outfit.sharedMesh.bindposes.Length)return false;
            for(int i=0;i<bones.Length;i++){
                if(!bones[i]||!known.TryGetValue(bones[i].name,out var target)){
                    Debug.LogWarning("AXIS 75 – Outfit bone mismatch at "+i,this);return false;
                }
                bones[i]=target;
            }
            outfit.bones=bones;outfit.rootBone=body.rootBone;map=null;Sync();return true;
        }
        void LateUpdate()=>Sync();
        public void Sync(){
            if(!outfit||!wearer||!wearer.Skin||!outfit.sharedMesh||outfit==wearer.Skin){
                Disconnect();return;
            }
            if(registered&&(!hairContact||registered.gameObject!=wearer.gameObject))Disconnect();
            if(hairContact&&isActiveAndEnabled&&!registered&&wearer.TryGetComponent<Groom>(out registered))
                registered.Attach(this);
            var skin=wearer.Skin;
            if(map==null||src!=skin.sharedMesh||dst!=outfit.sharedMesh){
                src=skin.sharedMesh;dst=outfit.sharedMesh;map=new int[src.blendShapeCount];
                for(int k=0;k<map.Length;k++)map[k]=dst.GetBlendShapeIndex(src.GetBlendShapeName(k));
            }
            for(int i=0;i<map.Length;i++)if(map[i]>=0)outfit.SetBlendShapeWeight(map[i],skin.GetBlendShapeWeight(i));
        }
    }
}
