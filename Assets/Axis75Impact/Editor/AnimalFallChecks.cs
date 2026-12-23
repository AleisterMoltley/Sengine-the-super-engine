using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Axis75;
using Axis75.Animals;
using Axis75.Gameplay;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Sengine.Editor {
    public static class AnimalFallChecks {
        static void Check(bool ok,string detail){
            if(!ok)throw new System.InvalidOperationException("Animal recovery check failed on "+detail);
        }
        public static void Run(){
            Check(Application.isBatchMode,"run in batch mode");
            EditorSceneManager.OpenScene("Assets/Axis75Impact/Demo/AnimalFallLab.unity");
            var demo=Object.FindFirstObjectByType<AnimalFallLab>();
            Check(demo&&demo.dog&&demo.cat&&demo.ground&&demo.view,"demo references");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var prior=Physics.simulationMode;
            Physics.simulationMode=SimulationMode.Script;
            try{
                foreach(string species in new[]{"Dog","Cat"}){
                    var id="Axis_"+species;
                    var asset=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Axis75/Studio/{id}/{id}.prefab");
                    for(int track=0;track<5;track++){
                        Trial(asset,track,true);
                        Trial(asset,track,false);
                    }
                    Interrupt(asset);
                }
                Debug.Log("ANIMAL FALL PASS");
            }finally{Physics.simulationMode=prior;}
        }
        static void Trial(GameObject asset,int track,bool fine){
            var go=Object.Instantiate(asset);
            var rig=go.GetComponent<AnimalRig>();var coat=go.GetComponent<Groom>();var face=go.GetComponent<FaceRig>();
            coat.automaticLOD=false;coat.SetDetail(1);
            var grip=TerrainCourse.Traction();var ground=TerrainCourse.Create(track,null,grip);
            Physics.SyncTransforms();
            var scene=new AnimalFallTrial(rig,track);
            float dt=fine?1f/60:.02f;
            int falls=0,rises=0,stood=0,mask=0,samples=0;
            float clearance=10,gap=0,hipStep=0;
            var mesh=new Mesh();var vertices=new List<Vector3>(64000);
            var label=asset.name+" "+TerrainCourse.Names[track]+(fine?" 120 Hz":" 50 Hz");
            rig.Fell+=()=>falls++;rig.StartedRising+=_=>rises++;rig.StoodUp+=()=>stood++;
            Vector3 last=rig.Joint(0).position;
            for(int i=0;i<12/dt;i++){
                if(rig.Falling){
                    Physics.Simulate(fine?dt*.5f:dt);
                    if(fine)Physics.Simulate(dt*.5f);
                }
                scene.Tick(dt);face.Step(dt);coat.Step(dt);
                if(scene.Stage==1&&(mask&2)==0){
                    for(int j=0;j<AnimalRig.LinkCount;j++){
                        var link=rig.Link(j);
                        Check(link&&!link.isKinematic&&link.mass>0,label+" body");
                        if(j>0)Check(link.GetComponent<CharacterJoint>().connectedBody,label+" joint");
                    }
                    Check(!rig.Collapse(Vector3.zero)&&!rig.TryGetUp(),label+" duplicate or premature transition");
                }
                mask|=1<<scene.Stage;
                var hip=rig.Joint(0).position;
                Check(float.IsFinite(hip.sqrMagnitude),label+" pose");
                if(rig.GettingUp)hipStep=Max(hipStep,(hip-last).magnitude/rig.Withers);
                last=hip;
                if((scene.Stage!=0&&i%(fine?4:8)==0)||scene.Stage==3){
                    rig.FinishPose();float low=10;
                    void Sample(SkinnedMeshRenderer skin){
                        if(!skin||!skin.enabled||!skin.sharedMesh)return;
                        skin.BakeMesh(mesh,true);mesh.GetVertices(vertices);var m=skin.localToWorldMatrix;
                        foreach(var p in vertices){
                            var v=m.MultiplyPoint3x4(p);
                            low=Min(low,v.y-TerrainCourse.Height(track,v.x,v.z));
                        }
                    }
                    Sample(rig.Body);Sample(coat.Renderer);samples++;
                    Check(float.IsFinite(low)&&low>-.001f&&low<2,label+" ground penetration "+low);
                    clearance=Min(clearance,low);
                    if(rig.GettingUp)gap=Max(gap,low);
                }
                if(scene.Stage==3)break;
            }
            Debug.Log($"ANIMAL {label} stages={mask} pose={rig.RiseFrom} samples={samples} min={clearance:F5} gap={gap:F4} hipStep={hipStep:F4}");
            Check(mask==15&&!rig.Busy&&falls==1&&rises==1&&stood==1,label+" sequence");
            Check(!rig.Link(0)&&rig.Grounded&&hipStep<.085f&&gap<.02f,label+" transition");
            for(int j=0;j<4;j++)Check(rig.PawPlanted(j),label+" returned paw "+j);
            Object.DestroyImmediate(mesh);Object.DestroyImmediate(go);
            if(ground.TryGetComponent<MeshFilter>(out var filter))Object.DestroyImmediate(filter.sharedMesh);
            Object.DestroyImmediate(ground);Object.DestroyImmediate(grip);
        }
        static void Interrupt(GameObject asset){
            var go=Object.Instantiate(asset);var rig=go.GetComponent<AnimalRig>();
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.localScale=new Vector3(8,1,8);floor.transform.position=Vector3.down*.5f;
            rig.automatic=false;rig.terrainIK=true;rig.autoGetUp=false;
            Physics.SyncTransforms();rig.Sample(AnimalGait.Idle,0,0);
            var shape=go.AddComponent<BoxCollider>();var host=go.AddComponent<Rigidbody>();
            Check(rig.Collapse(Vector3.right,Vector3.forward*3)&&!shape.enabled&&host.isKinematic,"suspend");
            for(int i=0;i<480;i++){Physics.Simulate(1f/120);rig.Step(1f/120);}
            var roof=GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.transform.localScale=new Vector3(8,.025f,8);roof.transform.position=Vector3.up*rig.Withers*.87f;
            Physics.SyncTransforms();
            Check(rig.Falling&&!rig.TryGetUp(),"blocked ceiling");
            Object.DestroyImmediate(roof);Physics.SyncTransforms();
            Check(rig.TryGetUp()&&rig.GettingUp,"manual recovery");
            rig.CancelFall();
            Check(!rig.Busy&&!rig.Link(0)&&shape.enabled&&!host.isKinematic,"resume on cancellation");
            Check(rig.Collapse(Vector3.zero),"second collapse");
            // Batch Edit Mode does not dispatch lifecycle callbacks on a regular MonoBehaviour.
            rig.enabled=false;rig.SendMessage("OnDisable",SendMessageOptions.RequireReceiver);
            Check(!rig.Busy&&!rig.Link(0)&&shape.enabled&&!host.isKinematic,"disable cleanup");
            Object.DestroyImmediate(go);Object.DestroyImmediate(floor);
        }
    }
}
