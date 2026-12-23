using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Axis75;
using Axis75.Gameplay;
using Object=UnityEngine.Object;
using Result=Axis75.Gameplay.AxisImpactRig.MoveResult;

namespace Sengine.Editor {
    public static class TerrainChecks {
        const float Dt=1f/60;
        static void Verify(bool ok,string why){
            if(!ok)throw new InvalidOperationException("Terrain check failed for "+why);
        }
        static AxisImpactRig Spawn(bool female){
            string name=female?"Axis_Female_Impact":"Axis_Male_Impact";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Axis75Impact/Prefabs/"+name+".prefab");
            var actor=Object.Instantiate(prefab).GetComponent<AxisImpactRig>();
            var groom=actor.GetComponent<Groom>();groom.UseVariant(2);
            groom.enabled=false;groom.Renderer.enabled=false;
            actor.automatic=false;actor.terrainContacts=true;actor.Build();
            return actor;
        }
        static GameObject Box(Vector3 center,Vector3 size){
            var obj=new GameObject("Test surface");
            obj.transform.position=center;obj.AddComponent<BoxCollider>().size=size;
            Physics.SyncTransforms();return obj;
        }
        static void Guards(bool female){
            var r=Spawn(female);var tr=r.transform;
            var pad=Box(Vector3.down*.5f,new Vector3(3,1,3));
            Result Walk(float z)=>r.AdvanceOnGround(Vector3.forward*z,Dt);
            void Reset(){
                tr.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                r.ReleaseGround();Physics.SyncTransforms();
            }
            Verify(Walk(2)==Result.Edge&&tr.position.z<1.5f,"edge");
            Reset();
            var curb=Box(new Vector3(0,.06f,1.3f),new Vector3(3,.12f,1.2f));
            Verify(Walk(.98f)==Result.Clear&&tr.position.y>.01f,"curb");
            Reset();
            curb.transform.position+=Vector3.up*.29f;Physics.SyncTransforms();
            Verify(Walk(.98f)==Result.Step,"high step");
            Object.DestroyImmediate(curb);
            Reset();
            var ceiling=Box(Vector3.up*1.52f,new Vector3(3,.2f,3));
            Verify(Walk(.12f)==Result.Obstacle,"headroom");
            Object.DestroyImmediate(ceiling);
            Reset();
            pad.transform.rotation=Quaternion.Euler(0,0,42);
            pad.transform.position=pad.transform.rotation*Vector3.down*.5f;Physics.SyncTransforms();
            Verify(Walk(0)==Result.Slope,"steep slope");
            pad.transform.rotation=Quaternion.Euler(0,0,12);
            pad.transform.position=pad.transform.rotation*Vector3.down*.5f;Physics.SyncTransforms();
            Verify(Walk(.05f)==Result.Clear,"cross slope");
            r.Rig.Sample(0,0,0);r.Sample(Dt);
            Verify(Mathf.Abs(r.Rig.Joint(38).position.y-r.Rig.Joint(72).position.y)>.024f,"independent sole heights");
            pad.transform.rotation=Quaternion.identity;pad.transform.position=Vector3.down*.5f;
            Reset();Walk(0);r.Rig.Sample(0,0,0);r.Sample(Dt);
            Vector3 foot=pad.transform.InverseTransformPoint(r.Rig.Joint(38).position);
            pad.transform.position+=new Vector3(.3f,.21f,0);pad.transform.rotation=Quaternion.Euler(0,13,0);
            Physics.SyncTransforms();Walk(0);r.Rig.Sample(0,0,0);r.Sample(Dt);
            Verify(Vector3.Distance(tr.position,new Vector3(.3f,.21f,0))<.002f&&
                   Vector3.Distance(pad.transform.TransformPoint(foot),r.Rig.Joint(38).position)<.003f&&
                   Quaternion.Angle(tr.rotation,pad.transform.rotation)<.1f,"moving and rotating platform");
            r.Rig.Sample(.2f,0,1,0,.5f);r.Sample(Dt);
            Verify(!r.LeftPlanted&&!r.RightPlanted&&Walk(.1f)==Result.Busy,"airborne release");
            Object.DestroyImmediate(r.gameObject);Object.DestroyImmediate(pad);

            // A valid floor alone must not trigger a recovery under a low ceiling.
            var floor=Box(Vector3.down*.5f,new Vector3(12,1,12));
            var prone=Spawn(female);prone.Life.ResetLife();prone.autoGetUp=false;
            prone.Rig.Sample(0,0,0);prone.Sample(Dt);
            prone.Collapse(BodyZone.Chest,Vector3.forward);
            for(int i=0;i<360;i++){Physics.Simulate(.5f*Dt);prone.Sample(.5f*Dt);}
            var roof=Box(Vector3.up*1.35f,new Vector3(12,.15f,12));
            Verify(!prone.TryGetUp()&&prone.Falling,"recovery under a ceiling");
            Object.DestroyImmediate(roof);Physics.SyncTransforms();
            Verify(prone.TryGetUp()&&prone.GettingUp,$"recovery after clearing the ceiling hp {prone.Life.Health} hip {prone.Link(0).position} speed {prone.Link(0).linearVelocity}");
            prone.Restore();
            Object.DestroyImmediate(prone.gameObject);Object.DestroyImmediate(floor);
        }
        public static void Run(){
            Verify(Application.isBatchMode,"run in a disposable batch editor");
            var original=Physics.simulationMode;
            Physics.simulationMode=SimulationMode.Script;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var grip=TerrainCourse.Traction();var mesh=new Mesh();var vertices=new List<Vector3>(64000);
            float min=10,peakStep=0;int samples=0;
            try{
                Guards(true);Guards(false);
                for(int take=0;take<10;take++){
                    int course=take/2;
                    var ground=TerrainCourse.Create(course,null,grip);
                    var actor=Spawn(take%2==0);
                    var form=actor.GetComponent<BodyProfile>();var face=actor.GetComponent<FaceRig>();
                    actor.Rig.ResetPose();form.Apply();face.ResetMotion();Physics.SyncTransforms();
                    var trial=new TerrainTrial(actor,course);
                    int stages=0;float previous=0;bool hadContact=false;
                    var skins=new[]{form.Skin,face.Skin};
                    for(int i=0;i<1080;i++){
                        if(actor.Falling){Physics.Simulate(.5f*Dt);Physics.Simulate(.5f*Dt);}
                        trial.Tick(Dt);form.Step(Dt);face.Step(Dt);
                        stages|=1<<trial.Stage;
                        Verify(actor.GroundState==Result.Clear,"unexpected stop in trial "+take);
                        bool stairFall=course>=3&&actor.Busy;
                        if(i%6!=0&&trial.Stage!=4&&!stairFall)continue;
                        actor.FinishPose();
                        if(stairFall){
                            float correction=actor.LastLift+actor.LocalCorrection(0);
                            if(hadContact){
                                float step=Mathf.Abs(correction-previous);
                                peakStep=Mathf.Max(step,peakStep);
                                Verify(step<.0075f,"pelvis correction spike at "+take+"/"+i);
                            }
                            previous=correction;hadContact=true;
                        }
                        float low=100;
                        foreach(var skin in skins){
                            skin.BakeMesh(mesh,true);mesh.GetVertices(vertices);
                            var m=skin.localToWorldMatrix;
                            foreach(var local in vertices){
                                var p=m.MultiplyPoint3x4(local);
                                low=Mathf.Min(low,p.y-TerrainCourse.Height(course,p.x,p.z));
                            }
                        }
                        Verify(float.IsFinite(low)&&low>=-.0002f,$"penetration at {take}/{i}, gap {low}");
                        if(trial.Stage<2&&(actor.LeftPlanted||actor.RightPlanted))
                            Verify(low<.035f,$"unsupported stride at {take}/{i}, gap {low}");
                        min=Mathf.Min(min,low);samples++;
                        if(trial.Stage==4)break;
                    }
                    Verify(stages==31&&!actor.Busy&&actor.transform.position.z>4,"incomplete trial "+take);
                    actor.Restore();Object.DestroyImmediate(actor.gameObject);
                    if(ground.TryGetComponent<MeshFilter>(out var filter))Object.DestroyImmediate(filter.sharedMesh);
                    Object.DestroyImmediate(ground);
                    Debug.Log($"Terrain trial {take} complete");
                }
            }finally{
                Physics.simulationMode=original;Object.DestroyImmediate(grip);Object.DestroyImmediate(mesh);
            }
            Debug.Log($"TERRAIN PASS 10 trials, both rigs, edge / curb / step / headroom / slopes / platform / air, {samples} mesh samples, minimum {min:F6} m, peak change in stair pelvis correction {peakStep:F6} m/frame");
        }
    }
}
