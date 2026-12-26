using UnityEngine;
using Axis75.Animals;
namespace Axis75
{
    [DefaultExecutionOrder(180)]
    public sealed class StudioDemo:MonoBehaviour
    {
        public GameObject[] samples;
        public Camera viewer;
        public int selected;
        public float angle=26;
        public bool closeup;
        Vector2 scroll;
        int motion;
        readonly string[] labels={"Frau","Mann","Hund","Katze"};
        readonly string[] actions={"Stand","Gehen","Laufen","Sprung"};
        readonly string[] gaits={"Stand","Schritt","Trab","Galopp","Nase"};
        public void Choose(int n){
            selected=Mathf.Clamp(n,0,samples.Length-1);
            for(int i=0;i<samples.Length;i++)samples[i].SetActive(i==selected);
            motion=0;
        }
        void Start()=>Choose(selected);
        public void Frame(){
            var go=samples[selected];
            var animal=go.GetComponent<AnimalRig>();
            var rig=go.GetComponent<AxisRig>();
            var head=animal?animal.Joint(6):rig.Joint(5);
            float scale=animal?animal.Frame.unit:go.transform.localScale.y;
            float size=animal?2.08f:2.17f;
            Vector3 at=go.transform.position+Vector3.up*(animal?.7f:.897f)*scale;
            if(closeup){
                at=head.position+(animal?head.forward*.074f:Vector3.up*.067f)*scale;
                size=animal?.865f:.48f;
            }
            float radius=size*scale/(2*Mathf.Tan(viewer.fieldOfView*Mathf.Deg2Rad*.5f));
            var pos=at+Quaternion.Euler(-7,angle,0)*Vector3.forward*radius;
            viewer.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(at-pos));
            viewer.rect=new Rect(.225f,0,.775f,1);
        }
        void LateUpdate()=>Frame();
        float Slider(string title,float v,float lo,float hi){
            GUILayout.Label(title+"   "+v.ToString("0.##"));
            return GUILayout.HorizontalSlider(v,lo,hi);
        }
        void OnGUI(){
            GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1420f,Screen.height/850f,1));
            GUILayout.BeginArea(new Rect(13,16,292,814),GUI.skin.box);
            scroll=GUILayout.BeginScrollView(scroll);
            GUILayout.Label("AXIS 75    /    STUDIO");
            int index=GUILayout.Toolbar(selected,labels);
            if(index!=selected)Choose(index);
            var go=samples[selected];
            var rig=go.GetComponent<AxisRig>();
            var animal=go.GetComponent<AnimalRig>();
            var face=go.GetComponent<FaceRig>();var coat=go.GetComponent<Groom>();
            GUILayout.Space(10);
            if(animal){
                motion=GUILayout.Toolbar(motion,gaits);animal.gait=(AnimalGait)motion;
                animal.tempo=Slider("Tempo",animal.tempo,.3f,1.8f);
                animal.wag=Slider("Schweif",animal.wag,0,1);
            }else{
                motion=GUILayout.Toolbar(motion,actions);
                rig.speed=motion==1?1.4f:motion==2?3.8f:0;
                if(motion==3&&!rig.Jumping&&Event.current.type==EventType.Repaint)rig.Jump();
                var body=go.GetComponent<BodyProfile>();
                body.heightCm=Slider("Größe (cm)",body.heightCm,140,215);
                body.weightKg=Slider("Gewicht (kg)",body.weightKg,40,175);
                body.muscle=Slider("Muskulatur",body.muscle,0,1);
                if(body.bodyType==BodyType.Female){
                    body.bust=Slider("Brust",body.bust,0,1);
                    body.simulate=GUILayout.Toggle(body.simulate,"Sekundärbewegung");
                }
                body.glutes=Slider("Gesäß",body.glutes,0,1);
            }
            GUILayout.Space(10);angle=Slider("Kamera",angle,-180,180);
            closeup=GUILayout.Toggle(closeup,"Gesicht");
            face.yaw=Slider("Blick",face.yaw,-24,24);
            face.open=Slider("Kiefer",face.open,0,1);
            face.smile=Slider("Mundwinkel",face.smile,0,1);
            face.blinkLeft=face.blinkRight=Slider("Lider",face.blinkLeft,0,1);
            GUILayout.Space(10);
            if(!animal){
                GUILayout.BeginHorizontal();
                int first=4+(go.GetComponent<BodyProfile>().bodyType==BodyType.Female?20:0);
                if(GUILayout.Button("‹",GUILayout.Width(34)))coat.SetStyle((HairStyle)(Groom.IsSalonStyle(coat.style)
                    ?4+((int)coat.style-5+Groom.SalonCount)%Groom.SalonCount:first+19));
                GUILayout.Label(coat.style.ToString(),GUILayout.Width(190));
                if(GUILayout.Button("›",GUILayout.Width(34)))coat.SetStyle((HairStyle)(Groom.IsSalonStyle(coat.style)
                    ?4+((int)coat.style-3)%Groom.SalonCount:first));
                GUILayout.EndHorizontal();
                if(!Groom.IsSalonStyle(coat.style))
                    coat.style=(HairStyle)GUILayout.Toolbar((int)coat.style,new[]{"Glatt","Wellen","Locken","Zurück"});
                else if(GUILayout.Button("Klassische Frisuren")){coat.style=HairStyle.Straight;coat.Rebuild();}
            }
            coat.lengthCm=Slider(animal?"Fell (cm)":"Haare (cm)",coat.lengthCm,0,animal?14:65);
            coat.wind=new Vector3(Slider("Wind",coat.wind.x,-2,2),0,0);
            if(GUILayout.Button("Frisur oder Fell übernehmen"))coat.Rebuild();
            GUILayout.EndScrollView();GUILayout.EndArea();
        }
    }
}
