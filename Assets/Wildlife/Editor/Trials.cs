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
    static void TestTrunk(){
        var prefab=All().Single(x=>x.species==2);
        foreach(var mode in new[]{WildActor.Behaviour.Ascend,WildActor.Behaviour.Descend}){
            var actor=Object.Instantiate(prefab);
            try {
                actor.automatic=false;actor.move=true;
                var centre=new Vector3(3,.5f,-1);
                var heading=Quaternion.Euler(0,37,0);
                if(!actor.BeginMotion(mode,centre,heading))throw new System.Exception("Trunk start");
                var previous=new Quaternion[actor.joints.Length];
                var paws=new[]{"PalmL","SoleL","PalmR","SoleR"}.Select(actor.Joint).ToArray();
                var last=new Vector3[4];
                for(int i=0;i<361;i++){
                    actor.Tick(1/60f);
                    for(int j=0;j<actor.joints.Length;j++){
                        var q=actor.joints[j].localRotation;
                        if(i>0&&Quaternion.Angle(previous[j],q)>21)
                            throw new System.Exception($"Trunk joint jump {mode} {i} {actor.joints[j].name}");
                        previous[j]=q;
                    }
                    int supports=0;
                    for(int j=0;j<4;j++){
                        var p=paws[j].position;
                        if(i>0&&(p-last[j]).magnitude<.00015f)supports++;
                        last[j]=p;
                    }
                    if(i>0&&supports==0)throw new System.Exception($"Trunk grip lost {mode} {i}");
                }
            }finally{Object.DestroyImmediate(actor.gameObject);}
        }
        Debug.Log("TRUNK PASS 722 poses");
    }
    public static void Test(){
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        TestTrunk();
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
