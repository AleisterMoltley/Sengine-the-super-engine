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
        const int W=320,H=235;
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
            try{Check(scene,false);}
            finally{
                if(scratch)Object.DestroyImmediate(scratch);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
        [MenuItem("Tools/Sengine/Check hair against clothing")]
        public static void CheckOutfits(){
            var scene=EditorSceneManager.NewPreviewScene();
            try{Check(scene,true);}
            finally{
                if(scratch)Object.DestroyImmediate(scratch);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
        static void Check(UnityEngine.SceneManagement.Scene scene,bool dressed){
            scratch=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            int penetrations=0,frames=0,samples=0;
            var path=Environment.GetEnvironmentVariable(dressed?"SENGINE_CLOTHING_CSV":"SENGINE_SHOULDER_CSV");
            using var file=string.IsNullOrEmpty(path)?null:new StreamWriter(path);
            file?.WriteLine((dressed?"model,outfit":"model")+",style,frame,samples,inside,depth_mm,x_mm,y_mm,z_mm,stretch_mm");
            var styles=dressed?new[]{16,26,28,29,30,31,33,35,38,39}:
                new[]{15,16,22,23,24,25,26,27,28,29,30,31,33,34,35,38,39};
            for(int kind=0;kind<(dressed?2:1);kind++)
            foreach(var sex in new[]{"Male","Female"}){
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Axis75Impact/Prefabs/Axis_"+sex+"_Impact.prefab");
                var o=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
                o.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                var rig=o.GetComponent<AxisRig>();rig.ResetPose();
                var body=o.GetComponent<BodyProfile>();var g=o.GetComponent<Groom>();g.automaticLOD=false;
                var head=rig.Joint(5);var pose=head.localRotation;
                var binding=dressed?Fit(body,kind):null;
                var model=dressed?sex+","+kind:sex;
                foreach(int id in styles){
                    head.localRotation=pose;g.SetStyle((HairStyle)(id+4));g.simulate=true;
                    for(int j=0;j<90;j++){
                        float a=j*PI/45;
                        head.localRotation=pose*Quaternion.Euler(18*Sin(a*2),52*Sin(a),11*Sin(a*3));
                        g.wind=new Vector3(3*Cos(a),0,1.8f*Sin(a));
                        rig.Joint(10).localRotation=Quaternion.Euler(0,0,66+24*Sin(a));
                        rig.Joint(44).localRotation=Quaternion.Euler(0,0,-66+24*Sin(a));
                        body.Apply();if(binding)binding.Sync();g.Step(1f/60);
                        Body(binding?binding.outfit:body.Skin,o.transform);
                        Read(g.Renderer,o.transform);
                        int hits=0,probes=0;float max=0;Vector3 worst=Vector3.zero;
                        foreach(var p in v){
                            int x=RoundToInt(p.x),y=RoundToInt(p.y);
                            if(x<0||x>=W||y<0||y>=(dressed?H:210))continue;
                            int k=x+y*W;probes++;
                            float d=Min(p.z-rear[k],front[k]-p.z);
                            if(d>.5f)hits++;
                            if(d>max){max=d;worst=p;}
                        }
                        frames++;
                        samples+=probes;
                        if(hits>0)penetrations++;
                        file?.WriteLine(FormattableString.Invariant($"{model},{id},{j},{probes},{hits},{max:F3},{worst.x*2-320:F1},{worst.y*2+1140:F1},{worst.z:F1},{g.MaxStretch*1000:F6}"));
                    }
                    file?.Flush();
                }
                if(binding)Object.DestroyImmediate(binding.outfit.sharedMesh);
                Object.DestroyImmediate(o);
            }
            if(frames!=(dressed?3600:3060)||samples==0||penetrations>0)
                throw new InvalidOperationException($"Hair contact failed in {penetrations} of {frames} frames ({samples} vertices)");
            Debug.Log((dressed?"CLOTHING":"SHOULDER")+$" PASS {frames} frames {samples} vertices");
        }

        // Two independent skinned fixtures, made only in the preview scene.
        static OutfitBinding Fit(BodyProfile body,int kind){
            var skin=body.Skin;
            var go=new GameObject(kind==0?"Knit":"Quilted collar");
            go.transform.SetParent(skin.transform,false);
            var garment=go.AddComponent<SkinnedMeshRenderer>();
            var m=UnityEngine.Object.Instantiate(skin.sharedMesh);
            var v=m.vertices;var normal=m.normals;var uv=new Vector2[v.Length];
            var tri=m.triangles;var faces=new List<int>();
            for(int i=0;i<tri.Length;i+=3){
                var p=(v[tri[i]]+v[tri[i+1]]+v[tri[i+2]])/3;
                if(p.y<.89f||p.y>(kind==0?1.537f:1.570f)||Abs(p.x)>.50f)continue;
                faces.Add(tri[i]);faces.Add(tri[i+1]);faces.Add(tri[i+2]);
            }
            for(int i=0;i<v.Length;i++){
                var p=v[i];
                float collar=SmoothStep(0,1,InverseLerp(1.43f,1.52f,p.y));
                float loft=kind==0?.015f:.046f+.017f*collar+.003f*Cos(102*p.y);
                v[i]+=normal[i]*loft;
                // Roll the upper rim back into the neck. The final cropped
                // edge is buried behind the outer surface of the wearer.
                float cuff=kind==0?1.505f:1.533f;
                float top=kind==0?1.519f:1.545f;
                float rise=SmoothStep(0,1,InverseLerp(cuff-.029f,cuff,p.y));
                float bend=SmoothStep(0,1,InverseLerp(cuff,cuff+.029f,p.y));
                float radius=Lerp(kind==0?.081f:.108f,.041f,bend);
                var radial=new Vector3(p.x,0,p.z+.013f).normalized;
                var rim=radial*radius+new Vector3(0,top+.011f*Sin(PI*bend)-.010f*bend,-.013f);
                v[i]=Vector3.Lerp(v[i],rim,rise);
                uv[i]=new Vector2(p.x*3,p.y);
            }
            m.vertices=v;m.uv=uv;m.subMeshCount=1;m.SetTriangles(faces,0);m.RecalculateNormals();
            garment.sharedMesh=m;garment.bones=skin.bones;garment.rootBone=skin.rootBone;
            garment.updateWhenOffscreen=true;
            var fit=go.AddComponent<OutfitBinding>();fit.wearer=body;fit.outfit=garment;
            if(!fit.Bind())throw new System.Exception("Garment binding failed");
            return fit;
        }
    }
}
