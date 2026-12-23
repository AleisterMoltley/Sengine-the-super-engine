using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Axis75.Demo
{
    [DefaultExecutionOrder(95)]
    public sealed class AxisDemo : MonoBehaviour
    {
        public AxisRig rig;
        public Camera viewer;
        public AxisMotor motor;
        public Transform floor;
        static readonly string[] Names={"Stand","Gehen","Laufen","Sprung","Winken","Daumen hoch","Hocke","T-Pose","Freies Spiel"};
        int mode=1;
        float clock,angle=21,rate=1;
        bool paused, overlay;
        bool jumpRequest;
        void Start(){rig.playAutomatically=false; motor.GetComponent<CharacterController>().enabled=false;}
        void Select(int selected)
        {
            mode=selected; clock=0;paused=false;
            CharacterController capsule=motor.GetComponent<CharacterController>();
            capsule.enabled=false;
            rig.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            capsule.enabled=mode==8;
            rig.gesture=AxisRig.Gesture.None;rig.speed=0;rig.crouch=0;
            rig.ResetPose();
        }
        void Update()
        {
            if(paused)return;
            float dt=Time.deltaTime*(mode==8?1:rate);
            clock+=dt;
            if(mode==8){
                Vector2 input=Vector2.zero;bool sprint=false,jump=jumpRequest;jumpRequest=false;
                #if ENABLE_INPUT_SYSTEM
                Keyboard k=Keyboard.current;
                if(k!=null){
                    input.x=(k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0);
                    input.y=(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0);
                    sprint=k.leftShiftKey.isPressed;jump|=k.spaceKey.wasPressedThisFrame;
                    rig.crouch=k.cKey.isPressed?1:0;
                    rig.gesture=k.eKey.isPressed ? AxisRig.Gesture.Wave:k.qKey.isPressed?AxisRig.Gesture.ThumbsUp:AxisRig.Gesture.None;
                }
                #elif ENABLE_LEGACY_INPUT_MANAGER
                input.x=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
                input.y=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
                sprint=Input.GetKey(KeyCode.LeftShift);jump|=Input.GetKeyDown(KeyCode.Space);
                rig.crouch=Input.GetKey(KeyCode.C)?1:0;
                rig.gesture=Input.GetKey(KeyCode.E)?AxisRig.Gesture.Wave:Input.GetKey(KeyCode.Q)?AxisRig.Gesture.ThumbsUp:AxisRig.Gesture.None;
                #endif
                Vector3 forward=Vector3.ProjectOnPlane(viewer.transform.forward,Vector3.up).normalized;
                motor.Drive(input.y*forward+input.x*viewer.transform.right,sprint,jump,dt);
                rig.Step(dt);
            } else if(mode!=7){
                float v=mode==1?AxisRig.WalkSpeed:mode==2?AxisRig.RunSpeed:0;
                float cycle=mode==4?clock*.5f:clock*AxisRig.Frequency(v);
                float t=Mathf.Repeat(clock,1.55f);
                rig.Sample(Mathf.Repeat(cycle,1),clock,v,mode==6?1:0,mode==3 && t<AxisRig.JumpDuration?t/AxisRig.JumpDuration:-1,mode==4?1:0,mode==5?1:0,true);
            }
        }
        void LateUpdate()
        {
            Vector3 p=rig.transform.position;
            if(mode==8)floor.position=new Vector3(p.x,-.05f,p.z);
            else floor.position=Vector3.down*.05f;
            Vector3 target=p+Vector3.up*(mode==3?1.13f:.96f);
            float distance=Mathf.Max(4.5f,4.2f/viewer.aspect)+(mode==3?.7f:0);
            viewer.transform.position=target+Quaternion.Euler(-7,angle,0)*Vector3.forward*distance;
            viewer.transform.LookAt(target);
        }
        void OnGUI()
        {
            float scale=Mathf.Clamp(Mathf.Min(Screen.width/870f,Screen.height/530f),.5f,2);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            if(overlay && Event.current.type==EventType.Repaint){
                Color original=GUI.color;
                for(int i=1;i<75;i++){
                    Transform b=rig.Joint(i);
                    Vector2 a=viewer.WorldToScreenPoint(b.position), p=viewer.WorldToScreenPoint(b.parent.position);
                    a.y=Screen.height-a.y;p.y=Screen.height-p.y;a/=scale;p/=scale;
                    var m=GUI.matrix;GUI.color=new Color(1,.34f,.09f,.95f);
                    GUIUtility.RotateAroundPivot(Mathf.Atan2(a.y-p.y,a.x-p.x)*Mathf.Rad2Deg,p);
                    GUI.DrawTexture(new Rect(p.x,p.y-1,(a-p).magnitude,2),Texture2D.whiteTexture);
                    GUI.matrix=m;GUI.color=new Color(1,.87f,.52f);
                    GUI.DrawTexture(new Rect(a.x-2,a.y-2,4,4),Texture2D.whiteTexture);
                }
                GUI.color=original;
            }
            GUILayout.BeginArea(new Rect(18,18,176,495),GUI.skin.box);
            GUILayout.Label("   AXIS  75    /    RIG");
            GUILayout.Space(6);
            for(int i=0;i<Names.Length;i++){
                GUI.backgroundColor=mode==i?new Color(1,.46f,.15f):Color.white;
                if(GUILayout.Button(Names[i],GUILayout.Height(27)))Select(i);
            }
            GUI.backgroundColor=Color.white;
            overlay=GUILayout.Toggle(overlay," Gelenke");
            if(GUILayout.Button(paused?"Weiter":"Pause"))paused=!paused;
            GUILayout.Label("Kamera");
            angle=GUILayout.HorizontalSlider(angle,-180,180);
            if(mode!=8){
                GUILayout.Label("Tempo "+rate.ToString("0.00")+"×");
                rate=GUILayout.HorizontalSlider(rate,.1f,1.5f);
            }else{
                GUILayout.Label("WASD  ·  Shift  ·  Leertaste\nC Hocke   E / Q Gesten");
                if(GUILayout.Button("Springen"))jumpRequest=true;
            }
            GUILayout.EndArea();
        }
    }
}
