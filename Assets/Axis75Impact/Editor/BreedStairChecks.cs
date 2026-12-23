using System.Collections.Generic;
using UnityEngine;
using UnityEditor.SceneManagement;
using Axis75;
using Axis75.Animals;
using Axis75.Gameplay;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Sengine.Editor {
    public static class BreedStairChecks {
        public static void Run(){
            if(!Application.isBatchMode)throw new System.InvalidOperationException("Run in batch mode.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var prior=Physics.simulationMode;
            Physics.simulationMode=SimulationMode.Script;
            int profiles=0,trials=0,stops=0,samples=0;
            var failures=new List<string>();
            var mesh=new Mesh();var vertices=new List<Vector3>(64000);
            var grip=TerrainCourse.Traction();
            try{
                foreach(var species in new[]{Species.Dog,Species.Cat})
                foreach(string name in AnimalStairProfiles.Names(species)){
                    var shape=AnimalStairProfiles.Get(name);
                    var rig=AnimalRig.Create(shape);
                    profiles++;
                    rig.automatic=false;
                    var coat=rig.GetComponent<Groom>();var face=rig.GetComponent<FaceRig>();
                    coat.automaticLOD=false;coat.SetDetail(1);
                    foreach(int track in new[]{3,4}){
                        bool high=TerrainCourse.Rise>rig.Withers*rig.stepFraction;
                        Test(track,TerrainCourse.Rise,high);
                        if(high)Test(track,AnimalStairProfiles.PetStep(rig),false);
                    }
                    Object.DestroyImmediate(rig.gameObject);
                    void Test(int track,float rise,bool shouldStop){
                        trials++;
                        var ground=TerrainCourse.Create(track,null,grip);
                        AnimalStairProfiles.SetHeight(ground,rise);
                        Physics.SyncTransforms();face.ResetMotion();
                        var lab=new AnimalFallTrial(rig,track);
                        const float dt=1f/60;
                        int mask=0,before=0,blocked=0,stages=0;
                        var previous=new Vector3[4];
                        float drift=0,vertical=0,delta=0,low=10,gap=0,travel=0,peak=0,local=0;
                        float Floor(Vector3 v)=>TerrainCourse.Height(track,v.x,v.z)*rise/TerrainCourse.Rise;
                        bool finite=true;float tailStep=0;
                        for(int i=0;i<720;i++){
                            if(rig.Falling){Physics.Simulate(dt*.5f);Physics.Simulate(dt*.5f);}
                            bool physics=rig.Falling;
                            Vector3 tail=rig.Joint(23).position;
                            lab.Tick(dt);face.Step(dt);coat.Step(dt);
                            bool handoff=physics&&rig.GettingUp;
                            if(handoff)tailStep=(rig.Joint(23).position-tail).magnitude/rig.Withers;
                            stages|=1<<lab.Stage;
                            if(lab.Stage==0){
                                if(rig.GroundState!=AnimalRig.SupportState.Clear)blocked++;
                                travel=rig.transform.position.z;
                            }
                            int flags=0;
                            for(int j=0;j<4;j++){
                                var p=rig.Paw(j).position;
                                finite&=float.IsFinite(p.sqrMagnitude);
                                if(rig.PawPlanted(j)){
                                    flags|=1<<j;mask|=flags;
                                    if((before&(1<<j))!=0)drift=Max(drift,(previous[j]-p).magnitude);
                                    gap=Max(gap,Abs(p.y-Floor(p)-rig.PawRadius));
                                }
                                if(i>0&&lab.Stage==0)vertical=Max(vertical,Abs(p.y-previous[j].y));
                                if(lab.Stage==2)delta=Max(delta,(p-previous[j]).magnitude);
                                previous[j]=p;
                            }
                            before=flags;
                            if(i%16==0||handoff||lab.Stage==3){
                                rig.FinishPose();
                                var pass=rig.GetComponent<PawGroundPass>();
                                peak=Max(peak,pass.PeakCorrection);local=Max(local,pass.PeakVertexAdjustment);
                                void Sample(SkinnedMeshRenderer skin){
                                    if(!skin||!skin.enabled||!skin.sharedMesh)return;
                                    skin.BakeMesh(mesh,true);mesh.GetVertices(vertices);var m=skin.localToWorldMatrix;
                                    foreach(var v in vertices){
                                        var p=m.MultiplyPoint3x4(v);
                                        float depth=p.y-Floor(p);
                                        finite&=float.IsFinite(depth);low=Min(low,depth);
                                    }
                                }
                                Sample(rig.Body);Sample(coat.Renderer);samples++;
                            }
                            if(lab.Stage==3)break;
                        }
                        bool route=shouldStop?blocked>0&&travel<TerrainCourse.Tread*.5f:blocked==0&&travel>TerrainCourse.Tread;
                        if(shouldStop&&route)stops++;
                        bool ok=finite&&route&&stages==15&&mask==15&&before==15&&low>=-.001f&&low<1&&
                            tailStep<.12f&&gap<.009f&&drift<.006f&&delta<rig.Withers*.12f&&vertical<rise*.68f;
                        var label=name+" "+track+" "+rise.ToString("F4");
                        Debug.Log($"BREED {(ok?"OK":"FAIL")} {label} stages={stages} stop={blocked} z={travel:F3} dy={vertical:F4} rise={delta:F4} drift={drift:F4} gap={gap:F4} min={low:F5} palette={peak:F4} vertex={local:F4} tail={tailStep:F4}");
                        if(!ok)failures.Add(label);
                        rig.CancelFall();rig.ResetTerrain();Object.DestroyImmediate(ground);
                    }
                }
            }finally{
                Physics.simulationMode=prior;Object.DestroyImmediate(mesh);Object.DestroyImmediate(grip);
            }
            if(failures.Count>0)throw new System.InvalidOperationException("Stair checks failed for "+string.Join(", ",failures));
            Debug.Log($"BREED STAIRS PASS profiles={profiles} trials={trials} safeStops={stops} samples={samples}");
        }
    }
}
