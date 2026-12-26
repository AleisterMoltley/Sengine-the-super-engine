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
        // Intersect a horizontal ray with the baked head, independently
        // of the polar parametrization used when growing the hair.
        static void CheckRim(Mesh hair,bool mid,List<Vector3> skull,string name){
            var v=hair.vertices;
            int width=mid?61:121,first=(mid?16:30)*width;
            var center=new Vector2(0,-.013f);
            Vector2 Slice(int col,float y){
                int lo=0,hi=147;
                while(hi-lo>1){
                    int j=(lo+hi)/2;
                    if(skull[j*144+col].y>y)hi=j;else lo=j;
                }
                var a=skull[lo*144+col];var b=skull[hi*144+col];
                var pt=Vector3.Lerp(a,b,InverseLerp(a.y,b.y,y));
                return new Vector2(pt.x,pt.z)-center;
            }
            for(int j=0;j<width-1;j++){
                var p=v[first+j];
                var dir=new Vector2(p.x,p.z)-center;
                float r=dir.magnitude;
                dir/=r;
                var side=new Vector2(dir.y,-dir.x);
                float radius=0;
                var a=Slice(143,p.y);
                for(int l=0;l<144;l++){
                    var b=Slice(l,p.y);
                    float u=Vector2.Dot(a,side),w=Vector2.Dot(b,side);
                    if(u*w<=0&&u!=w){
                        var crossing=Vector2.Lerp(a,b,u/(u-w));
                        radius=Max(radius,Vector2.Dot(dir,crossing));
                    }
                    a=b;
                }
                Require(radius>0&&r-radius<=.0005f&&r-radius>=-.004f,"Detached hairline "+name);
            }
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
                    var skin=face.Skin;
                    skin.BakeMesh(mesh);mesh.GetVertices(points);
                    var toActor=obj.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix*
                        Matrix4x4.Scale(Vector3.one/skin.transform.lossyScale.x);
                    for(int i=0;i<148*144;i++)points[i]=toActor.MultiplyPoint3x4(points[i]);
                    CheckRim(near,false,points,style.ToString());
                    CheckRim(mid,true,points,style.ToString());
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
                        var sk=g.Renderer;
                        var inv=(head.localToWorldMatrix*bind[5]).inverse*sk.transform.localToWorldMatrix*
                            Matrix4x4.Scale(Vector3.one/sk.transform.lossyScale.x);
                        foreach(var p in points){
                            if(!(p.sqrMagnitude<9))throw new Exception("Invalid strand "+style);
                            // A small interior volume in each ear, additional
                            // to the full hull test in the measurement scripts.
                            var pt=inv.MultiplyPoint3x4(p);
                            if(Abs(pt.y-1.656f)>.022f||Abs(pt.z+.005f)>.014f)continue;
                            float x=(Abs(pt.x)-.076f)/.005f;
                            float y=(pt.y-1.656f)/.022f;
                            float z=(pt.z+.005f+.19f*(pt.y-1.656f))/.009f;
                            if(x*x+y*y+z*z<1)throw new Exception("Hair inside ear "+style);
                        }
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
