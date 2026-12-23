using UnityEngine;
using System;
using static UnityEngine.Mathf;
namespace Axis75
{
    public enum BodyType { Male, Female }
    /// <summary>Body parameters for adult characters. Weight controls an artistic volume curve.</summary>
    [DefaultExecutionOrder(95),DisallowMultipleComponent]
    public sealed class BodyProfile : MonoBehaviour
    {
        public BodyType bodyType;
        [Range(140,215)] public float heightCm=181;
        [Range(40,175)] public float weightKg=76;
        [Range(0,1)] public float muscle=.25f;
        [Range(0,1)] public float bust=.45f;
        [Range(0,1)] public float glutes=.46f;
        [Header("Secondary motion")]
        public bool simulate=true;
        [Range(0,1.5f)] public float response=.77f;
        [Range(.32f,1.5f)] public float damping=.68f;
        [Range(1.7f,6)] public float frequency=3.35f;
        public bool automatic=true;
        [SerializeField,HideInInspector] SkinnedMeshRenderer garment;
        [SerializeField,HideInInspector] Transform reference;
        [SerializeField,HideInInspector] Transform[] markers;
        public SkinnedMeshRenderer Skin=>garment;
        float lastScale;
        AxisRig skeleton;
        Mesh evaluated;
        int firstCorrection;
        void CorrectJoints(){
            if(evaluated!=garment.sharedMesh){
                evaluated=garment.sharedMesh;
                firstCorrection=evaluated?evaluated.GetBlendShapeIndex("ArmLowL"):-1;
                skeleton=GetComponent<AxisRig>();
            }
            if(!skeleton||firstCorrection<0||evaluated.blendShapeCount<firstCorrection+6)return;
            for(int side=0;side<2;side++){
                int b=side*34;
                var dir=skeleton.Joint(3).InverseTransformDirection(skeleton.Joint(10+b).right)*(side==0?-1:1);
                var thigh=skeleton.Joint(0).InverseTransformDirection(-skeleton.Joint(34+b).up);
                float low=SmoothStep(0,1,InverseLerp(-.04f,-.986f,dir.y));
                float high=SmoothStep(0,1,InverseLerp(.05f,.97f,dir.y));
                float bend=Atan2(thigh.z,-thigh.y)*Rad2Deg;
                float fold=SmoothStep(0,1,InverseLerp(6,69,bend));
                garment.SetBlendShapeWeight(firstCorrection+side,low*100);
                garment.SetBlendShapeWeight(firstCorrection+2+side,high*100);
                garment.SetBlendShapeWeight(firstCorrection+4+side,fold*100);
            }
        }
        int frames;
        readonly Vector3[] displacement=new Vector3[2],speed=new Vector3[2];
        readonly Vector3[] origin=new Vector3[2],velocity=new Vector3[2];
        public Vector3 Displacement(bool right)=>displacement[right?1:0];
        public Transform Marker(bool right)=>markers[right?1:0];
        public void Setup(SkinnedMeshRenderer body,Transform chest){
            garment=body;reference=chest;markers=new Transform[2];
            for(int i=0;i<2;i++){var t=new GameObject(i==0?"LeftChestAnchor":"RightChestAnchor").transform;t.SetParent(chest,false);markers[i]=t;}
            Apply();
        }
        public void Apply(){
            if(!garment)return;
            CorrectJoints();
            float scale=Clamp(heightCm,140,215)/180.9f;
            transform.localScale=Vector3.one*scale;
            if(Abs(scale-lastScale)>.0001f){ResetDynamics();lastScale=scale;}
            float female=bodyType==BodyType.Female?1:0;
            float refMass=Lerp(76,69,female)*scale*scale;
            float delta=Clamp(weightKg,40,175)-refMass;
            float full=Clamp01(Max(0,delta)/64),lean=Clamp01(Max(0,-delta)/33f);
            float vol=female*Clamp01(bust);
            garment.SetBlendShapeWeight(0,100*female);
            garment.SetBlendShapeWeight(1,100*lean);garment.SetBlendShapeWeight(2,100*full);
            garment.SetBlendShapeWeight(3,100*Clamp01(muscle));garment.SetBlendShapeWeight(4,100*vol);
            garment.SetBlendShapeWeight(5,100*Clamp01(glutes));
            for(int i=0;i<2;i++){
                float sign=i==0?-1:1;
                markers[i].localPosition=new Vector3(sign*.081f,.006f-.021f*vol,.128f+.097f*vol+.032f*full-.016f*lean)+displacement[i];
            }
        }
        void OnEnable(){ResetDynamics();}
        void LateUpdate(){if(automatic)Step(Time.deltaTime);}
        void Motion(int i,Vector3 d){
            displacement[i]=d;
            for(int k=0;k<3;k++){
                float amount=Clamp(d[k]/.05f,-1,1)*100;
                int index=6+i*6+k*2;
                garment.SetBlendShapeWeight(index,Max(0,amount));garment.SetBlendShapeWeight(index+1,Max(0,-amount));
            }
        }
        public void ResetDynamics(){
            frames=0;
            for(int i=0;i<2;i++){speed[i]=velocity[i]=displacement[i]=Vector3.zero;if(garment)Motion(i,Vector3.zero);}
        }
        public void Step(float dt){
            Apply();if(!reference||!garment)return;
            if(!simulate||bodyType!=BodyType.Female||response<=0||dt>.12f){ResetDynamics();Apply();return;}
            if(dt<=.00001f)return;
            float size=Max(.001f,reference.lossyScale.y);
            float omega=2*PI*Max(1.7f,frequency)*Lerp(1.23f,.84f,bust);
            int steps=CeilToInt(dt*180);float h=dt/steps;
            for(int i=0;i<2;i++){
                float side=i==0?-1:1;
                Vector3 p=reference.TransformPoint(side*.082f,.012f,.114f);
                Vector3 v=(p-origin[i])/dt;
                if(frames>1&&(p-origin[i]).magnitude>.32f*size){ResetDynamics();return;}
                Vector3 inertial=reference.InverseTransformDirection((velocity[i]-v)/(dt*size));
                origin[i]=p;velocity[i]=v;
                if(frames<2)continue;
                Vector3 force=Vector3.ClampMagnitude(inertial,26)*Clamp(response,0,1.5f)*Lerp(.21f,.85f,bust);
                force=Vector3.Scale(force,new Vector3(.49f,1,.48f));
                force.z-=.16f*force.y;
                Vector3 x=displacement[i],s=speed[i];
                for(int j=0;j<steps;j++){
                    s+=(force-omega*omega*x-2*Clamp(damping,.32f,1.5f)*omega*s)*h;
                    x+=s*h;
                }
                float cap=Lerp(.005f,.036f,bust);
                if(x.magnitude>cap){x=x.normalized*cap;s-=Vector3.Project(s,x);}
                speed[i]=s;Motion(i,x);
            }
            frames=Min(3,frames+1);Apply();
        }
    }
}
