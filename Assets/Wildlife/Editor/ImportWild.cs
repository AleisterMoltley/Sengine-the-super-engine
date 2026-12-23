using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
namespace Sengine.Wildlife {
 public static partial class ImportWild {
    const string root="Assets/Wildlife/Models/";
    public static void Build(){
        Directory.CreateDirectory(root);
        AssetDatabase.Refresh();
        var mat=AssetDatabase.LoadAssetAtPath<Material>(root+"Studio.mat");
        if(!mat){mat=new Material(Shader.Find("Sengine/Wildlife Studio"));AssetDatabase.CreateAsset(mat,root+"Studio.mat");}
        foreach(var file in Directory.GetFiles("../data","*.bin")){
            var name=Path.GetFileNameWithoutExtension(file);
            using var r=new BinaryReader(File.OpenRead(file));
            var go=new GameObject(name);
            var actor=go.AddComponent<WildActor>();actor.species=r.ReadInt32();
            var bones=actor.joints=new Transform[r.ReadInt32()];int count=r.ReadInt32();
            Vector3 Vec()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            for(int i=0;i<bones.Length;i++){
                var b=bones[i]=new GameObject(r.ReadString()).transform;
                int parent=r.ReadInt32();b.SetParent(parent<0?go.transform:bones[parent]);b.position=Vec();
            }
            var verts=new Vector3[count];var colors=new Color[count];var weights=new BoneWeight[count];
            for(int i=0;i<count;i++){
                verts[i]=Vec();var c=Vec();colors[i]=new Color(c.x,c.y,c.z);
                weights[i]=new BoneWeight{boneIndex0=(int)r.ReadSingle(),boneIndex1=(int)r.ReadSingle(),boneIndex2=(int)r.ReadSingle(),boneIndex3=(int)r.ReadSingle(),
                weight0=r.ReadSingle(),weight1=r.ReadSingle(),weight2=r.ReadSingle(),weight3=r.ReadSingle()};
            }
            var faces=new int[r.ReadInt32()];for(int i=0;i<faces.Length;i++)faces[i]=r.ReadInt32();
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(root+name+".asset");
            if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,root+name+".asset");}
            mesh.ClearBlendShapes();mesh.Clear();mesh.name=name;mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices=verts;mesh.colors32=colors.Select(c=>(Color32)c).ToArray();mesh.triangles=faces;
            mesh.SetUVs(1,verts.Select(p=>new Vector4(p.x,p.y,p.z,actor.species)).ToList());
            mesh.bindposes=bones.Select(b=>b.worldToLocalMatrix).ToArray();mesh.boneWeights=weights;
            int layers=r.ReadInt32();
            if(layers>0){
                var delta=new Vector3[count];var bend=new Vector3[count];
                for(int l=0;l<layers;l++){
                    int start=r.ReadInt32(),num=r.ReadInt32();
                    for(int i=start;i<start+3*num;i+=3){
                        var d=(verts[i]+verts[i+1])*.5f-verts[i+2];
                        delta[i+2]=d*.92f;bend[i+2]=new Vector3(.28f,.08f,-.21f)*d.magnitude;
                    }
                }
                mesh.AddBlendShapeFrame("Short coat",100,delta,null,null);
                mesh.AddBlendShapeFrame("Wind",100,bend,null,null);
            }
            int shapes=r.ReadInt32();
            for(int j=0;j<shapes;j++){
                string key=r.ReadString();int step=r.ReadInt32(),num=r.ReadInt32();
                var indices=new int[num];var delta=new Vector3[count];
                for(int l=0;l<num;l++)indices[l]=r.ReadInt32();
                for(int l=0;l<num;l++)delta[indices[l]]=Vec();
                mesh.AddBlendShapeFrame(key,100f*step/3f,delta,null,null);
            }
            mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            var skin=actor.skin=go.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=mesh;skin.bones=bones;skin.sharedMaterial=mat;skin.quality=SkinQuality.Bone4;skin.updateWhenOffscreen=true;
            actor.size=mesh.bounds.size.y;
            PrefabUtility.SaveAsPrefabAsset(go,root+name+".prefab");
            Object.DestroyImmediate(go);
        }
        AssetDatabase.SaveAssets();Capture();
    }
    public static void Capture(){
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var c=new GameObject("Camera").AddComponent<Camera>();c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=new Color(.18f,.222f,.258f);c.orthographic=true;c.nearClipPlane=.001f;
        var rt=new RenderTexture(720,460,24);c.targetTexture=rt;
        var pic=new Texture2D(720,460,TextureFormat.RGB24,false);
        Directory.CreateDirectory("../images");
        foreach(var f in Directory.GetFiles(root,"*.prefab")){
            var go=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(f));
            var a=go.GetComponent<WildActor>();var bounds=a.skin.sharedMesh.bounds;
            foreach(int angle in new[]{18,78,0}){
                c.transform.position=bounds.center+Quaternion.Euler(0,angle,0)*new Vector3(-3,.57f,0)*bounds.size.magnitude;c.transform.LookAt(bounds.center);
                var b=new Bounds();foreach(var pt in a.skin.sharedMesh.vertices)b.Encapsulate(c.transform.InverseTransformVector(pt-bounds.center));
                c.orthographicSize=Mathf.Max(b.size.y*.61f,b.size.x*.37f);
                c.Render();RenderTexture.active=rt;pic.ReadPixels(new Rect(0,0,720,460),0,0);pic.Apply();
                File.WriteAllBytes($"../images/{angle}-{a.species:D2}.png",pic.EncodeToPNG());RenderTexture.active=null;
            }
            Object.DestroyImmediate(go);
        }
        Debug.Log("WILD BUILD PASS");
    }
 }
}
