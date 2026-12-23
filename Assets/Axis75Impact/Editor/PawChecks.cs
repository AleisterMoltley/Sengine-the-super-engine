using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using Axis75;
using Axis75.Animals;
using Axis75.Gameplay;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Sengine.Editor {
    public static class PawChecks {
        static void Verify(bool pass,string why){
            if(!pass)throw new System.InvalidOperationException("Paw check failed on "+why);
        }
        public static void Run(){
            Verify(Application.isBatchMode,"run in batch mode");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var grip=TerrainCourse.Traction();
            var mesh=new Mesh();var vertices=new List<Vector3>(64000);
            float worst=100;int samples=0;
            foreach(string species in new[]{"Dog","Cat"}){
                string id="Axis_"+species;
                var go=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Axis75/Studio/{id}/{id}.prefab"));
                var rig=go.GetComponent<AnimalRig>();var coat=go.GetComponent<Groom>();
                var face=go.GetComponent<FaceRig>();
                rig.automatic=false;rig.terrainIK=true;rig.terrain=1;
                coat.automaticLOD=false;coat.SetDetail(1);
                const float dt=1f/60;
                for(int track=0;track<5;track++){
                    rig.advanceWithGait=false;
                    var ground=TerrainCourse.Create(track,null,grip);
                    Physics.SyncTransforms();
                    foreach(var gait in new[]{AnimalGait.Walk,AnimalGait.Trot,AnimalGait.Gallop}){
                        var label=species+" "+track+" "+gait;
                        rig.ReleaseGround();go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                        float speed=rig.TravelSpeed(gait),peak=0,gap=0,slip=0,offset=0;
                        int flags=0,stops=0;
                        var mark=new Vector3[4];int before=0;
                        for(int i=0;i<135;i++){
                            if(rig.AdvanceOnGround(Vector3.forward*(speed*dt),dt)!=AnimalRig.SupportState.Clear)stops++;
                            rig.Sample(gait,(i+1)*dt/rig.CycleDuration(gait),dt);
                            face.Step(dt);coat.Step(dt);
                            int mask=0;
                            for(int j=0;j<4;j++)if(rig.PawPlanted(j)){
                                mask|=1<<j;var pos=rig.Paw(j).position;
                                if((before&(1<<j))!=0)slip=Max(slip,Vector3.Distance(mark[j],pos));
                                mark[j]=pos;
                                float y=TerrainCourse.Height(track,pos.x,pos.z);
                                offset=Max(offset,Abs(pos.y-y-rig.PawRadius));
                            }
                            before=mask;flags|=mask;
                            if(i%6!=0)continue;
                            rig.FinishPose();
                            peak=Max(peak,rig.GetComponent<PawGroundPass>().PeakCorrection);
                            float min=10;
                            void CheckSkin(SkinnedMeshRenderer skin){
                                if(!skin||!skin.enabled||!skin.sharedMesh)return;
                                skin.BakeMesh(mesh,true);mesh.GetVertices(vertices);var m=skin.localToWorldMatrix;
                                foreach(var v in vertices){
                                    Vector3 p=m.MultiplyPoint3x4(v);
                                    min=Min(min,p.y-TerrainCourse.Height(track,p.x,p.z));
                                }
                            }
                            CheckSkin(rig.Body);CheckSkin(coat.Renderer);
                            Verify(float.IsFinite(min),label);
                            if(mask!=0)gap=Max(gap,min);
                            worst=Min(worst,min);samples++;
                        }
                        Verify(flags==15&&stops==0&&go.transform.position.z>speed*2.15f,label+" travel");
                        Verify(slip<.006f&&offset<.01f&&gap<.012f,label+" unstable paw support");
                        Debug.Log($"PAW {label} flags={flags} stops={stops} gap={gap:F4} low={worst:F5} slip={slip:F4} ankle={offset:F4} peak={peak:F4} z={go.transform.position.z:F2}");
                    }
                    var trial=new PawTrial(rig);
                    var last=new Vector3[4];int held=0;float drift=0;
                    for(int i=0;i<360;i++){
                        trial.Tick(dt);
                        int current=0;
                        for(int j=0;j<4;j++)if(rig.PawPlanted(j)){
                            var point=rig.Paw(j).position;
                            if((held&(1<<j))!=0)drift=Max(drift,Vector3.Distance(last[j],point));
                            last[j]=point;current|=1<<j;
                        }
                        held=current;
                        Verify(rig.GroundState==AnimalRig.SupportState.Clear,"gait transition hit an obstacle");
                    }
                    Verify(drift<.006f&&rig.gait==AnimalGait.Gallop,species+" gait transition "+track);
                    if(ground.TryGetComponent<MeshFilter>(out var filter))Object.DestroyImmediate(filter.sharedMesh);
                    Object.DestroyImmediate(ground);
                }
                // Park all four feet, then translate and turn their common supporting collider.
                var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.transform.position=Vector3.down*.5f;floor.transform.localScale=new Vector3(5,1,5);
                rig.RestartGait();go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                Physics.SyncTransforms();rig.AdvanceOnGround(Vector3.zero,dt);rig.Sample(AnimalGait.Idle,0,dt);
                var planted=new Vector3[4];
                for(int j=0;j<4;j++)planted[j]=floor.transform.InverseTransformPoint(rig.Paw(j).position);
                floor.transform.position+=new Vector3(.3f,.14f,0);floor.transform.rotation=Quaternion.Euler(0,19,0);
                Physics.SyncTransforms();rig.AdvanceOnGround(Vector3.zero,dt);rig.Sample(AnimalGait.Idle,0,dt);
                for(int j=0;j<4;j++)
                    Verify(Vector3.Distance(rig.Paw(j).position,floor.transform.TransformPoint(planted[j]))<.003f,species+" platform");
                Verify(rig.AdvanceOnGround(Vector3.forward*3,dt)==AnimalRig.SupportState.Edge,species+" ledge");
                Object.DestroyImmediate(floor);Object.DestroyImmediate(go);
            }
            Object.DestroyImmediate(grip);Object.DestroyImmediate(mesh);
            Verify(worst>=-.0002f,"penetrating terrain");
            Debug.Log($"PAWS PASS 30 trials, 10 gait transitions, platform and ledge, {samples} mesh samples, minimum {worst:F6} m");
        }
    }
}
