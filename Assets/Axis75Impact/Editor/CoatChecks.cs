using System.Collections.Generic;
using UnityEngine;
using UnityEditor.SceneManagement;
using Axis75;
using Axis75.Animals;
using Axis75.Gameplay;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Sengine.Editor {
    public static class CoatChecks {
        public static void Run(){
            if(!Application.isBatchMode)throw new System.InvalidOperationException("Run in batch mode.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var prior=Physics.simulationMode;
            Physics.simulationMode=SimulationMode.Script;
            try{
                foreach(var name in new[]{"Perserkatze","Maine Coon","Samojede","Giant dog"})
                    for(int level=0;level<2;level++)Test(name,level);
                foreach(var species in new[]{"Dog","Cat"})CheckVariants(species);
                Debug.Log("COAT PASS");
            }finally{Physics.simulationMode=prior;}
        }
        static void CheckVariants(string species){
            string id="Axis_"+species;
            var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Axis75/Studio/{id}/{id}.prefab");
            var obj=Object.Instantiate(prefab);var rig=obj.GetComponent<AnimalRig>();
            var coat=obj.GetComponent<Groom>();coat.automaticLOD=false;rig.terrainIK=true;rig.meshContacts=true;
            var ground=TerrainCourse.Create(3,null,null);
            obj.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            Physics.SyncTransforms();
            int visible=0;
            for(int i=0;i<=coat.VariantCount;i++){
                if(i>0&&!coat.UseVariant(i-1))throw new System.InvalidOperationException("Variant "+i);
                coat.SetDetail(1);rig.Sample(AnimalGait.Idle,0,1f/60);rig.FinishPose();
                if(!coat.Renderer.enabled)continue;
                visible++;
                if(!coat.Renderer.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord2))
                    throw new System.InvalidOperationException("Missing root bindings on "+species);
            }
            if(visible<2)throw new System.InvalidOperationException("Missing prefab coats");
            Object.DestroyImmediate(obj);Object.DestroyImmediate(ground);
        }
        static void Test(string name,int level){
            var r=AnimalRig.Create(AnimalStairProfiles.Get(name));
            var face=r.GetComponent<FaceRig>();var coat=r.GetComponent<Groom>();var layer=coat.Renderer;
            coat.automaticLOD=false;coat.density=1.5f;coat.volume=1;coat.SetLength(14);coat.SetDetail(level);
            var rest=layer.sharedMesh;var source=rest.vertices;
            var raw=new GameObject("Reference").AddComponent<SkinnedMeshRenderer>();
            raw.transform.SetParent(r.transform,false);raw.bones=layer.bones;raw.rootBone=layer.rootBone;
            raw.quality=SkinQuality.Bone4;raw.sharedMesh=rest;raw.enabled=false;
            var uv=new List<Vector4>();rest.GetUVs(1,uv);
            int stride=uv.Count==0?(level==0?6:4):(int)uv[0].w;
            var grip=TerrainCourse.Traction();int track=4;
            var ground=TerrainCourse.Create(track,null,grip);
            Physics.SyncTransforms();var lab=new AnimalFallTrial(r,track);
            const float dt=1f/60;
            var mesh=new Mesh();var a=new List<Vector3>(rest.vertexCount);var b=new List<Vector3>(rest.vertexCount);
            int samples=0;float low=10,stretch=0,above=0;long links=0,touched=0;
            Vector3 Center(List<Vector3> arr,int k)=>.5f*(arr[k]+arr[k+1]);
            for(int i=0;i<720;i++){
                if(r.Falling){Physics.Simulate(dt*.5f);Physics.Simulate(dt*.5f);}
                lab.Tick(dt);face.Step(dt);coat.Step(dt);
                if(i%8!=0&&lab.Stage!=3)continue;
                r.FinishPose();samples++;
                for(int n=0;n<4;n++)raw.SetBlendShapeWeight(n,layer.GetBlendShapeWeight(n));
                raw.BakeMesh(mesh,true);mesh.GetVertices(a);
                layer.BakeMesh(mesh,true);mesh.GetVertices(b);
                var m=layer.localToWorldMatrix;
                for(int k=0;k<b.Count;k++){
                    var p=m.MultiplyPoint3x4(b[k]);
                    low=Min(low,p.y-TerrainCourse.Height(track,p.x,p.z));
                    if(k%2==1||k%stride==0)continue;
                    float before=(Center(a,k)-Center(a,k-2)).magnitude;
                    float after=(Center(b,k)-Center(b,k-2)).magnitude;
                    float excess=after-before;stretch=Max(stretch,excess);links++;
                    if(excess>.001f)above++;
                    if(Abs(excess)>.0001f)touched++;
                }
                if(lab.Stage==3)break;
            }
            Debug.Log($"COAT {name} lod={level} locks={rest.vertexCount/stride} samples={samples} links={links} changed={touched} over1mm={above} excess={stretch:F6} min={low:F6}");
            if(!float.IsFinite(stretch+low)||stretch>.001f||low<-.0002f||lab.Stage!=3||touched==0)
                throw new System.InvalidOperationException("Coat deformation failed on "+name);
            var afterTest=rest.vertices;
            for(int i=0;i<source.Length;i++)if(source[i]!=afterTest[i])
                throw new System.InvalidOperationException("Source coat was modified.");
            coat.SetDetail(1-level);r.FinishPose();coat.SetDetail(2);r.FinishPose();coat.SetDetail(level);
            r.ResetTerrain();coat.SetDetail(level);
            if(layer.sharedMesh!=rest)throw new System.InvalidOperationException("Coat LOD release failed.");
            Object.DestroyImmediate(mesh);Object.DestroyImmediate(r.gameObject);Object.DestroyImmediate(ground);Object.DestroyImmediate(grip);
        }
    }
}
