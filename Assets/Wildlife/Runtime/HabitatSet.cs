using UnityEngine;
using B=Sengine.Wildlife.WildActor.Behaviour;
namespace Sengine.Wildlife{
 public class HabitatSet:MonoBehaviour{
    Material mat;
    WildActor a;
    public static HabitatSet Create(WildActor actor){
        var set=new GameObject("Habitat").AddComponent<HabitatSet>();
        set.a=actor;
        var mode=actor.behaviour;
        var h=actor.size;var l=actor.BodyLength;
        var mat=set.mat=new Material(Shader.Find("Sengine/Wildlife Habitat"));
        mat.SetFloat("_Scale",actor.Swimming?l:h);
        void Shape(PrimitiveType type,Vector3 pos,Vector3 scale,Quaternion q){
            var obj=GameObject.CreatePrimitive(type);
            obj.GetComponent<Collider>().enabled=false;
            obj.transform.SetParent(set.transform);
            obj.transform.SetPositionAndRotation(pos,q);obj.transform.localScale=scale;
            obj.GetComponent<Renderer>().sharedMaterial=mat;
        }
        if(mode==B.Graze||mode==B.Slide||mode==B.Launch){
            mat.SetFloat("_Kind",mode==B.Slide?4:3);
            Shape(PrimitiveType.Cube,new Vector3(0,-.5f,6)*h,new Vector3(36,1,40)*h,Quaternion.identity);
        }else if(mode==B.Traverse){
            mat.SetFloat("_Kind",1);
            for(int i=-1;i<2;i+=2)Shape(PrimitiveType.Cylinder,new Vector3(i*.214f*h,actor.ReachHeight,0),new Vector3(.084f,6,.084f)*h,Quaternion.Euler(90,0,0));
        }else if(mode==B.Ascend||mode==B.Descend||mode==B.BeakClimb){
            Shape(PrimitiveType.Cylinder,Vector3.zero,new Vector3(2*actor.TrunkRadius,12*h,2*actor.TrunkRadius),Quaternion.identity);
            for(int i=-5;i<6;i++)Shape(PrimitiveType.Cylinder,new Vector3(.18f,i*1.53f,.52f)*h,new Vector3(.118f,.57f,.118f)*h,Quaternion.Euler(52,12,0));
        }else if(actor.Swimming){
            mat.SetFloat("_Kind",2);
            Shape(PrimitiveType.Cube,new Vector3(7,0,0)*l,new Vector3(.01f,40,130)*l,Quaternion.identity);
        }
        return set;
    }
    public void Refresh(){
        if(!a||!mat)return;
        float t=a.ActionTime,l=a.BodyLength;
        mat.SetFloat("_Clock",t);
        if(a.behaviour==B.Graze||a.behaviour==B.Slide||a.behaviour==B.Launch){
            var p=a.transform.position/a.size;mat.SetVector("_Wake",new Vector4(p.x,p.z,p.y,0));
        }
        if(a.behaviour!=B.Breach&&a.behaviour!=B.Porpoise)return;
        float cycle=a.AirTime+1.12f;
        float start=a.ExitTime+(a.behaviour==B.Porpoise?Mathf.Floor((t-a.ExitTime+.24f)/cycle)*cycle:0);
        float end=start+a.AirTime;
        mat.SetVector("_Wake",new Vector4(start*a.HorizontalSpeed/l,t-start+.12f,end*a.HorizontalSpeed/l,t-end+.12f));
    }
    void LateUpdate()=>Refresh();
    void OnDestroy(){if(mat){if(Application.isPlaying)Destroy(mat);else DestroyImmediate(mat);}}
 }
}
