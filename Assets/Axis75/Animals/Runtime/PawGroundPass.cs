using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75.Animals {
    [DisallowMultipleComponent,DefaultExecutionOrder(180)]
    public sealed class PawGroundPass:MonoBehaviour {
        readonly ContactOffsets contacts=new ContactOffsets();
        readonly List<Vector3> vertices=new List<Vector3>();
        internal bool finishManualPose;
        AnimalRig owner;
        Groom groom;
        ContactField field;
        Mesh baked;
        public float PeakCorrection=>contacts.Peak;
        public void Bind(AnimalRig actor){
            owner=actor;groom=actor.GetComponent<Groom>();field=new ContactField(actor.Probe);
            if(!baked){baked=new Mesh{name="Paw contacts",hideFlags=HideFlags.HideAndDontSave};baked.MarkDynamic();}
        }
        public void Release(){contacts.Dispose();}
        void OnDisable(){Release();}
        void OnDestroy(){
            Release();
            if(baked){if(Application.isPlaying)Destroy(baked);else DestroyImmediate(baked);}
        }
        void LateUpdate(){if(owner&&(owner.automatic||finishManualPose))Finish(Time.deltaTime);}
        void Resolve(SkinnedMeshRenderer skin){
            if(!skin||!skin.enabled||!skin.gameObject.activeInHierarchy||!contacts.Bind(skin))return;
            skin.BakeMesh(baked,true);baked.GetVertices(vertices);
            var matrix=skin.localToWorldMatrix;
            for(int i=0;i<vertices.Count;i++){
                var p=matrix.MultiplyPoint3x4(vertices[i]);
                float gap=field.Gap(p);
                if(gap<0)contacts.Require(i,-gap+.00008f,p);
            }
        }
        public void Finish(float dt){
            if(!owner||!owner.isActiveAndEnabled||(!owner.Busy&&(!owner.terrainIK||!owner.Grounded))||!owner.meshContacts){
                contacts.Reset();return;
            }
            float size=owner.Withers;
            float high=owner.Busy?Max(owner.Joint(0).position.y,owner.Joint(3).position.y)+size*.85f:
                transform.position.y+size*1.1f;
            field.Start(high,size*2.8f,Clamp(owner.PawRadius,.009f,.04f),Min(.001f,.0025f*size));
            contacts.Begin();Resolve(owner.Body);
            if(groom)Resolve(groom.Renderer);
            contacts.Apply(0,dt,field.Adjust);
        }
    }
}
