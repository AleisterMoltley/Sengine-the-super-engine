using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Sengine.Wildlife {
 public partial class WildActor {
    public bool Falling{get;private set;}
    public bool Recovering{get;private set;}
    public enum RestPose { Belly, Back, Left, Right, Water }
    public RestPose posture{get;private set;}
    public bool recoverAutomatically=true;
    public event System.Action Recovered;
    readonly Dictionary<Transform,Rigidbody> links=new();
    readonly List<Collider> contacts=new();
    Quaternion[] fallen,standing;
    Vector3 hipStart,hipEnd;
    float elapsed,quiet;
    GameObject proxies;
    bool water;
    public void Collapse(Vector3 impulse,Vector3 spin){
        Init();if(Falling||Recovering)return;
        water=Swimming;if(Flying)free=false;
        Jumping=false;elapsed=quiet=0;Falling=true;
        proxies=new GameObject(name+" physics");
        var root=joints[0];
        void Add(Transform bone,float radius){
            if(!bone||links.ContainsKey(bone))return;
            var go=new GameObject(bone.name);go.transform.SetParent(proxies.transform,false);
            go.layer=gameObject.layer;
            go.transform.SetPositionAndRotation(bone.position,bone.rotation);
            var col=go.AddComponent<SphereCollider>();col.radius=H*radius;
            col.contactOffset=Min(.004f,col.radius*.15f);
            foreach(var other in contacts)Physics.IgnoreCollision(col,other);
            contacts.Add(col);
            var rb=go.AddComponent<Rigidbody>();links.Add(bone,rb);
            rb.mass=Clamp(260*Pow(H*radius,2.4f),.03f,55);
            rb.useGravity=!water;rb.linearDamping=water?2:.54f;rb.angularDamping=water?2.3f:2.05f;
            rb.solverIterations=20;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            rb.linearVelocity=impulse+Vector3.Cross(spin,bone.position-root.position);rb.angularVelocity=spin;
            if(bone==root)return;
            var parent=bone.parent;while(parent&&!links.ContainsKey(parent))parent=parent.parent;
            if(!parent)return;
            var j=go.AddComponent<CharacterJoint>();j.connectedBody=links[parent];
            j.enableProjection=true;
            j.lowTwistLimit=new SoftJointLimit{limit=-23};
            j.highTwistLimit=new SoftJointLimit{limit=23};
            j.swing1Limit=j.swing2Limit=new SoftJointLimit{limit=water?15:36};
        }
        if(Aquatic){
            int last=species==9?10:species==10?8:12;
            for(int i=0;i<=last;i++)Add(joints[i],Lerp(.125f,.29f,Sin(PI*i/last)));
        }else{
            Add(root,.145f);
            foreach(string n in new[]{"Waist","Spine","T12","Thorax","Ribcage","Withers","Neck","Cervical4","Skull"})
                Add(Joint(n),n=="Thorax"||n=="Ribcage"?.165f:.105f);
            foreach(var path in chains)
                for(int j=0;j<path.Length;j++)Add(path[j],Lerp(.065f,.034f,j/(path.Length-1f)));
            if(species>=6)foreach(var side in new[]{"L","R"})foreach(var n in new[]{"Humerus","Elbow","Ulna","Carpus"})Add(Joint(n+side),.042f);
        }
    }
    void Release(){
        if(proxies){proxies.SetActive(false);if(Application.isPlaying)Destroy(proxies);else DestroyImmediate(proxies);}
        contacts.Clear();links.Clear();Falling=false;
    }
    void OnDisable(){Release();Recovering=false;}
    public bool TryRecover(){
        if(!Falling)return false;
        var root=joints[0];var dir=Vector3.ProjectOnPlane(root.forward,Vector3.up);
        var facing=dir.sqrMagnitude>.04f?Quaternion.LookRotation(dir):transform.rotation;
        var origin=root.position-facing*rest[0]*transform.lossyScale.y;
        float up=root.up.y,side=root.right.y;
        posture=water?RestPose.Water:Abs(side)>Abs(up)?(side>0?RestPose.Left:RestPose.Right):up>0?RestPose.Belly:RestPose.Back;
        var pos=root.position;var angle=root.rotation;
        Release();
        if(!water){
            if(!Ground(pos,out var h)){Debug.LogWarning($"Lost recovery surface at {pos}");transform.position=pos;Rest();return false;}
            origin.y=h.point.y+floorOffset*transform.lossyScale.y;
        }
        transform.SetPositionAndRotation(origin,facing);root.SetPositionAndRotation(pos,angle);
        hipStart=root.localPosition;fallen=new Quaternion[joints.Length];standing=new Quaternion[joints.Length];
        for(int i=0;i<joints.Length;i++)fallen[i]=joints[i].localRotation;
        var last=gait;gait=Pace.Rest;Pose(0);gait=last;
        hipEnd=root.localPosition;
        for(int i=0;i<joints.Length;i++)standing[i]=joints[i].localRotation;
        elapsed=0;Recovering=true;Rise(0);return true;
    }
    void Rise(float t){
        float roll=posture==RestPose.Back?.52f:posture==RestPose.Belly?.16f:.34f;
        float push=SmoothStep(0,1,InverseLerp(roll,1,t));
        for(int i=0;i<joints.Length;i++){
            float blend=SmoothStep(0,1,Clamp01(t/(i==0?.64f:.89f)));
            joints[i].localRotation=Quaternion.Slerp(fallen[i],standing[i],blend);
        }
        joints[0].localPosition=Vector3.Lerp(hipStart,hipEnd,push);
        if(!water){
            float crouch=Sin(t*PI)*size*.087f;
            joints[0].localPosition+=Vector3.up*crouch;
            for(int j=0;j<chains.Count;j++){
                var p=transform.TransformPoint(pads[j]);var path=chains[j];
                if(Ground(p,out var hit)){
                    p.y=hit.point.y+(pads[j].y+floorOffset)*transform.lossyScale.y;
                    float reach=SmoothStep(0,1,InverseLerp(roll*.48f,.78f,t));
                    Solve(path,Vector3.Lerp(path[^1].position,p,reach),hit.normal);
                }
            }
        }
        if(t>=1){Recovering=false;phase=0;Recovered?.Invoke();}
    }
    void SimulateImpact(float dt){
        elapsed+=dt;
        if(Recovering){Rise(Clamp01(elapsed/(water?1.18f:species==1?2.36f:1.58f)));return;}
        var body=links[joints[0]];
        joints[0].position=body.position;
        foreach(var bone in joints)if(links.TryGetValue(bone,out var rb))bone.rotation=rb.rotation;
        // Damp rolling on sustained slope contact after the initial impact.
        if(!water&&elapsed>1.8f&&body.linearVelocity.magnitude<H*2){
            foreach(var rb in links.Values){rb.angularDamping=6f;rb.linearDamping=3f;}
        }
        quiet=body.linearVelocity.magnitude<H*.58f&&body.angularVelocity.magnitude<1.6f?quiet+dt:0;
        if(recoverAutomatically&&elapsed>.78f&&(quiet>.24f||(water&&elapsed>1.3f)))TryRecover();
    }
 }
}
