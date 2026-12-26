using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Axis75;
using System.IO;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;
using System.Collections.Generic;
namespace Sengine.Editor
{
    public static class ShoulderChecks
    {
        // Rasterize the posed body at 2 mm in rig space. Compare each hair
        // vertex in the upper torso band to the depth interval at the nearest
        // pixel. This conservative envelope also bridges overlapping surfaces.
        const int W=320,H=210;
        static readonly float[] rear=new float[W*H],front=new float[W*H];
        static Mesh scratch;
        static readonly List<Vector3> v=new();
        static void Read(SkinnedMeshRenderer sk, Transform root){
            sk.BakeMesh(scratch);scratch.GetVertices(v);
            var mat=root.worldToLocalMatrix*sk.transform.localToWorldMatrix*Matrix4x4.Scale(Vector3.one/sk.transform.lossyScale.x);
            for(int k=0;k<v.Count;k++){
                var p=mat.MultiplyPoint3x4(v[k]);
                v[k]=new Vector3(p.x*500+160,(p.y-1.14f)*500,p.z*1000);
            }
        }
        static void Body(SkinnedMeshRenderer sk,Transform root){
            Read(sk,root);
            Array.Fill(rear,1000);Array.Fill(front,-1000);
            var tri=scratch.triangles;
            for(int i=0;i<tri.Length;i+=3){
                var a=v[tri[i]]; var b=v[tri[i+1]];var c=v[tri[i+2]];
                int y0=Max(0,CeilToInt(Min(a.y,Min(b.y,c.y)))),y1=Min(H-1,FloorToInt(Max(a.y,Max(b.y,c.y))));
                if(y0>y1)continue;
                int x0=Max(0,CeilToInt(Min(a.x,Min(b.x,c.x)))),x1=Min(W-1,FloorToInt(Max(a.x,Max(b.x,c.x))));
                b-=a;c-=a;float det=b.x*c.y-c.x*b.y;
                if(Abs(det)<1e-8f)continue;
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                    float s=((x-a.x)*c.y-(y-a.y)*c.x)/det,t=(b.x*(y-a.y)-b.y*(x-a.x))/det;
                    if(s<0||t<0||s+t>1)continue;
                    int k=x+y*W;float z=a.z+b.z*s+c.z*t;
                    rear[k]=Min(z,rear[k]);front[k]=Max(z,front[k]);
                }
            }
        }
        [MenuItem("Tools/Sengine/Check hair at shoulders")]
        public static void Run(){
            var scene=EditorSceneManager.NewPreviewScene();
            try{Check(scene);}
            finally{
                if(scratch)Object.DestroyImmediate(scratch);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
        static void Check(UnityEngine.SceneManagement.Scene scene){
            scratch=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            int penetrations=0,frames=0,samples=0;
            var path=Environment.GetEnvironmentVariable("SENGINE_SHOULDER_CSV");
            using var file=string.IsNullOrEmpty(path)?null:new StreamWriter(path);
            file?.WriteLine("model,style,frame,samples,inside,depth_mm,x_mm,y_mm,z_mm,stretch_mm");
            foreach(var sex in new[]{"Male","Female"}){
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Axis75Impact/Prefabs/Axis_"+sex+"_Impact.prefab");
                var o=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
                o.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                var rig=o.GetComponent<AxisRig>();rig.ResetPose();
                var body=o.GetComponent<BodyProfile>();var g=o.GetComponent<Groom>();g.automaticLOD=false;
                var head=rig.Joint(5);var pose=head.localRotation;
                foreach(int id in new[]{15,16,22,23,24,25,26,27,28,29,30,31,33,34,35,38,39}){
                    head.localRotation=pose;g.SetStyle((HairStyle)(id+4));g.simulate=true;
                    for(int j=0;j<90;j++){
                        float a=j*PI/45;
                        head.localRotation=pose*Quaternion.Euler(18*Sin(a*2),52*Sin(a),11*Sin(a*3));
                        g.wind=new Vector3(3*Cos(a),0,1.8f*Sin(a));
                        rig.Joint(10).localRotation=Quaternion.Euler(0,0,66+24*Sin(a));
                        rig.Joint(44).localRotation=Quaternion.Euler(0,0,-66+24*Sin(a));
                        body.Apply();g.Step(1f/60);
                        Body(body.Skin,o.transform);
                        Read(g.Renderer,o.transform);
                        int hits=0,probes=0;float max=0;Vector3 worst=Vector3.zero;
                        foreach(var p in v){
                            int x=RoundToInt(p.x),y=RoundToInt(p.y);
                            if(x<0||x>=W||y<0||y>=H)continue;
                            int k=x+y*W;probes++;
                            float d=Min(p.z-rear[k],front[k]-p.z);
                            if(d>.5f)hits++;
                            if(d>max){max=d;worst=p;}
                        }
                        frames++;
                        samples+=probes;
                        if(hits>0)penetrations++;
                        file?.WriteLine(FormattableString.Invariant($"{sex},{id},{j},{probes},{hits},{max:F3},{worst.x*2-320:F1},{worst.y*2+1140:F1},{worst.z:F1},{g.MaxStretch*1000:F6}"));
                    }
                    file?.Flush();
                }
                Object.DestroyImmediate(o);
            }
            if(frames!=3060||samples==0||penetrations>0)
                throw new InvalidOperationException($"Hair contact failed in {penetrations} of {frames} frames ({samples} vertices)");
            Debug.Log($"SHOULDER PASS {frames} frames {samples} vertices");
        }
    }
}
