using System;
using System.Collections.Generic;
using Axis75;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

namespace Sengine.Editor
{
    public static class HairChecks
    {
        static void Require(bool ok,string message){
            if(!ok)throw new InvalidOperationException(message);
        }
        static void CheckActor(string sex,UnityEngine.SceneManagement.Scene scene){
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Axis75Impact/Prefabs/Axis_"+sex+"_Impact.prefab");
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            var points=new List<Vector3>();
            try{
                var g=obj.GetComponent<Groom>();
                var face=obj.GetComponent<FaceRig>();
                var rig=obj.GetComponent<AxisRig>();
                rig.ResetPose();
                var head=rig.Joint(5);
                var pose=head.localRotation;
                g.automaticLOD=false;g.simulate=true;
                var origin=obj.transform.position;
                for(int id=0;id<Groom.SalonCount;id++){
                    head.localRotation=pose;
                    face.SetHead((HeadForm)(id%31));face.Step(0);
                    var style=(HairStyle)(4+id);
                    g.SetStyle(style);
                    var near=g.NearMesh;var mid=g.MidMesh;
                    Require(g.GuideCount>0&&near&&mid&&near.vertexCount>mid.vertexCount,"Invalid detail levels "+style);
                    var bones=g.Renderer.bones;
                    var bind=near.bindposes;
                    Require(bind.Length==bones.Length&&mid.bindposeCount==bones.Length,"Guide count "+style);
                    var roots=new Vector3[g.GuideCount];
                    for(int i=0;i<roots.Length;i++)
                        roots[i]=bind[5].MultiplyPoint3x4(bind[6+i*6].inverse.MultiplyPoint3x4(Vector3.zero));
                    float slip=0,stretch=0,travel=0;
                    for(int j=0;j<90;j++){
                        float a=j*PI/45;
                        head.localRotation=pose*Quaternion.Euler(14*Sin(2*a),42*Sin(a),8*Sin(3*a));
                        g.wind=new Vector3(3*Cos(a),0,1.2f*Sin(a));
                        if(j==45)g.SetDetail(1);
                        g.Step(1f/60);
                        for(int i=0;i<roots.Length;i++){
                            var p=head.InverseTransformPoint(bones[6+i*6].position);
                            slip=Max(slip,(p-roots[i]).magnitude);
                        }
                        stretch=Max(stretch,g.MaxStretch);
                        travel=Max(travel,g.TipMotion);
                        if(j%15!=0)continue;
                        Require(g.Renderer.sharedMesh==(j<45?near:mid),"Rebuilt during playback "+style);
                        g.Renderer.BakeMesh(mesh);mesh.GetVertices(points);
                        Require(points.Count==g.Renderer.sharedMesh.vertexCount,"Bake failed "+style);
                        foreach(var p in points)if(!(p.sqrMagnitude<9))throw new Exception("Invalid strand "+style);
                    }
                    Require(slip<.00002f&&stretch<.00002f&&travel<.55f,"Constraint error "+style);
                    if(g.lengthCm>40)Require(travel>.001f,"Static tips "+style);
                    obj.transform.position+=Vector3.right*3;
                    g.Step(.02f);
                    Require(g.TipMotion<.00001f,"Teleport "+style);
                    obj.transform.position=origin;
                    g.SetDetail(2);g.Step(.02f);
                    Require(g.TipMotion<.00001f,"Distance reset "+style);
                    Debug.Log(FormattableString.Invariant($"SALON {sex},{style},{near.vertexCount},{mid.vertexCount},{roots.Length},{slip*1000:F6},{stretch*1000:F6},{travel*1000:F3}"));
                }
                g.SetStyle(HairStyle.Straight);g.Step(.02f);
                Require(g.Renderer.enabled&&g.GuideCount==0&&g.NearMesh.blendShapeCount==4,"Legacy reset");
                g.SetLength(0);
                Require(!g.Renderer.enabled,"Zero hair length");
                Debug.Log($"HAIR PASS {sex} {Groom.SalonCount} styles");
            }finally{
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(obj);
            }
        }
        [MenuItem("Tools/Sengine/Check human hair")]
        public static void Run(){
            var scene=EditorSceneManager.NewPreviewScene();
            try{
                CheckActor("Male",scene);CheckActor("Female",scene);
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
