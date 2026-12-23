using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
using Object=UnityEngine.Object;
namespace Sengine.Wildlife {
 public static partial class ImportWild {
    static WildActor[] All()=>Directory.GetFiles(root,"*.prefab").Select(f=>AssetDatabase.LoadAssetAtPath<GameObject>(f).GetComponent<WildActor>()).OrderBy(a=>a.species).ToArray();
    public static void Scene(){
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var lab=new GameObject("Sengine Wildlife").AddComponent<WildlifeStage>();
        lab.animals=All();lab.view=new GameObject("Camera").AddComponent<Camera>();
        lab.view.backgroundColor=new Color(.14f,.19f,.24f);lab.view.clearFlags=CameraClearFlags.SolidColor;
        lab.view.fieldOfView=35;
        string path=root+"Ground.mat";
        var ground=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!ground){ground=new Material(Shader.Find("Sengine/Wildlife Studio"));ground.SetColor("_Tint",new Color(.285f,.345f,.397f));AssetDatabase.CreateAsset(ground,path);}
        ground.shader=Shader.Find("Sengine/Wildlife Ground");EditorUtility.SetDirty(ground);AssetDatabase.SaveAssets();lab.floor=ground;
        EditorSceneManager.SaveScene(scene,"Assets/Wildlife/Wildlife.unity");
        Test();
    }
    public static void Test(){
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var prior=Physics.simulationMode;Physics.simulationMode=SimulationMode.Script;
        int n=0,fail=0;
        var mesh=new Mesh();
        try{
            foreach(var asset in All()){
                for(int track=0;track<(asset.Aquatic?1:10);track++){
                    var a=Object.Instantiate(asset);
                    a.automatic=false;a.move=true;
                    GameObject terrain=a.Aquatic?null:WildlifeStage.Terrain(track,a.size,null);
                    bool recovered=false,hit=false,jumped=false;
                    a.Recovered+=()=>recovered=true;
                    for(int i=0;i<720&&!recovered;i++){
                        if(!hit&&i>(track==6||track==7?240:58)&&!a.Jumping){
                            hit=true;a.move=false;
                            a.Collapse(new Vector3(.49f,.12f,.33f)*a.size,new Vector3(1,.15f,4.6f));
                        }
                        Physics.Simulate(1f/120);Physics.Simulate(1f/120);a.Tick(1f/60);
                        jumped|=a.Jumping;
                        if(i==40||i==130||recovered){
                            a.skin.BakeMesh(mesh);
                            if(!float.IsFinite(mesh.bounds.size.sqrMagnitude+a.joints[0].position.sqrMagnitude))throw new System.Exception("Invalid geometry "+asset.name);
                        }
                    }
                    n++;if(!recovered||(track==6||track==7)&&!jumped)fail++;
                    Debug.Log($"TRIAL {asset.name} {track} recovered={recovered} jump={jumped} posture={a.posture}");
                    Object.DestroyImmediate(a.gameObject);if(terrain)Object.DestroyImmediate(terrain);
                }
            }
        }finally{Physics.simulationMode=prior;Object.DestroyImmediate(mesh);}
        Debug.Log($"RESULT {n} incomplete={fail}");
        if(fail>0||n!=84)throw new System.Exception("Review failed trials");
    }
 }
}
