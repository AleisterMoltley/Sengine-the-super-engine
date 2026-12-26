using UnityEngine;
namespace Axis75.Gameplay {
 [DefaultExecutionOrder(92),RequireComponent(typeof(AxisActivity)),DisallowMultipleComponent]
 public sealed class AxisGripDemo:MonoBehaviour {
    public Material grip,frame;
    readonly Transform[] bars=new Transform[69];
    AxisActivity a;
    AxisRig rig;
    GameObject holder;
    int shown;
    void OnEnable(){a=GetComponent<AxisActivity>();rig=GetComponent<AxisRig>();}
    void OnDisable(){if(holder){holder.SetActive(false);if(Application.isPlaying)Destroy(holder);else DestroyImmediate(holder);}shown=0;}
    void Rod(Transform obj,Vector3 start,Vector3 end,float width){
        if(!obj){
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var col=go.GetComponent<Collider>();col.enabled=false;if(Application.isPlaying)Destroy(col);else DestroyImmediate(col);
            go.transform.SetParent(holder.transform,false);
            obj=go.transform;
            bars[slot]=obj;
        }
        var mat=slot==0||shown>=12?grip:frame;
        if(mat)obj.GetComponent<Renderer>().sharedMaterial=mat;
        obj.gameObject.SetActive(true);
        var delta=end-start;
        obj.position=(start+end)*.5f;
        obj.up=delta;
        obj.localScale=new Vector3(width,delta.magnitude*.5f,width);
    }
    int slot;
    void LateUpdate(){Refresh(a.action);}
    // Manual previews should call Refresh after AxisActivity.Sample.
    public void Refresh(AxisActivity.Move move){
     if(!a)OnEnable();
     int n=(int)move+9;
     if(!a.enabled||n<10||n>14||!a.HasRightGrip||n!=11&&!a.HasLeftGrip){
         if(holder)holder.SetActive(false);
         return;
     }
     if(!holder)holder=new GameObject("Axis grip guides");
     if(shown!=n){foreach(var bar in bars)if(bar)bar.gameObject.SetActive(false);shown=n;}
     holder.SetActive(true);
     var l=a.LeftGrip;var r=a.RightGrip;
     var x=l.position;var y=r.position;var z=r.rotation*Vector3.forward*(n==10?-1:1);
     var root=a.transform;var mid=(x+y)*.5f;
     float diameter=a.GripRadius*2;
     void Bar(int idx,Vector3 start,Vector3 end,float d){slot=idx;Rod(bars[idx],start,end,d);}
     if(n==10){
      Bar(0,x-z*.083f,y+z*.073f,diameter);
      var end=y+z*.715f;Bar(1,y+z*.073f,end,.014f);Bar(2,end,end+root.right*.105f,.046f);
     }
     if(n==11){
      Bar(0,y-z*.084f,y+z*.144f,diameter);
      Bar(68,y-z*.09f,y-z*.079f,diameter*1.14f);
      var side=a.RacketGrip.rotation*Vector3.right;
      Vector3 Oval(float t)=>y+z*(.396f+.176f*Mathf.Cos(t))+side*(.128f*Mathf.Sin(t));
      for(int q=0;q<32;q++)Bar(q+1,Oval(q*.19635f),Oval((q+1)*.19635f),.014f);
      Bar(33,y+z*.144f,Oval(Mathf.PI-.55f),.014f);Bar(34,y+z*.144f,Oval(Mathf.PI+.55f),.014f);
      for(int q=-7;q<=7;q++){
       float t=q*.124f;
       Bar(42+q,y+z*(.396f+.176f*t)+side*.128f*Mathf.Sqrt(1-t*t),y+z*(.396f+.176f*t)-side*.128f*Mathf.Sqrt(1-t*t),.0025f);
       Bar(60+q,y+side*(.128f*t)+z*(.396f+.176f*Mathf.Sqrt(1-t*t)),y+side*(.128f*t)+z*(.396f-.176f*Mathf.Sqrt(1-t*t)),.0025f);
      }
     }
     if(n==12){
      float radius=(x-y).magnitude*.5f;
      Vector3 Wheel(float t){
       var sign=Mathf.Sin(t)>=0?1:-1;
       return mid+(y-x)*(.5f*Mathf.Cos(t))+z*(radius*.74f*Mathf.Sin(t)+.064f*sign);
      }
      for(int q=0;q<48;q++)Bar(q,Wheel(q*.130899694f+.0001f),Wheel((q+1)*.130899694f-.0001f),diameter);
      Bar(48,x-z*.064f,x+z*.064f,diameter);Bar(53,y-z*.064f,y+z*.064f,diameter);
      Bar(49,mid,mid+root.forward*.077f,.078f);Bar(50,mid,Wheel(4.71f),.024f);
      Bar(51,Wheel(3.55f),mid,.024f);Bar(52,Wheel(-.41f),mid,.024f);
     }
     if(n>=13){
      Bar(0,y-z*.076f,y+z*.08f,diameter);Bar(1,x+z*.076f,x-z*.08f,diameter);
      Bar(2,x-z*.08f,y+z*.08f,.021f);
      var hub=(rig.Joint(38).position+rig.Joint(72).position)*.5f;
      Bar(3,mid,hub,.032f);Bar(4,hub,rig.Joint(0).position-root.up*.09f,.033f);
      if(n==14){
       var lp=a.LeftPedal;var rp=a.RightPedal;
       var axle=(lp+rp)*.5f;
       Bar(5,axle-root.right*.085f,axle+root.right*.085f,.029f);
       Bar(6,axle-root.right*.085f,lp+root.right*.035f,.023f);
       Bar(7,axle+root.right*.085f,rp-root.right*.035f,.023f);
       Bar(8,lp-root.right*.054f,lp+root.right*.054f,.023f);
       Bar(9,rp-root.right*.054f,rp+root.right*.054f,.023f);
      }
     }
    }
 }
}
