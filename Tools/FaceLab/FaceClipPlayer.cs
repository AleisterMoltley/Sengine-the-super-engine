using System;
using UnityEngine;
using Axis75;

// Optional player for the normalized JSON exported by convert.py.
// Copy to your game's Assets folder. FaceRig applies the result in LateUpdate.
[DisallowMultipleComponent, RequireComponent(typeof(FaceRig))]
public sealed class FaceClipPlayer : MonoBehaviour {
    [Serializable] public sealed class Sample {
        public float t;
        public float[] v;
    }
    [Serializable] public sealed class Track {
        public Sample[] samples;
    }
    public TextAsset clip;
    public bool loop;
    [Range(0,1)] public float weight=1;
    public bool driveBlink=true;
    FaceRig face;
    Sample[] samples;
    float elapsed,previousWeight;
    FacePose previousPose;
    bool previousBlink;

    static FacePose Pose(float[] x){
        return FacePose.FromTracking(new Vector2(x[0],x[1]), new Vector2(x[2],x[3]),
            new Vector2(x[4],x[5]), new Vector2(x[7],x[8]), x[6], x[9], x[10]);
    }
    void OnEnable(){
        var target=GetComponent<FaceRig>();
        if(!clip||!target||!target.IsHuman){enabled=false;return;}
        var track=JsonUtility.FromJson<Track>(clip.text);
        samples=track?.samples;
        if(samples==null||samples.Length<2)throw new FormatException("Missing face samples");
        float last=-1;
        foreach(var s in samples){
            if(s==null||!float.IsFinite(s.t)||s.t<=last||s.t<0||s.v==null||s.v.Length!=11||
               Array.Exists(s.v,x=>!float.IsFinite(x)))throw new FormatException("Invalid face sample");
            last=s.t;
        }
        face=target;elapsed=0;
        previousWeight=face.performanceWeight;previousPose=face.performance;previousBlink=face.autoblink;
        if(driveBlink)face.autoblink=false;
        Seek(0);
    }
    public void Seek(float seconds){
        if(!face||!float.IsFinite(seconds))return;
        int a=0,b=samples.Length-1;
        float length=samples[b].t;
        elapsed=loop?Mathf.Repeat(seconds,length):Mathf.Clamp(seconds,0,length);
        while(b-a>1){
            int m=(a+b)/2;
            if(samples[m].t<=elapsed)a=m;
            else b=m;
        }
        float u=Mathf.InverseLerp(samples[a].t,samples[b].t,elapsed);
        face.performance=FacePose.Lerp(Pose(samples[a].v),Pose(samples[b].v),u);
        face.performanceWeight=weight;
    }
    void Update(){Seek(elapsed+Time.deltaTime);}
    void OnDisable(){
        if(!face)return;
        face.performanceWeight=previousWeight;face.performance=previousPose;face.autoblink=previousBlink;
        face=null;
    }
}
