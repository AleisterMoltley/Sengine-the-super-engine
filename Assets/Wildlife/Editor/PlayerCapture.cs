using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using Object=UnityEngine.Object;
namespace Sengine.Wildlife {
 public static partial class ImportWild {
    public static void Reel(){
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var c=new GameObject("Camera").AddComponent<Camera>();c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=new Color(.18f,.222f,.258f);c.orthographic=true;c.nearClipPlane=.001f;
        var rt=new RenderTexture(768,480,24);c.targetTexture=rt;
        var pic=new Texture2D(768,480,TextureFormat.RGB24,false);
        Directory.CreateDirectory("../motion");
        int frame=0;
        foreach(var asset in All()){
            var a=Object.Instantiate(asset);
            a.automatic=false;a.free=a.species==6||a.species==7;
            var floor=new Material(AssetDatabase.LoadAssetAtPath<Material>(root+"Ground.mat"));var ground=a.InTransit?null:WildlifeStage.Terrain(0,a.size,floor);
            var b=a.skin.sharedMesh.bounds;
            var baked=new Mesh();var preview=new GameObject("Baked frame");
            preview.AddComponent<MeshFilter>().sharedMesh=baked;
            preview.AddComponent<MeshRenderer>().sharedMaterial=a.skin.sharedMaterial;
            a.skin.enabled=false;
            c.orthographicSize=Mathf.Max(b.size.y*.68f,b.size.z*.404f,b.size.x*.37f);
            for(int j=0;j<72;j++){
                a.gait=WildActor.Pace.Walk;a.Tick(1/24f);a.ShadeGround(floor);
                var focus=b.center;
                if(a.Flying)focus=new Vector3(0,a.size*.52f,0);
                c.transform.position=focus+Quaternion.Euler(0,7+j*.49f,0)*new Vector3(-3,.66f,0)*b.size.magnitude;c.transform.LookAt(focus);
                a.skin.BakeMesh(baked);baked.RecalculateBounds();c.Render();RenderTexture.active=rt;pic.ReadPixels(new Rect(0,0,768,480),0,0);pic.Apply();
                File.WriteAllBytes($"../motion/{frame++:D4}.jpg",pic.EncodeToJPG(94));RenderTexture.active=null;
            }
            Object.DestroyImmediate(preview);Object.DestroyImmediate(baked);Object.DestroyImmediate(a.gameObject);if(ground)Object.DestroyImmediate(ground);Object.DestroyImmediate(floor);
        }
        Debug.Log("REEL PASS "+frame);
    }
 }
}
