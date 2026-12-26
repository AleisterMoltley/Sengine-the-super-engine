using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Axis75;
using Axis75.Motion;

public static class FloorSample {
 public static void Run(){
    if(string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("DUMP")))
        throw new System.Exception("Set DUMP to an absolute output prefix in a disposable batch project.");
    System.Globalization.CultureInfo.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    using var csv=new StreamWriter(System.Environment.GetEnvironmentVariable("DUMP")+".csv");
    csv.WriteLine("clip,version,model,frame,min_mm,below2mm");
    foreach(var sex in new[]{"Male","Female"}){
        var o=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Axis75Impact/Prefabs/Axis_"+sex+"_Impact.prefab"));
        o.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        var rig=o.GetComponent<AxisRig>();
        var skin=System.Array.Find(o.GetComponentsInChildren<SkinnedMeshRenderer>(),x=>x.name=="Body");
        var mesh=new Mesh();var vertices=new System.Collections.Generic.List<Vector3>();
        foreach(var name in new[]{"Trip","Impact","Hurdle"})foreach(string v in new[]{"1.14","1.15"}){
            string path=(v=="1.14"&&name!="Hurdle"?"Assets/Prior/":"Assets/Axis75/Studio/Actions/")+name+".asset";
            var clip=AssetDatabase.LoadAssetAtPath<AxisMotion>(path);
            if(!clip)throw new System.Exception(path);
            rig.ResetPose();
            for(int i=0;i<clip.root.Length;i++){
                clip.Sample(rig,i/120f);
                skin.BakeMesh(mesh);mesh.GetVertices(vertices);
                var world=skin.transform.localToWorldMatrix*Matrix4x4.Scale(Vector3.one/skin.transform.lossyScale.x);
                float y=100;int low=0;
                foreach(var vert in vertices){
                   float d=world.MultiplyPoint3x4(vert).y;y=Mathf.Min(y,d);
                   if(d<-.002f)low++;
                }
                csv.WriteLine($"{name},{v},{sex},{i},{1000*y:F4},{low}");
            }
        }
        Object.DestroyImmediate(mesh);Object.DestroyImmediate(o);
    }
 }
}
