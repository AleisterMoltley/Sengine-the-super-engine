using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Axis75;
using Axis75.Gameplay;
using System.IO;
using M=Axis75.Gameplay.AxisActivity.Move;
public static class Measure {
 public static void Run(){
    if(string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("DUMP")))
        throw new System.Exception("Set DUMP to an absolute output prefix in a disposable batch project.");
    System.Globalization.CultureInfo.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    var path=System.Environment.GetEnvironmentVariable("DUMP")+"/";
    Directory.CreateDirectory(path);
    using var file=new BinaryWriter(File.Create(path+"actions.bin"));
    using var csv=new StreamWriter(path+"contact.csv");
    csv.WriteLine("model,action,sample,side,anchor_mm,min_surface_mm,inside,touch,bend_deg");
    void V(Vector3 v){file.Write(v.x);file.Write(v.y);file.Write(v.z);}
    void Q(Quaternion v){file.Write(v.x);file.Write(v.y);file.Write(v.z);file.Write(v.w);}
    foreach(string sex in new[]{"Male","Female"}){
        var o=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Axis75Impact/Prefabs/Axis_"+sex+"_Impact.prefab"));
        o.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        var rig=o.GetComponent<AxisRig>();
        var a=o.AddComponent<AxisActivity>();
        var skin=System.Array.Find(o.GetComponentsInChildren<SkinnedMeshRenderer>(),x=>x.name=="Body");
        var mesh=new Mesh();var vertices=new System.Collections.Generic.List<Vector3>();
        for(int n=1;n<=24;n++){
            a.Clear();rig.ResetPose();
            if(n==16)a.right.ankle=.55f;
            for(int i=0;i<=240;i++){
                float u=i/240f;
                if(n<=16)a.Sample((M)n,u);
                else rig.Sample(u,u,n==18?AxisRig.WalkSpeed:n==19?AxisRig.RunSpeed:n==21?1:0,n==20||n==21?1:0,n==22?u:-1,n==23?1:0,n==24?1:0,true);
                for(int j=0;j<75;j++){var bone=rig.Joint(j);V(bone.position);Q(bone.rotation);Q(bone.localRotation);}
                V(a.LeftGrip.position);Q(a.LeftGrip.rotation);V(a.RightGrip.position);Q(a.RightGrip.rotation);
                file.Write(a.GripRadius);file.Write(a.MaxReachError);file.Write(a.Blocked?1f:0f);
                if(n>16||i%4!=0)continue;
                skin.BakeMesh(mesh);mesh.GetVertices(vertices);
                var world=skin.transform.localToWorldMatrix*Matrix4x4.Scale(Vector3.one/skin.transform.lossyScale.x);
                float y=100;
                foreach(var v in vertices)y=Mathf.Min(y,world.MultiplyPoint3x4(v).y);
                csv.WriteLine($"{sex},{(M)n},{i},floor,0,{1000*y:F4},0,0,0");
                if(n>5)continue;
                for(int s=n==2?1:0;s<2;s++){
                    var g=s==0?a.LeftGrip:a.RightGrip;
                    var m=Matrix4x4.TRS(g.position,g.rotation,Vector3.one).inverse*world;
                    int inside=0,touch=0;float low=10;
                    foreach(var v in vertices){
                        var p=m.MultiplyPoint3x4(v);if(Mathf.Abs(p.z)>.051f)continue;
                        float gap=Mathf.Sqrt(p.x*p.x+p.y*p.y)-a.GripRadius;
                        if(gap<-.002f)inside++;if(Mathf.Abs(gap)<.003f)touch++;
                        low=Mathf.Min(low,gap);
                    }
                    var w=rig.Joint(s==0?14:48);
                    float bend=Vector3.Angle((s==1?1:-1)*w.right,w.position-rig.Joint(s==1?46:12).position);
                    csv.WriteLine($"{sex},{(M)n},{i},{s},{a.GripError*1000:F5},{low*1000:F4},{inside},{touch},{bend:F3}");
                }
            }
        }
        Object.DestroyImmediate(mesh);Object.DestroyImmediate(o);
    }
    Debug.Log("PASS sampling");
 }
}
