using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75.Animals {
    [DisallowMultipleComponent,DefaultExecutionOrder(180)]
    public sealed class PawGroundPass:MonoBehaviour {
        readonly ContactOffsets contacts=new ContactOffsets();
        readonly CoatContact guides=new CoatContact();
        public float MaxCoatDeflection=>guides.MaxDeflection;
        public float MaxCoatStretch=>guides.MaxStretch;
        public int CoatContacts=>guides.Contacts;
        readonly List<Vector3> vertices=new List<Vector3>();
        internal bool finishManualPose;
        AnimalRig owner;
        Groom groom;
        ContactField field;
        Mesh baked;
        public float PeakCorrection=>contacts.Peak;
        public float PeakVertexAdjustment=>contacts.Residual;
        public void Bind(AnimalRig actor){
            owner=actor;groom=actor.GetComponent<Groom>();field=new ContactField(actor.Probe);
            if(!baked){baked=new Mesh{name="Paw contacts",hideFlags=HideFlags.HideAndDontSave};baked.MarkDynamic();}
        }
        public void Release(){guides.Release();contacts.Dispose();}
        void OnDisable(){Release();}
        void OnDestroy(){
            Release();
            if(baked){if(Application.isPlaying)Destroy(baked);else DestroyImmediate(baked);}
        }
        void LateUpdate(){if(owner&&(owner.automatic||finishManualPose))Finish(Time.deltaTime);}
        void Resolve(SkinnedMeshRenderer skin,bool coat=false){
            if(!skin||!skin.enabled||!skin.gameObject.activeInHierarchy||!contacts.Bind(skin))return;
            skin.BakeMesh(baked,true);baked.GetVertices(vertices);
            var matrix=skin.localToWorldMatrix;
            for(int i=0;i<vertices.Count;i++){
                var p=matrix.MultiplyPoint3x4(vertices[i]);
                float gap=field.Gap(p);
                if(gap<0){
                    float depth=-gap+.00008f;
                    // Fur compresses locally. A long strand has no authority
                    // to move the shared skin palette or the underlying toes.
                    float shared=coat?0:field.NearestTread(p,depth).y;
                    contacts.Require(i,depth,p,shared);
                }
            }
        }
        public void Finish(float dt){
            if(!owner||!owner.isActiveAndEnabled||(!owner.Busy&&(!owner.terrainIK||!owner.Grounded))||!owner.meshContacts){
                guides.Release();contacts.Reset();return;
            }
            if(groom)groom.EnsureCoatGuides();
            float size=owner.Withers;
            // A long animal can span several steps. Start above the higher
            // end of its back even when the root has crossed a descending edge.
            float high=Max(owner.Joint(0).position.y,owner.Joint(3).position.y)+size*.85f;
            float span=owner.Frame.unit*Abs(transform.lossyScale.y)*(owner.Frame.front+.82f*owner.Frame.a.tail);
            if(!owner.Busy)high=Max(high,transform.position.y+size*1.1f);
            field.Start(high,Max(size*2.8f,size*1.9f+span),Clamp(owner.PawRadius,.009f,.04f),Min(.001f,.0025f*size));
            contacts.Begin();Resolve(owner.Body);
            bool guided=groom&&guides.Bind(groom.Renderer,owner.Body);
            if(!guided&&groom)Resolve(groom.Renderer,true);
            contacts.Apply(0,dt,field.AdjustPaw);
            if(guided)guides.Apply(owner.Body,baked,field,dt);
        }
    }
}
