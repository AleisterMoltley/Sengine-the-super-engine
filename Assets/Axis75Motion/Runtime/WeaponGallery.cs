using UnityEngine;
namespace Axis75.Motion {
 [DefaultExecutionOrder(89)] public sealed class WeaponGallery:MonoBehaviour {
    public WeaponMotion player;
    public Camera viewer;
    public bool cycle=true;
    public float speed=1;
    public float azimuth=-65;
    public float distance=2.9f;
    float elapsed;
    int number=-1;
    void Choose(int n){
        player.Equip(1+((n+35)%36));elapsed=0;number=player.weapon;player.aim=0;
    }
    void Start(){player.playAutomatically=false;Choose(player.weapon);}
    void Update(){
        if(number!=player.weapon)Choose(player.weapon);
        if(cycle){
            float prev=elapsed;elapsed+=Time.deltaTime*speed;
            if(elapsed>=6){Choose(number+1);return;}
            player.aim=elapsed>=.78f && elapsed<5.53f?1:0;
            if(prev<2&&elapsed>=2)player.Fire();
            if(player.Current.burst){
                if(prev<2.15f&&elapsed>=2.15f)player.Fire();
                if(prev<2.30f&&elapsed>=2.30f)player.Fire();
            }else if(player.weapon<5 && prev<2.483f&&elapsed>=2.483f)player.Fire();
            if(prev<2.8667f&&elapsed>=2.8667f)player.Reload();
        }
    }
    void LateUpdate(){
        if(!player)return;
        player.Step(Time.deltaTime*speed);
        if(viewer){
            var p=player.transform.TransformPoint(new Vector3(0,1.08f,.23f));
            var q=player.transform.rotation*Quaternion.Euler(0,azimuth,0);
            viewer.transform.position=p+(q*Vector3.forward+Vector3.up*.132f)*distance*player.transform.lossyScale.y;
            viewer.transform.LookAt(p,player.transform.up);
        }
    }
    void OnGUI(){
        if(player==null||player.Current==null)return;
        var matrix=GUI.matrix;var scale=Mathf.Max(.35f,Mathf.Min(Screen.width/1050f,Screen.height/650f));
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale,h=Screen.height/scale;
        GUILayout.BeginArea(new Rect((w-960)/2,14,960,56),GUI.skin.box);
        GUILayout.BeginHorizontal();
        if(GUILayout.Button("‹",GUILayout.Width(62),GUILayout.Height(40)))Choose(number-1);
        GUILayout.Label("   AXIS 75     /     A"+number.ToString("00")+"    "+player.Current.title,GUILayout.Width(245),GUILayout.Height(40));
        if(GUILayout.Button("›",GUILayout.Width(62),GUILayout.Height(40)))Choose(number+1);
        if(GUILayout.Button(cycle?"Auto  ·  an":"Auto  ·  aus",GUILayout.Height(40))){cycle=!cycle;elapsed=0;}
        if(GUILayout.Button("Halten",GUILayout.Height(40))){cycle=false;player.aim=0;}
        if(GUILayout.Button("Zielen",GUILayout.Height(40))){cycle=false;player.aim=1;}
        if(GUILayout.Button("Schießen",GUILayout.Height(40))){cycle=false;player.Fire();}
        if(GUILayout.Button(player.Reloading?"Lädt …":"Nachladen",GUILayout.Height(40))){cycle=false;player.Reload();}
        GUILayout.EndHorizontal();GUILayout.EndArea();
        GUILayout.BeginArea(new Rect((w-960)/2,h-72,960,52),GUI.skin.box);
        GUILayout.BeginHorizontal();
        Slider("Kamera",ref azimuth,-180,180);Slider("Abstand",ref distance,1.3f,4.6f);
        Slider("Tempo",ref speed,0,1.5f);Slider("Rückstoß",ref player.recoil,0,2);
        GUILayout.EndHorizontal();GUILayout.EndArea();
        GUI.matrix=matrix;
    }
    static void Slider(string label,ref float value,float a,float b){
        GUILayout.BeginVertical(GUILayout.Width(226));GUILayout.Label(label+"    "+value.ToString("F2"));
        value=GUILayout.HorizontalSlider(value,a,b);GUILayout.EndVertical();GUILayout.Space(9);
    }
 }
}
