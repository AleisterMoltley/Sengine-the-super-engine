using UnityEngine;
using UnityEditor;
using Axis75.Gameplay;
using System;
using M=Axis75.Gameplay.AxisActivity.Move;

namespace Sengine.Editor {
 public static class ActivityChecks {
    [MenuItem("Tools/Sengine/Check human activities")]
    public static void Run(){
        foreach(string sex in new[]{"Male","Female"}){
            var obj=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Axis75Impact/Prefabs/Axis_"+sex+"_Impact.prefab"));
            try {
                var a=obj.AddComponent<AxisActivity>();
                var rig=obj.GetComponent<Axis75.AxisRig>();
                foreach(M m in Enum.GetValues(typeof(M))){
                    if(m==M.Off)continue;
                    var last=new Quaternion[75];float peak=0;int bone=0;int frame=0,joint=0;float error=0,feet=0,arms=0;
                    for(int i=0;i<=120;i++){
                        a.Sample(m,i/120f);
                        if(a.MaxReachError>error){error=a.MaxReachError;frame=i;joint=a.WorstJoint;}
                        for(int j=0;j<75;j++){
                            var b=rig.Joint(j);
                            if(i>0&&Quaternion.Angle(last[j],b.localRotation)>peak){peak=Quaternion.Angle(last[j],b.localRotation);bone=j;}
                            last[j]=b.localRotation;
                            if(!float.IsFinite(b.position.sqrMagnitude+Quaternion.Dot(b.rotation,b.rotation)))throw new Exception(m.ToString());
                        }
                        foreach(int j in new[]{10,44,34,68}){
                            var u=rig.Joint(j).position;var v=rig.Joint(j+2).position;var w=rig.Joint(j+4).position;
                            float angle=Vector3.Angle(v-u,w-v);
                            if(j==10||j==44)arms=Mathf.Max(arms,angle);else feet=Mathf.Max(feet,angle);
                        }
                    }
                    Debug.Log($"MOVE {sex} {m} error={error:F3} joint={joint} frame={frame} peak={peak:F1} bone={bone} elbow={arms:F1} knee={feet:F1}");
                    if(error>.001f||peak>22)throw new Exception("Target or angular discontinuity "+m);
                    if(arms>153||feet>151)throw new Exception("Flexion "+m);
                }
                a.right.shoulder=.9f;a.Sample(M.Golf,.5f);if(!a.Blocked)throw new Exception("Shoulder");
                a.Clear();a.left.knee=.65f;a.Sample(M.Jump,.5f);if(!a.Blocked)throw new Exception("Knee");
                a.Clear();a.action=M.GuardedWalk;if(a.TravelSpeed<1)throw new Exception("Gait");a.right.ankle=.95f;a.Sample(M.GuardedWalk,.5f);if(a.TravelSpeed!=0)throw new Exception("Ankle");
            }finally{UnityEngine.Object.DestroyImmediate(obj);}
        }
        Debug.Log("ACTIVITY PASS");
        if(Application.isBatchMode&&Environment.GetEnvironmentVariable("SENGINE_EXPORT_MOVES")=="1")
            AssetDatabase.ExportPackage(new[]{"Assets/Axis75Impact/Runtime/AxisActivity.cs","Assets/Axis75Impact/Editor/ActivityChecks.cs"},"Sengine-Activities.unitypackage",ExportPackageOptions.Default);
    }
 }
}
