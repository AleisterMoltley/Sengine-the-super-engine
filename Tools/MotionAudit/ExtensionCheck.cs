using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Axis75;
using Axis75.Animals;
using Axis75.Motion;
using Axis75.Gameplay;
using Sengine.Wildlife;
public static class ExtensionCheck {
 static StreamWriter csv;
 static void RunCase(string name,Transform[] joints,int count,System.Action<int> step,System.Func<float> contact=null){
    float error=0,peak=0;int bone=0,frame=0;
    var q=new Quaternion[joints.Length];
    for(int i=0;i<count;i++){
        step(i);
        if(contact!=null)error=Mathf.Max(error,contact());
        for(int j=0;j<joints.Length;j++){
            var t=joints[j];
            var v=t.localRotation;
            if(!float.IsFinite(t.position.sqrMagnitude+Quaternion.Dot(v,v)))throw new System.Exception(name+" non-finite "+i);
            if(i>0){
                float a=Quaternion.Angle(q[j],v);
                if(a>peak){peak=a;bone=j;frame=i;}
            }
            q[j]=v;
        }
    }
    csv.WriteLine($"{name},{joints.Length},{count},{peak:F4},{joints[bone].name},{frame},{1000*error:F4}");
    csv.Flush();
 }
 public static void Run(){
    if(string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("DUMP")))
        throw new System.Exception("Set DUMP to an absolute output prefix in a disposable batch project.");
    System.Globalization.CultureInfo.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    using var file=new StreamWriter(System.Environment.GetEnvironmentVariable("DUMP")+".csv");
    csv=file;csv.WriteLine("category,actor,take,phase,joints,samples,peak_step_deg,bone,frame,max_anchor_mm");
    int n=0;
    foreach(var path in Directory.GetFiles("Assets","*.anim",SearchOption.AllDirectories)){
        var a=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        int keys=0;
        foreach(var binding in AnimationUtility.GetCurveBindings(a)){
           var curve=AnimationUtility.GetEditorCurve(a,binding);
           foreach(var key in curve.keys)if(!float.IsFinite(key.time+key.value))throw new System.Exception(path);
           keys+=curve.length;
        }
        if(keys==0||a.length<=0)throw new System.Exception(path);
        n++;
    }
    Debug.Log("CLIP PASS "+n);
    foreach(var sex in new[]{"Male","Female"}){
        var o=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Axis75Impact/Prefabs/Axis_"+sex+"_Impact.prefab"));
        var rig=o.GetComponent<AxisRig>();
        var joint=Enumerable.Range(0,75).Select(rig.Joint).ToArray();
        foreach(var path in Directory.GetFiles("Assets/Axis75/Studio/Actions","*.asset")){
            var clip=AssetDatabase.LoadAssetAtPath<AxisMotion>(path);
            if(!clip)continue;
            rig.ResetPose();
            RunCase($"Stunt,{sex},{clip.name},Full",joint,clip.root.Length,i=>clip.Sample(rig,i/120f));
        }
        var face=o.GetComponent<FaceRig>();
        foreach(SpeechShape key in System.Enum.GetValues(typeof(SpeechShape))){
            face.viseme=key;face.autoblink=false;face.saccades=false;
            RunCase($"Face,{sex},{key},Gaze",joint,61,i=>{face.yaw=30*Mathf.Sin(i*.105f);face.pitch=19*Mathf.Cos(i*.105f);face.blinkLeft=face.blinkRight=Mathf.Max(0,1-Mathf.Abs(i-30)*.2f);face.Step(1f/60);});
        }
        var a=o.AddComponent<AxisActivity>();
        foreach(BodyZone zone in new[]{BodyZone.LeftShoulder,BodyZone.RightShoulder,BodyZone.LeftForearm,BodyZone.RightHand,BodyZone.LeftFoot,BodyZone.RightFoot,BodyZone.LeftShin,BodyZone.RightShin,BodyZone.Abdomen}){
            a.Clear();a.ApplyRestriction(zone,.55f);
            RunCase($"Restriction,{sex},{zone},GuardedWalk",joint,121,i=>a.Sample(AxisActivity.Move.GuardedWalk,i/120f));
        }
        Object.DestroyImmediate(a);rig.ResetPose();
        var w=o.AddComponent<WeaponMotion>();
        w.library=AssetDatabase.LoadAssetAtPath<WeaponSet>("Assets/Axis75Motion/Arsenal.asset");
        foreach(var e in w.library.entries){
            if(!w.Equip(e.id))throw new System.Exception(e.title);
            foreach(string k in new[]{"Hold","Aim","Fire","Reload","Walk","Run","Crouch"}){
                w.standingPose=k!="Walk"&&k!="Run"&&k!="Crouch";
                RunCase($"Prop,{sex},{e.id},{k}",joint,121,i=>{
                    float u=i/120f;
                    rig.ResetPose();
                    if(!w.standingPose)rig.Sample(u,u,k=="Run"?3.8f:1.4f,k=="Crouch"?1:0);
                    w.Sample(u,k=="Aim"?u:k=="Hold"||k=="Reload"?0:1,k=="Reload"?u:-1,k=="Fire"?u:10);
                },()=>w.MaxGripError);
            }
        }
        Object.DestroyImmediate(o);
    }
    foreach(var sp in new[]{Species.Dog,Species.Cat})foreach(var name in AnimalBreeds.Names(sp)){
        var a=AnimalRig.Create(AnimalBreeds.Get(name),null,true);
        var joints=Enumerable.Range(0,AnimalFrame.Count).Select(a.Joint).ToArray();
        foreach(AnimalGait m in System.Enum.GetValues(typeof(AnimalGait))){
            a.RestartGait();
            RunCase($"Pet,{sp},{name},{m}",joints,121,i=>a.Sample(m,i/120f));
        }
        Object.DestroyImmediate(a.gameObject);
    }
    foreach(var path in Directory.GetFiles("Assets/Wildlife/Models","*.prefab")){
        var src=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<WildActor>();
        foreach(WildActor.Behaviour b in System.Enum.GetValues(typeof(WildActor.Behaviour))){
            if(!src.CanPlay(b))continue;
            foreach(WildActor.Pace g in System.Enum.GetValues(typeof(WildActor.Pace))){
                if(b!=WildActor.Behaviour.Normal&&g!=WildActor.Pace.Walk)continue;
                var a=Object.Instantiate(src);a.automatic=false;a.move=true;a.gait=g;
                if(!a.BeginMotion(b,Vector3.zero,Quaternion.identity))throw new System.Exception(path);
                RunCase($"Wild,{src.name},{b},{g}",a.joints,361,i=>a.Tick(1f/60));
                Object.DestroyImmediate(a.gameObject);
            }
        }
    }
    Debug.Log("PASS extended motion audit");
 }
}
