using System;
using System.Collections.Generic;
using Axis75;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Sengine.Editor
{
    public static class FaceChecks {
        static void Require(bool ok,string message){
            if(!ok)throw new InvalidOperationException(message);
        }
        static void CheckActor(string sex,UnityEngine.SceneManagement.Scene scene){
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Axis75Impact/Prefabs/Axis_"+sex+"_Impact.prefab");
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            var mesh=new Mesh();
            try{
                var a=obj.GetComponent<FaceRig>();
                var rig=obj.GetComponent<AxisRig>();
                rig.ResetPose();
                Require(a&&a.IsHuman&&a.Skin,"Missing human face");
                var sk=a.Skin;
                var src=sk.sharedMesh;
                Require(src.vertexCount==39592&&src.blendShapeCount==52,"Unexpected face layout");
                a.automatic=false;a.saccades=false;a.autoblink=false;
                a.ResetMotion();
                var points=new List<Vector3>(src.vertexCount);
                var neutral=new float[src.blendShapeCount];
                a.SampleExpression(Expression.Neutral,0);
                for(int c=0;c<neutral.Length;c++)neutral[c]=sk.GetBlendShapeWeight(c);
                int poses=0,bakes=0;
                foreach(Expression e in Enum.GetValues(typeof(Expression))){
                    float peak=0;
                    for(int i=0;i<=100;i++){
                        a.SampleExpression(e,i/100f);
                        for(int c=0;c<neutral.Length;c++){
                            float v=sk.GetBlendShapeWeight(c);
                            Require(float.IsFinite(v)&&v>=0&&v<=100.001f,"Invalid blend shape");
                            if(i==0||i==100)Require(Mathf.Abs(v-neutral[c])<.001f,"Non-neutral endpoint");
                            peak=Mathf.Max(peak,Mathf.Abs(v-neutral[c]));
                        }
                        float jaw=Quaternion.Angle(Quaternion.identity,rig.Joint(6).localRotation);
                        Require(float.IsFinite(jaw)&&jaw<23,"Invalid jaw");
                        if(i%25==0||i==54){
                            sk.BakeMesh(mesh);mesh.GetVertices(points);bakes++;
                            foreach(var p in points)Require(float.IsFinite(p.sqrMagnitude),"Non-finite face");
                            if(i==54){
                                var local=obj.transform.worldToLocalMatrix*sk.transform.localToWorldMatrix*
                                    Matrix4x4.Scale(Vector3.one/sk.transform.lossyScale.x);
                                Vector3 Point(int index)=>local.MultiplyPoint3x4(points[index]);
                                int lip=21312+12*65+32;
                                if(e==Expression.Scream)Require(Point(lip).y-Point(lip+22*65).y>.024f,"Mouth too small");
                                if(e==Expression.TongueOut)Require(Point(29649).z>Point(lip).z+.008f,"Tongue inside mouth");
                                if(e==Expression.Blink){
                                    int lid=29650+1635+24;
                                    foreach(int side in new[]{0,4971})
                                        Require(Point(lid+side).y-Point(lid+side+833).y<.0005f,"Blink gap");
                                }
                            }
                        }
                        poses++;
                    }
                    Require(e==Expression.Neutral||peak>1,"Empty expression "+e);
                }
                a.PlayExpression(Expression.Joy,1,1,true);
                for(int i=0;i<80;i++)a.Step(1f/60);
                Require(a.CurrentPose.cornerL>.6f,"Hold lost");
                a.PlayExpression(Expression.Sadness,1);
                a.Step(0);
                Require(a.CurrentPose.cornerL>.6f,"Cut on transition");
                for(int i=0;i<32;i++)a.Step(1f/60);
                Require(a.CurrentPose.cornerL<-.5f,"Transition failed");
                a.SampleExpression(Expression.Joy,1);
                a.performance=FacePose.FromTracking(new Vector2(3,-2),new Vector2(1,2),
                    new Vector2(-1,1),new Vector2(2,-1),4,8,2);
                a.performanceWeight=1;a.Step(0);
                Require(a.CurrentPose.innerL>0&&a.CurrentPose.innerR<0&&a.CurrentPose.open>0,"Capture channels");
                a.performanceWeight=0;a.dialogue=1;
                a.PlayExpression(Expression.Joy,1,1,true);
                foreach(SpeechShape v in Enum.GetValues(typeof(SpeechShape))){
                    a.viseme=v;
                    for(int i=0;i<18;i++)a.Step(1f/60);
                    var angle=Quaternion.Angle(rig.Joint(6).localRotation,Quaternion.identity);
                    if(v==SpeechShape.MBP)Require(angle<.2f,"Lips did not close");
                    if(v==SpeechShape.AA)Require(angle>17,"Vowel did not open");
                }
                Debug.Log($"FACE PASS {sex} {poses} poses {bakes} baked meshes");
            }finally{
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(obj);
            }
        }

        [MenuItem("Tools/Sengine/Check human faces")]
        public static void Run(){
            var scene=EditorSceneManager.NewPreviewScene();
            try{
                CheckActor("Male",scene);CheckActor("Female",scene);
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
