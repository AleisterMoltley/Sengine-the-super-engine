using UnityEngine;
using UnityEditor;
using Axis75.Gameplay;
using System;
using M=Axis75.Gameplay.AxisActivity.Move;

namespace Sengine.Editor {
 public static class ActivityChecks {
    // Stock prefabs at unit scale, world forward +Z. This checks the
    // motion of the racket guide rather than inferring it from the wrist.
    static void CheckSports(AxisActivity player,Axis75.AxisRig rig){
        Vector3 Head(float phase){
            player.Sample(M.Forehand,phase);
            var grip=player.RacketGrip;
            return grip.position+grip.rotation*Vector3.forward*.396f;
        }
        const float u=AxisActivity.ForehandDrive,dt=1f/240;
        for(int variant=0;variant<=4;variant++){
            player.compactForehand=variant*.25f;
            var velocity=(Head(u+dt)-Head(u-dt))/(2*dt*AxisActivity.Duration(M.Forehand));
            Head(u);
            var normal=player.RacketGrip.rotation*Vector3.down;
            if(velocity.z<7||velocity.y<2||Mathf.Abs(normal.y)>.14f||normal.z<.92f)
                throw new Exception($"Forehand drive {velocity} / face {normal}");
            var planted=rig.Joint(38).position;
            for(int i=0;i<=120;i++){
                Head(i/120f);
                if(Vector3.Distance(rig.Joint(38).position,planted)>.0005f)
                    throw new Exception("Forehand support foot moved");
                var wrist=rig.Joint(48);
                if(Vector3.Angle(wrist.right,wrist.position-rig.Joint(46).position)>27)
                    throw new Exception("Forehand wrist limit");
            }
        }
        foreach(AxisActivity.ForehandStyle style in Enum.GetValues(typeof(AxisActivity.ForehandStyle))){
            player.forehandStyle=style;
            for(int setting=0;setting<=2;setting++){
                player.compactForehand=setting*.5f;
                var velocity=(Head(u+dt)-Head(u-dt))/(2*dt*AxisActivity.Duration(M.Forehand));
                Head(u);
                var normal=player.RacketGrip.rotation*Vector3.down;
                bool volley=style==AxisActivity.ForehandStyle.Volley;
                if(normal.z<.92f||velocity.z<(volley?2:6)||
                   style==AxisActivity.ForehandStyle.Slice&&velocity.y>=0||
                   style==AxisActivity.ForehandStyle.Topspin&&velocity.y<4.5f)
                    throw new Exception($"Stroke {style} {velocity} / {normal}");
                for(int i=0;i<=120;i++){
                    Head(i/120f);
                    if(!player.HasRightGrip||player.Blocked||player.GripError>.0001f)
                        throw new Exception($"Lost {style} grip at {i}");
                }
            }
        }
        player.forehandStyle=AxisActivity.ForehandStyle.Drive;
        player.swingFit.enabled=true;
        player.swingFit.strike=37;
        Head(u);
        var lowerArm=rig.Joint(48).position-rig.Joint(46).position;
        var upperArm=rig.Joint(46).position-rig.Joint(44).position;
        if(Mathf.Abs(Vector3.Angle(upperArm,lowerArm)-37)>.2f)
            throw new Exception("Custom elbow setting was not applied");
        player.swingFit.enabled=false;
        player.swingFit.strike=53;
        player.compactForehand=0;
        Vector3 axle=default;
        float radius=0,minKnee=180,maxKnee=0;
        for(int i=0;i<=120;i++){
            player.Sample(M.Cycle,i/120f);
            var l=player.LeftPedal;var r=player.RightPedal;
            if(i==0){axle=(l+r)*.5f;radius=(l-r).magnitude;}
            if(Vector3.Distance((l+r)*.5f,axle)>.0005f||Mathf.Abs((l-r).magnitude-radius)>.0005f)
                throw new Exception("Pedal contact left the crank circle");
            var thigh=rig.Joint(70).position-rig.Joint(68).position;
            var shin=rig.Joint(72).position-rig.Joint(70).position;
            float bend=Vector3.Angle(thigh,shin);
            minKnee=Mathf.Min(minKnee,bend);maxKnee=Mathf.Max(maxKnee,bend);
        }
        if(minKnee<20||minKnee>35||maxKnee<95||maxKnee>115)
            throw new Exception($"Cycling knee range {minKnee} to {maxKnee}");
        player.Clear();rig.ResetPose();
    }
    static void CheckFloorwork(AxisActivity player,Axis75.AxisRig rig){
        var previous=new Quaternion[75];
        foreach(AxisActivity.BreakStyle clip in Enum.GetValues(typeof(AxisActivity.BreakStyle))){
            player.breakingStyle=clip;
            int frames=player.BreakFrames;
            if(frames<2||Mathf.Abs(player.ClipDuration(M.Breaking)*120-(frames-1))>.01f)
                throw new Exception("Floorwork duration "+clip);
            for(int i=0;i<frames;i++){
                player.Sample(M.Breaking,(float)i/(frames-1));
                for(int b=0;b<75;b++){
                    var t=rig.Joint(b);
                    if(!float.IsFinite(t.position.sqrMagnitude)||
                       i>0&&Quaternion.Angle(previous[b],t.localRotation)>22)
                        throw new Exception($"Floorwork discontinuity {clip} {i} {b}");
                    if((b==14||b==48)&&clip!=AxisActivity.BreakStyle.SupportDrill&&
                       Quaternion.Angle(Quaternion.identity,t.localRotation)>91)
                        throw new Exception($"Wrist {clip} {i} {b}");
                    previous[b]=t.localRotation;
                }
            }
        }
        player.breakingStyle=AxisActivity.BreakStyle.Rotation;
        player.Clear();rig.ResetPose();
    }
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
                    int intervals=m==M.Breaking?a.BreakFrames-1:120;
                    for(int i=0;i<=intervals;i++){
                        a.Sample(m,i/(float)intervals);
                        if((int)m>=(int)M.Golf&&(int)m<=(int)M.Cycle){
                            if(a.Blocked||!a.HasRightGrip||m!=M.Forehand&&!a.HasLeftGrip||a.GripError>.0001f)
                                throw new Exception($"Grip failure {sex} {m} {i}");
                        }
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
                CheckSports(a,rig);
                CheckFloorwork(a,rig);
                var other=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Axis75Impact/Prefabs/Axis_"+(sex=="Male"?"Female":"Male")+"_Impact.prefab"));
                try {
                    var track=obj.AddComponent<AxisPerformance>();
                    track.partner=other.GetComponent<Axis75.AxisRig>();
                    var hair=Array.Find(obj.GetComponentsInChildren<SkinnedMeshRenderer>(),x=>x.name=="Hair");
                    var original=hair?hair.sharedMesh:null;
                    int samples=0;
                    foreach(AxisPerformance.Take take in Enum.GetValues(typeof(AxisPerformance.Take))){
                        if(take==AxisPerformance.Take.None)continue;
                        track.Play(take);
                        if(!track.Active||track.Frames<2)throw new Exception("Missing "+take);
                        float peakAdjustment=0;
                        Vector3 lastSpacing=Vector3.zero,previousStep=Vector3.zero,lastOffset=Vector3.zero;
                        for(int f=0;f<track.Frames;f++){
                            track.Sample(f/120f);
                            if(!float.IsFinite(rig.Joint(0).position.sqrMagnitude+rig.Joint(48).position.sqrMagnitude))
                                throw new Exception("Invalid pose "+take);
                            if(take==AxisPerformance.Take.Handshake&&f>=92&&f<=155&&track.PalmGap>.001f)
                                throw new Exception("Lost handshake at "+f);
                            if(track.OverlapAfter>.001f || (take==AxisPerformance.Take.Tango&&track.PalmGap>.001f))
                                throw new Exception("Partner contact "+take+" at "+f);
                            if(take==AxisPerformance.Take.Tango){
                                if(Quaternion.Angle(Quaternion.identity,rig.Joint(20).localRotation)<30||
                                   Quaternion.Angle(Quaternion.identity,track.partner.Joint(54).localRotation)<30)
                                    throw new Exception("Tango fingers open at "+f);
                            }
                            if(take==AxisPerformance.Take.Slip&&sex=="Female"&&f==220){
                                if(!hair||hair.sharedMesh==original||hair.GetBlendShapeWeight(hair.sharedMesh.blendShapeCount-1)<99)
                                    throw new Exception("Missing hair compression");
                            }
                            if(take==AxisPerformance.Take.Salsa){
                                var separation=rig.Joint(0).position-track.partner.Joint(0).position;
                                var step=separation-lastSpacing;
                                var shift=Vector3.ProjectOnPlane(track.PairAdjustment,rig.transform.up);
                                if(f>0&&(step.magnitude>.034f||(shift-lastOffset).magnitude>.012f))
                                    throw new Exception("Salsa spacing jump at "+f);
                                if(f>1&&(step-previousStep).magnitude>.007f)
                                    throw new Exception("Salsa acceleration spike at "+f);
                                previousStep=step;lastSpacing=separation;lastOffset=shift;
                            }
                            float change=track.PairAdjustment.magnitude;
                            if(!float.IsFinite(change)||change>.25f||(take!=AxisPerformance.Take.Salsa&&change!=0))
                                throw new Exception("Invalid pair correction at "+f);
                            peakAdjustment=Mathf.Max(peakAdjustment,change);
                            samples++;
                        }
                        if(take==AxisPerformance.Take.Salsa&&peakAdjustment<.01f)
                            throw new Exception("Missing salsa calibration");
                    }
                    if(hair&&hair.sharedMesh!=original)throw new Exception("Hair mesh was not restored");
                    Debug.Log($"PERFORMANCE PASS {sex} {samples} frames");
                }finally{UnityEngine.Object.DestroyImmediate(other);}
                a.Clear();
                a.ApplyRestriction(Axis75.Gameplay.BodyZone.Abdomen,.5f);
                if(!a.ShouldInterrupt(AxisPerformance.Take.Tango)||a.left.Leg!=0||a.right.Leg!=0)throw new Exception("Abdominal load");
                a.RestoreCapacity(.25f);
                if(a.Mobility!=.25f||a.ShouldInterrupt(AxisPerformance.Take.Tango))throw new Exception("Recovery");
                a.ApplyRestriction(Axis75.Gameplay.BodyZone.LeftShin,.9f);
                if(a.right.Leg!=0||!a.ShouldInterrupt(AxisPerformance.Take.Limp))throw new Exception("Unilateral load");
                a.Clear();
                a.right.shoulder=.9f;a.Sample(M.Golf,.5f);if(!a.Blocked)throw new Exception("Shoulder");
                a.Clear();a.left.knee=.65f;a.Sample(M.Jump,.5f);if(!a.Blocked)throw new Exception("Knee");
                a.Clear();a.action=M.GuardedWalk;if(a.TravelSpeed<1)throw new Exception("Gait");a.right.ankle=.95f;a.Sample(M.GuardedWalk,.5f);if(a.TravelSpeed!=0)throw new Exception("Ankle");
            }finally{UnityEngine.Object.DestroyImmediate(obj);}
        }
        Debug.Log("ACTIVITY PASS");
    }
 }
}
