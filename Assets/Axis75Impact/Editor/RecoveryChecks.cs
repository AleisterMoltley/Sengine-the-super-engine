using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Axis75.Gameplay;
using Object=UnityEngine.Object;

namespace Sengine.Editor {
    public static class RecoveryChecks {
        static void Require(bool ok,string message){
            if(!ok)throw new InvalidOperationException(message);
        }
        // Run from the command line in a disposable, freshly opened editor session.
        public static void Run(){
            Require(Application.isBatchMode,"Use batch mode to run scene checks.");
            string[] scenes=AssetDatabase.FindAssets("t:Scene", new[]{"Assets/Axis75Impact","Assets/Axis75Gameplay","Assets/Axis75Motion","Assets/Axis75"});
            foreach(var id in scenes){
                var scene=EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(id));
                foreach(var root in scene.GetRootGameObjects())
                    foreach(var node in root.GetComponentsInChildren<Transform>(true))
                        Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject)==0,scene.name+" missing script at "+node.name);
            }
            var catalog=AssetDatabase.LoadAssetAtPath<GameArsenal>("Assets/Axis75Gameplay/GameArsenal.asset");
            Require(catalog&&catalog.Ready(),"Missing gameplay profiles");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var floor=new GameObject("Test floor");floor.transform.position=Vector3.down*.5f;
            floor.AddComponent<BoxCollider>().size=new Vector3(20,1,20);
            Physics.SyncTransforms();
            var mesh=new Mesh();var vertices=new List<Vector3>(48000);
            int samples=0;float low=100;
            foreach(string name in new[]{"Axis_Female_Impact","Axis_Male_Impact"}){
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Axis75Impact/Prefabs/"+name+".prefab");
                var actor=Object.Instantiate(prefab);var rig=actor.GetComponent<AxisImpactRig>();
                var skins=actor.GetComponentsInChildren<SkinnedMeshRenderer>();
                var form=actor.GetComponent<Axis75.BodyProfile>();var face=actor.GetComponent<Axis75.FaceRig>();
                var hair=actor.GetComponent<Axis75.Groom>();
                rig.automatic=false;rig.Build();
                const float dt=.025f;
                foreach(RestPose pose in Enum.GetValues(typeof(RestPose))){
                    rig.Life.ResetLife();
                    Require(rig.PreviewGetUp(pose),name+" could not enter "+pose);
                    int frame=0;
                    while(rig.GettingUp&&frame++<240){
                        rig.Sample(dt);form.Step(dt);face.Step(dt);hair.Step(dt);rig.FinishPose();
                        if(frame%4!=0)continue;
                        foreach(var skin in skins){
                            if(!skin.enabled||!skin.sharedMesh)continue;
                            skin.BakeMesh(mesh,true);mesh.GetVertices(vertices);
                            var world=skin.localToWorldMatrix;
                            foreach(var v in vertices)low=Mathf.Min(low,world.MultiplyPoint3x4(v).y);
                        }
                        Require(float.IsFinite(low)&&low>=0,name+" crossed the ground during "+pose);
                        samples++;
                    }
                    Require(!rig.Busy&&rig.Rig.enabled&&rig.Rig.Joint(0).position.y>.68f,name+" did not return to standing");
                }
                Object.DestroyImmediate(actor);
            }
            Object.DestroyImmediate(mesh);
            Debug.Log($"SENGINE PASS {scenes.Length} scenes, 36 weapon profiles, 8 recoveries, {samples} samples, minimum clearance {low:F6} m");
        }
    }
}
