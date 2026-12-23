using UnityEngine;
using System.Collections.Generic;
namespace Sengine.Wildlife {
 public partial class WildActor {
    [Tooltip("Add support under the lowest skinned contact samples on 3D surfaces.")]
    public bool surfaceCorrection=true;
    public float LastLift{get;private set;}
    struct Point {public Vector3 v;public BoneWeight weights;}
    readonly List<Point> samples=new();
    Matrix4x4[] poses,bind;
    void InitSamples(){
        var mesh=skin.sharedMesh;
        bind=mesh.bindposes;poses=new Matrix4x4[joints.Length];
        var v=mesh.vertices;var w=mesh.boneWeights;
        var cells=new Dictionary<Vector3Int,int>();
        for(int i=0;i<v.Length;i++){
            var key=Vector3Int.RoundToInt(v[i]*(16/size));
            if(!cells.TryGetValue(key,out int at)||v[i].y<v[at].y)cells[key]=i;
        }
        foreach(int i in cells.Values)samples.Add(new Point{v=v[i],weights=w[i]});
    }
    readonly float[] padLift=new float[4];
    readonly float[] residual=new float[4];
    void Support(){
        System.Array.Clear(padLift,0,4);
        LastLift=0;
        if(!surfaceCorrection||InTransit||Jumping||Aquatic)return;
        if(bind==null)InitSamples();
        for(int i=0;i<joints.Length;i++)poses[i]=joints[i].localToWorldMatrix*bind[i];
        float h=H,low=transform.position.y;
        if(Falling||Recovering)low=joints[0].position.y;
        foreach(var p in samples){
            if(!Falling&&!Recovering&&p.v.y>size*.47f)continue;
            var w=p.weights;
            var v=poses[w.boneIndex0].MultiplyPoint3x4(p.v)*w.weight0;
            if(w.weight1>0)v+=poses[w.boneIndex1].MultiplyPoint3x4(p.v)*w.weight1;
            if(w.weight2>0)v+=poses[w.boneIndex2].MultiplyPoint3x4(p.v)*w.weight2;
            if(w.weight3>0)v+=poses[w.boneIndex3].MultiplyPoint3x4(p.v)*w.weight3;
            if(v.y>low+.42f*h)continue;
            if(Physics.Raycast(v+Vector3.up*h*.4f,Vector3.down,out var hit,.41f*h,environment,QueryTriggerInteraction.Ignore)
                &&hit.normal.y>.65f&&!hit.rigidbody&&hit.point.y>v.y){
                float penetration=hit.point.y-v.y;
                int foot=-1;
                if(!Falling&&!Recovering){
                    float distance=.22f*.22f*size*size;
                    for(int i=0;i<pads.Count;i++){
                        float d=(p.v-pads[i]).sqrMagnitude;
                        if(d<distance){foot=i;distance=d;}
                    }
                }
                if(foot<0)LastLift=Mathf.Max(LastLift,penetration);
                else padLift[foot]=Mathf.Max(padLift[foot],penetration);
            }
        }
        // Resolve local tread intersections at the affected limb before moving the trunk.
        if(!Falling&&!Recovering)for(int j=0;j<chains.Count;j++){
            residual[j]=Mathf.Max(padLift[j],residual[j]-stepDt*h*1.65f);
            if(residual[j]<.0004f*h)continue;
            var path=chains[j];var foot=path[^1];var aim=foot.position+Vector3.up*residual[j];
            Solve(path,aim,foot.up);
            LastLift=Mathf.Max(LastLift,aim.y-foot.position.y);
        }
        joints[0].position+=Vector3.up*LastLift;
    }
 }
}
