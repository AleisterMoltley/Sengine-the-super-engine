using UnityEngine;
namespace Sengine.Wildlife {
 public class WildlifeStage:MonoBehaviour {
    public WildActor[] animals;
    public Camera view;
    public Material floor;
    public WildActor actor;
    public int current,track;
    public float azimuth=108;
    public static readonly string[] Tracks={"Flat","Undulating","Up","Down","Stairs up","Stairs down","High step","Drop","Steep up","Steep down"};
    GameObject stage;
    void Start(){floor=new Material(floor);Load(current);}
    void OnDestroy(){if(Application.isPlaying&&floor)Destroy(floor);}
    public static GameObject Terrain(int type,float h,Material mat){
        var parent=new GameObject("Course");
        void Box(float z,float top,float length,float angle){
            var b=GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.transform.SetParent(parent.transform);
            b.transform.localScale=new Vector3(14,2,length)*h;
            b.transform.rotation=Quaternion.Euler(angle,0,0);
            b.transform.position=new Vector3(0,top,z)*h-b.transform.up*h;
            var renderer=b.GetComponent<Renderer>();renderer.enabled=mat!=null;
            if(mat)renderer.sharedMaterial=mat;
        }
        if(type>=8)Box(0,0,52,type==8?-24:24);
        else if(type==0)Box(8,0,32,0);
        else if(type==1){
            float y=0;
            for(int i=-18;i<70;i++){
                float a=.083f*Mathf.Sin(i*.53f),b=.083f*Mathf.Sin((i+1)*.53f);y=(a+b)*.5f;
                Box(.35f*i+.175f,y,Mathf.Sqrt(.35f*.35f+(b-a)*(b-a))+.005f,-Mathf.Atan2(b-a,.35f)*Mathf.Rad2Deg);
            }
        }else if(type<=3)Box(0,0,48,type==2?-11:11);
        else if(type<=5)for(int j=-12;j<=32;j++)Box(j*.64f,j*(type==4?.136f:-.136f),.64f,0);
        else{Box(-4,0,10,0);Box(11,type==6?.43f:-.43f,20,0);}
        Physics.SyncTransforms();return parent;
    }
    public void Load(int index){
        if(actor){actor.gameObject.SetActive(false);Destroy(actor.gameObject);}
        if(stage){stage.SetActive(false);Destroy(stage);}
        current=index;actor=Instantiate(animals[index]);actor.move=true;
        actor.free=index==5||index==6;
        if(!actor.Aquatic)stage=Terrain(track,actor.size,floor);
        if(actor.Flying)actor.transform.position=Vector3.up*actor.size*1.6f;
    }
    public void Show(WildActor.Behaviour action){
        Load(current);
        if(stage){stage.SetActive(false);Destroy(stage);}
        actor.BeginMotion(action,Vector3.zero,Quaternion.identity);
        stage=HabitatSet.Create(actor).gameObject;
    }
    void LateUpdate(){
        if(!actor)return;
        actor.ShadeGround(floor);
        var centre=actor.transform.position+actor.transform.rotation*actor.skin.sharedMesh.bounds.center;
        if(actor.behaviour!=WildActor.Behaviour.Normal){
            float len=actor.BodyLength;float distance=actor.skin.sharedMesh.bounds.size.magnitude;
            Vector3 point=actor.skin.bounds.center;
            view.nearClipPlane=.002f*len;
            view.transform.position=point+new Vector3(-1.83f,actor.Swimming?0:.32f,actor.Swimming?0:-.51f)*distance;
            view.transform.LookAt(point);
            if(actor.ActionTime>4)Show(actor.behaviour);
            return;
        }
        if(actor.Falling)centre=actor.joints[0].position;
        float range=actor.skin.sharedMesh.bounds.size.magnitude;
        view.nearClipPlane=range*.01f;view.transform.position=centre+Quaternion.Euler(0,azimuth,0)*Vector3.back*range*1.35f+Vector3.up*range*.26f;view.transform.LookAt(centre);
        if(actor.transform.position.z>actor.size*14)Load(current);
    }
    void OnGUI(){
        if(!actor)return;
        GUI.matrix=Matrix4x4.Scale(Vector3.one*Screen.width/1060);
        GUILayout.BeginArea(new Rect(8,6,1044,170));
        GUILayout.BeginHorizontal();for(int i=0;i<animals.Length;i++)if(GUILayout.Button(animals[i].name))Load(i);GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if(!actor.Aquatic)for(int i=0;i<Tracks.Length;i++)if(GUILayout.Button(Tracks[i])){track=i;Load(current);}
        if(current>=5&&current<=7&&GUILayout.Button("Flight / swim"))actor.free=!actor.free;
        GUILayout.EndHorizontal();GUILayout.BeginHorizontal();
        for(int i=0;i<4;i++)if(GUILayout.Button(((WildActor.Pace)i).ToString()))actor.gait=(WildActor.Pace)i;
        if(actor.behaviour==WildActor.Behaviour.Normal&&GUILayout.Button("Impact"))actor.Collapse(new Vector3(.65f,.06f,.34f)*actor.size,new Vector3(1,.4f,5));
        if(GUILayout.Button("Recover"))actor.TryRecover();
        if(GUILayout.Button("Reset"))Load(current);
        if(GUILayout.RepeatButton("Orbit"))azimuth+=1;
        GUILayout.Label(actor.Falling?"Physics":actor.Recovering?"Recovery":actor.Jumping?"Jump":actor.InTransit?"In transit":"Ground");
        GUILayout.EndHorizontal();GUILayout.BeginHorizontal();
        foreach(WildActor.Behaviour mode in System.Enum.GetValues(typeof(WildActor.Behaviour)))
            if(mode!=WildActor.Behaviour.Normal&&actor.CanPlay(mode)&&GUILayout.Button(mode.ToString()))Show(mode);
        GUILayout.EndHorizontal();GUILayout.EndArea();
    }
 }
}
