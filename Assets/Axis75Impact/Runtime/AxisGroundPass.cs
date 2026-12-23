using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Axis75.Gameplay {
    // Runs after BodyProfile (95), FaceRig (120) and Groom (145).
    [DefaultExecutionOrder(180),DisallowMultipleComponent]
    public sealed class AxisGroundPass:MonoBehaviour {
        internal bool finishManualPose;
        AxisImpactRig owner;
        Groom groom;
        FaceRig face;
        SkinnedMeshRenderer[] skins;
        Mesh baked;
        readonly List<Vector3> points=new List<Vector3>(48000);
        SkinnedMeshRenderer hair;
        Mesh source,conform;
        Vector3[] baseHair,newHair;
        BoneWeight[] weights;
        Transform[] bones;
        Matrix4x4[] bind;
        Vector3[] gradients;
        bool edited;
        readonly ContactOffsets contacts=new ContactOffsets();
        float filtered,rate;
        public float Correction(Transform joint)=>contacts.Offset(joint);
        public float Peak=>contacts.Peak;
        public void Bind(AxisImpactRig rig){
            owner=rig;
            groom=GetComponent<Groom>();face=GetComponent<FaceRig>();
            skins=GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if(!baked){baked=new Mesh{name="Sengine • contact sample",hideFlags=HideFlags.HideAndDontSave};baked.MarkDynamic();}
        }
        void LateUpdate(){if(owner&&owner.isActiveAndEnabled&&(owner.automatic||finishManualPose))owner.FinishPose();}
        static Vector3 Gradient(Matrix4x4 m,Vector3 n)=>m.transpose.MultiplyVector(n);
        static void Free(Mesh m){
            if(!m)return;
            if(Application.isPlaying)Destroy(m);else DestroyImmediate(m);
        }
        void Unbend(){
            if(hair&&conform&&hair.sharedMesh==conform)hair.sharedMesh=source;
            edited=false;
        }
        void Forget(){
            Unbend();Free(conform);conform=null;source=null;
        }
        void OnDestroy(){contacts.Dispose();Forget();Free(baked);}
        void OnDisable(){ResetSurface();}
        public void ResetSurface(){Unbend();contacts.Reset();filtered=rate=0;}
        ContactField field;
        // Lift individual strands in bind space using the transpose of the skin transform.
        void ConformHair(Vector3 normal,float constant){
            var h=groom?groom.Renderer:null;
            if(!h||!h.enabled||!h.gameObject.activeInHierarchy||!h.sharedMesh){Unbend();return;}
            if((owner.Rig.Joint(5).position.y-owner.GroundPoint.y)>(.39f+.01f*groom.lengthCm)*Abs(transform.lossyScale.y)){Unbend();return;}
            if(h!=hair||h.sharedMesh!=conform&&h.sharedMesh!=source){
                Forget();hair=h;source=h.sharedMesh;
                if(!source.isReadable){source=null;return;}
                baseHair=source.vertices;newHair=new Vector3[baseHair.Length];
                weights=source.boneWeights;bones=h.bones;bind=source.bindposes;
                gradients=new Vector3[bind.Length];
            }
            if(weights.Length!=baseHair.Length||bind.Length!=bones.Length)return;
            if(edited){conform.SetVertices(baseHair);edited=false;}
            h.BakeMesh(baked,true);baked.GetVertices(points);
            var matrix=h.localToWorldMatrix;var row=Gradient(matrix,normal);
            float bias=Vector3.Dot(h.transform.position,normal)+constant;
            for(int j=0;j<points.Count;j++){
                float gap=owner.terrainContacts?field.Gap(matrix.MultiplyPoint3x4(points[j])):Vector3.Dot(row,points[j])+bias;
                if(gap>=0)continue;
                if(!edited){
                    edited=true;
                    if(!conform){conform=Instantiate(source);conform.name="Sengine • contact hair";conform.hideFlags=HideFlags.HideAndDontSave;conform.MarkDynamic();}
                    for(int i=0;i<bind.Length;i++)gradients[i]=Gradient(bones[i].localToWorldMatrix*bind[i],normal);
                    System.Array.Copy(baseHair,newHair,baseHair.Length);
                }
                var w=weights[j];
                Vector3 g=gradients[w.boneIndex0]*w.weight0+gradients[w.boneIndex1]*w.weight1+
                    gradients[w.boneIndex2]*w.weight2+gradients[w.boneIndex3]*w.weight3;
                newHair[j]+=g*((.00012f-gap)/Max(.000001f,g.sqrMagnitude));
            }
            if(edited){
                conform.SetVertices(newHair);
                if(h.sharedMesh!=conform)h.sharedMesh=conform;
            }else Unbend();
        }
        public float Solve(Vector3 ground,Vector3 normal,float margin,float dt){
            bool localized=owner.terrainContacts&&owner.Busy;
            if(localized)contacts.Begin();
            else{contacts.Reset();filtered=rate=0;}
            if(owner.terrainContacts){
                if(field==null)field=new ContactField(owner.Probe);
                float size=Abs(transform.lossyScale.y);
                field.Start(Max(ground.y+.54f*size,owner.Rig.Joint(0).position.y+.22f*size),2.3f*size,size/25f,margin);
                normal=Vector3.up;
            }
            float constant=-Vector3.Dot(ground,normal)-margin;
            float lowest=0,unbound=0;
            foreach(var skin in skins){
                if(!skin||!skin.enabled||!skin.gameObject.activeInHierarchy||!skin.sharedMesh||groom&&skin==groom.Renderer)continue;
                bool bound=localized&&contacts.Bind(skin);
                if(face&&skin==face.Skin&&Vector3.Dot(owner.Rig.Joint(5).position-ground,normal)>.41f*Abs(transform.lossyScale.y))continue;
                skin.BakeMesh(baked,true);baked.GetVertices(points);
                if(owner.terrainContacts){
                    var matrix=skin.localToWorldMatrix;
                    for(int i=0;i<points.Count;i++){
                        float gap=field.Gap(matrix.MultiplyPoint3x4(points[i]));
                        if(gap>=0)continue;
                        lowest=Min(lowest,gap);
                        if(bound)contacts.Require(i,-gap+.0001f,matrix.MultiplyPoint3x4(points[i]));
                        else unbound=Min(unbound,gap);
                    }
                    continue;
                }
                var row=Gradient(skin.localToWorldMatrix,normal);
                float bias=Vector3.Dot(skin.transform.position,normal)+constant;
                for(int i=0;i<points.Count;i++)lowest=Min(lowest,Vector3.Dot(row,points[i])+bias);
            }
            float lift=-lowest/normal.y;
            if(localized){
                // Only a small, critically damped part moves the complete skeleton.
                // The contacting skin groups absorb the remainder on the same frame.
                float size=Abs(transform.lossyScale.y);
                float target=Min(.014f*size,lift*.38f);
                float tick=Clamp(dt,0,.05f);
                float next=tick>0?SmoothDamp(filtered,target,ref rate,.078f,.14f*size,tick):filtered;
                filtered=MoveTowards(filtered,next,.13f*size*tick);
                lift=Max(-unbound,filtered);
                contacts.Apply(lift,tick,field.Adjust);
            }
            if(lift>0)owner.Rig.Joint(0).position+=Vector3.up*lift;
            ConformHair(normal,constant);
            return lift;
        }
    }

    public sealed partial class AxisImpactRig {
        [Header("Final mesh support")]
        public bool meshContacts=true;
        [Range(.00025f,.004f)] public float clearance=.0018f;
        public Vector3 GroundPoint{get;private set;}
        public Vector3 GroundNormal{get;private set;}=Vector3.up;
        public float LastLift{get;private set;}
        float contactDelta;
        public float LocalCorrection(int joint)=>groundPass?groundPass.Correction(Rig.Joint(joint)):0;
        public float PeakLocalCorrection=>groundPass?groundPass.Peak:0;
        AxisGroundPass groundPass;
        void BindSurface(){
            groundPass=GetComponent<AxisGroundPass>();
            if(!groundPass)groundPass=gameObject.AddComponent<AxisGroundPass>();
            groundPass.Bind(this);
        }
        bool SupportBelow(Vector3 origin,out RaycastHit best)=>
            Probe(origin+Vector3.up*(.31f*Unit),2.2f*Unit,out best);
        // In manually sampled projects call this once, after all skin and groom animation.
        public void FinishPose(){
            if(!Ready||!groundPass)return;
            LastLift=0;
            if(!meshContacts||!SupportBelow(joints[0].position,out var ground)){groundPass.ResetSurface();return;}
            GroundNormal=ground.normal;GroundPoint=ground.point;
            LastLift=groundPass.Solve(ground.point,ground.normal,Max(.00025f,clearance),contactDelta);
            if(LastLift>0&&!Falling){
                var delta=Vector3.up*LastLift;
                for(int i=0;i<LinkCount;i++){links[i].transform.position+=delta;last[i]+=delta;}
                if(motion&&motion.enabled&&motion.Model)motion.Model.position+=delta;
            }
        }
    }
}
