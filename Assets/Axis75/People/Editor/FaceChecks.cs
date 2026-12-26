using System;
using System.Collections.Generic;
using Axis75;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Sengine.Editor
{
    public static class FaceChecks {
        static void Require(bool ok,string message){
            if(!ok)throw new InvalidOperationException(message);
        }
        static int CheckHeadForms(FaceRig face,Mesh result,List<Vector3> v){
            var sk=face.Skin;
            var signatures=new List<Vector3[]>();
            int count=0;
            const int lip=21312+12*65+32,lid=29650+1635+24;
            face.performanceWeight=face.dialogue=0;
            face.viseme=SpeechShape.Rest;face.ResetMotion();
            var frame=face.transform.worldToLocalMatrix*sk.transform.localToWorldMatrix*
                Matrix4x4.Scale(Vector3.one/sk.transform.lossyScale.x);
            Vector3 Point(int index)=>frame.MultiplyPoint3x4(v[index]);
            void Read(){
                sk.BakeMesh(result);result.GetVertices(v);
                foreach(var p in v)Require(float.IsFinite(p.sqrMagnitude),"Non-finite head");
            }
            foreach(HeadForm h in Enum.GetValues(typeof(HeadForm))){
                face.SetHead(h);
                foreach(Expression e in Enum.GetValues(typeof(Expression))){
                    face.SampleExpression(e,e==Expression.Scream?.41f:.54f);Read();count++;
                    if(e==Expression.Neutral){
                        var sample=new Vector3[250];
                        for(int i=0;i<sample.Length;i++)sample[i]=Point(72+44*i);
                        foreach(var previous in signatures){
                            float diff=0;
                            for(int i=0;i<sample.Length;i++)
                                diff=Mathf.Max(diff,(sample[i]-previous[i]).sqrMagnitude);
                            Require(diff>1e-6f,"Indistinguishable head "+h);
                        }
                        signatures.Add(sample);
                        Require(Point(lip).y<=Point(lip+1430).y,"Open lips at rest "+h);
                    }
                    if(e==Expression.Scream)Require(Point(lip).y-Point(lip+1430).y>.04f,"Restricted scream "+h);
                    if(e==Expression.Blink)foreach(int side in new[]{0,4971})
                        Require(Point(lid+side).y-Point(lid+side+833).y<.0005f,"Incomplete blink "+h);
                    if(e==Expression.TongueOut)Require(Point(29649).z>Point(lip).z+.008f,"Blocked tongue "+h);
                    if(e==Expression.TongueLeft||e==Expression.TongueRight){
                        float side=e==Expression.TongueLeft?-1:1;
                        Require(side*Point(29649).x>.016f,"Tongue direction "+h);
                    }
                    if(e==Expression.LipLick){
                        float x=Point(29649).x;
                        face.SampleExpression(e,.41f);Read();
                        Require(Point(29649).x<x-.010f,"Lip sweep left "+h);
                        face.SampleExpression(e,.64f);Read();
                        Require(Point(29649).x>x+.009f,"Lip sweep right "+h);
                    }
                }
                face.dialogue=1;face.SampleExpression(Expression.Contentment,.54f);
                foreach(SpeechShape speech in Enum.GetValues(typeof(SpeechShape))){
                    face.viseme=speech;
                    for(int i=0;i<16;i++)face.Step(.015f);
                    Read();
                    float gap=Point(lip).y-Point(lip+1430).y;
                    if(speech==SpeechShape.MBP)Require(gap<.0002f,"Broken seal "+h);
                    if(speech==SpeechShape.AA)Require(gap>.004f&&gap<.011f,"Dialogue aperture "+h);
                }
                face.dialogue=0;face.viseme=SpeechShape.Rest;face.ResetMotion();
            }
            Require(signatures.Count>=31,"Missing head forms");
            face.SetHead(HeadForm.LongOval);
            face.secondHead=HeadForm.WideRound;
            face.SampleExpression(Expression.Neutral,0);Read();
            int id=144*13+108;
            Vector3 start=Point(id);
            face.headMix=1;face.Step(0);Read();Vector3 end=Point(id);
            face.headMix=.5f;face.Step(0);Read();
            Require((start-end).magnitude>.003f&&
                (Point(id)-(start+end)*.5f).magnitude<.0001f,"Invalid head blend");
            return count;
        }
        static void CheckActor(string sex,UnityEngine.SceneManagement.Scene scene){
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Axis75Impact/Prefabs/Axis_"+sex+"_Impact.prefab");
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            var mesh=new Mesh();
            try{
                var a=obj.GetComponent<FaceRig>();
                var rig=obj.GetComponent<AxisRig>();
                rig.ResetPose();
                Require(a&&a.IsHuman&&a.Skin,"Missing human face");
                var sk=a.Skin;
                var src=sk.sharedMesh;
                Require(src.vertexCount==42644&&src.blendShapeCount==82,"Unexpected face layout");
                a.automatic=false;a.saccades=false;a.autoblink=false;
                a.ResetMotion();
                var points=new List<Vector3>(src.vertexCount);
                // Compare built-in profiles with identical pose and scale.
                a.SampleExpression(Expression.Neutral,0);
                float soft=a.softness;
                Vector3 Dimensions(float weight){
                    a.softness=weight;a.Step(0);
                    sk.BakeMesh(mesh);mesh.GetVertices(points);
                    float scale=sk.transform.lossyScale.x;
                    return new Vector3(points[31*144+108].x-points[31*144+36].x,
                        points[72].y,points[65*144+72].z)/scale;
                }
                var change=Dimensions(1)-Dimensions(0);
                Require(change.x<-.012f&&change.y>.005f&&change.z<-.003f,"Soft profile lost");
                a.softness=soft;
                a.screamEyeRecovery=0;a.SampleExpression(Expression.Scream,.46f);
                float squint=a.CurrentPose.eyeL;
                a.screamEyeRecovery=1;a.SampleExpression(Expression.Scream,.46f);
                Require(squint<-.6f&&a.CurrentPose.eyeL>-.18f,"Scream eye recovery lost");
                a.screamEyeRecovery=0;a.ResetMotion();
                var neutral=new float[src.blendShapeCount];
                a.SampleExpression(Expression.Neutral,0);
                for(int c=0;c<neutral.Length;c++)neutral[c]=sk.GetBlendShapeWeight(c);
                int poses=0,bakes=0;
                foreach(Expression e in Enum.GetValues(typeof(Expression))){
                    float peak=0;
                    for(int i=0;i<=100;i++){
                        a.SampleExpression(e,i/100f);
                        for(int c=0;c<neutral.Length;c++){
                            float v=sk.GetBlendShapeWeight(c);
                            Require(float.IsFinite(v)&&v>=0&&v<=100.001f,"Invalid blend shape");
                            if(i==0||i==100)Require(Mathf.Abs(v-neutral[c])<.001f,"Non-neutral endpoint");
                            peak=Mathf.Max(peak,Mathf.Abs(v-neutral[c]));
                        }
                        float jaw=Quaternion.Angle(Quaternion.identity,rig.Joint(6).localRotation);
                        Require(float.IsFinite(jaw)&&jaw<(e==Expression.Scream?26.5f:23f),"Invalid jaw");
                        if(i%25==0||i==54){
                            sk.BakeMesh(mesh);mesh.GetVertices(points);bakes++;
                            foreach(var p in points)Require(float.IsFinite(p.sqrMagnitude),"Non-finite face");
                            if(i==54){
                                var local=obj.transform.worldToLocalMatrix*sk.transform.localToWorldMatrix*
                                    Matrix4x4.Scale(Vector3.one/sk.transform.lossyScale.x);
                                Vector3 Point(int index)=>local.MultiplyPoint3x4(points[index]);
                                int lip=21312+12*65+32;
                                if(e==Expression.Scream)Require(Point(lip).y-Point(lip+22*65).y>.024f,"Mouth too small");
                                if(e==Expression.TongueOut)Require(Point(29649).z>Point(lip).z+.008f,"Tongue inside mouth");
                                if(e==Expression.Blink){
                                    int lid=29650+1635+24;
                                    foreach(int side in new[]{0,4971})
                                        Require(Point(lid+side).y-Point(lid+side+833).y<.0005f,"Blink gap");
                                }
                            }
                        }
                        poses++;
                    }
                    Require(e==Expression.Neutral||peak>1,"Empty expression "+e);
                }
                a.PlayExpression(Expression.Joy,1,1,true);
                for(int i=0;i<80;i++)a.Step(1f/60);
                Require(a.CurrentPose.cornerL>.6f,"Hold lost");
                a.PlayExpression(Expression.Sadness,1);
                a.Step(0);
                Require(a.CurrentPose.cornerL>.6f,"Cut on transition");
                for(int i=0;i<32;i++)a.Step(1f/60);
                Require(a.CurrentPose.cornerL<-.5f,"Transition failed");
                a.SampleExpression(Expression.Joy,1);
                a.performance=FacePose.FromTracking(new Vector2(3,-2),new Vector2(1,2),
                    new Vector2(-1,1),new Vector2(2,-1),4,8,2);
                a.performanceWeight=1;a.Step(0);
                Require(a.CurrentPose.innerL>0&&a.CurrentPose.innerR<0&&a.CurrentPose.open>0,"Capture channels");
                a.performanceWeight=0;a.dialogue=0;
                a.PlayExpression(Expression.Joy,1,1,true);
                foreach(SpeechShape v in Enum.GetValues(typeof(SpeechShape))){
                    a.viseme=v;
                    for(int i=0;i<18;i++)a.Step(1f/60);
                    var angle=Quaternion.Angle(rig.Joint(6).localRotation,Quaternion.identity);
                    if(v==SpeechShape.MBP)Require(angle<.2f,"Lips did not close");
                    if(v==SpeechShape.AA)Require(angle>17,"Vowel did not open");
                }
                a.ResetMotion();a.dialogue=1;
                // After 42 ms, a live vowel should be at least 88% open
                // and an ensuing bilabial should shut within the next 60 ms.
                a.viseme=SpeechShape.AA;
                for(int j=0;j<5;j++)a.Step(1f/120);
                var attack=Quaternion.Angle(rig.Joint(6).localRotation,Quaternion.identity);
                for(int j=0;j<24;j++)a.Step(1f/120);
                var plateau=Quaternion.Angle(rig.Joint(6).localRotation,Quaternion.identity);
                Require(plateau>7&&attack>=plateau*.88f&&attack<=plateau,"Weak live vowel onset");
                a.viseme=SpeechShape.MBP;
                for(int j=0;j<7;j++)a.Step(1f/120);
                Require(Quaternion.Angle(rig.Joint(6).localRotation,Quaternion.identity)<.2f,"Live bilabial");
                a.ResetMotion();a.dialogue=1;
                a.PlaySpeech(new[]{new SpeechCue(0,SpeechShape.MBP),
                    new SpeechCue(.2f,SpeechShape.AA),new SpeechCue(.47f,SpeechShape.Rest)});
                a.SeekSpeech(.31f);a.Step(0);
                var opening=rig.Joint(6).localRotation;
                Require(Quaternion.Angle(opening,Quaternion.identity)>6,"Timed vowel");
                a.SeekSpeech(.075f);a.Step(.025f);
                Require(Quaternion.Angle(rig.Joint(6).localRotation,Quaternion.identity)<.2f,"Timed closure");
                a.SeekSpeech(.31f);a.Step(.01f);
                Require(Quaternion.Angle(opening,rig.Joint(6).localRotation)<.1f,"Non-repeatable speech");
                a.PlaySpeech(new[]{new SpeechCue(0,SpeechShape.AA),new SpeechCue(.2f,SpeechShape.MBP),
                    new SpeechCue(.26f,SpeechShape.AA),new SpeechCue(.5f,SpeechShape.Rest)});
                a.SeekSpeech(.19f);a.Step(0);
                Require(Quaternion.Angle(rig.Joint(6).localRotation,Quaternion.identity)<.2f,"Short bilabial");
                a.PlaySpeech(new[]{new SpeechCue(0,SpeechShape.Rest),new SpeechCue(.3f,SpeechShape.AA),
                    new SpeechCue(.46f,SpeechShape.Rest)});
                float JawAt(float t){
                    a.SeekSpeech(t);a.Step(0);
                    return Quaternion.Angle(rig.Joint(6).localRotation,Quaternion.identity);
                }
                float onset=JawAt(.30f),early=JawAt(.33f),crest=JawAt(.38f);
                Require(onset<early&&crest>early+.5f&&crest>JawAt(.43f),"Premature AA peak");
                // Sustained AA after a stop should crest later than after a pause.
                float CrestTime(SpeechShape prior,float span){
                    a.PlaySpeech(new[]{new SpeechCue(0,prior),new SpeechCue(.30f,SpeechShape.AA),
                        new SpeechCue(.30f+span,SpeechShape.Rest)});
                    float best=-1,at=0;
                    for(int i=0;i<Mathf.RoundToInt(span*200);i++){
                        float dt=i*.005f,angle=JawAt(.30f+dt);
                        if(angle>best){best=angle;at=dt;}
                    }
                    return at;
                }
                float pause=CrestTime(SpeechShape.Rest,.32f),stop=CrestTime(SpeechShape.MBP,.32f);
                Require(stop>pause+.005f&&pause>CrestTime(SpeechShape.Rest,.085f)+.025f,"AA timing lost context");
                var cues=new[]{new SpeechCue(0,SpeechShape.AA),new SpeechCue(.06f,SpeechShape.Rest)};
                var recorded=new[]{0f,.16f,.19f,.44f,.13f,.01f};
                a.PlaySpeech(cues,recorded,100);
                for(int i=0;i<5;i++){
                    float lo=22*recorded[i],hi=22*recorded[i+1];
                    Require(Mathf.Abs(JawAt(i*.01f)-lo)<.07f,"Jaw sample drift");
                    for(int j=1;j<10;j++){
                        float q=JawAt((i*10+j)*.001f);
                        Require(q>=Mathf.Min(lo,hi)-.07f&&q<=Mathf.Max(lo,hi)+.07f,"Jaw overshoot");
                    }
                }
                Require(JawAt(.18f)<.1f&&JawAt(.03f)>9.6f,"Recorded jaw seeking");
                a.PlaySpeech(new[]{new SpeechCue(0,SpeechShape.MBP),new SpeechCue(.06f,SpeechShape.Rest)},
                    new[]{.7f,.7f,.7f,.7f,.7f,.7f},100);
                JawAt(.03f);
                sk.BakeMesh(mesh);mesh.GetVertices(points);
                Require(points[22124].y-points[23554].y<.0002f,"Jaw capture broke the lip seal");
                a.PlaySpeech(cues);
                Require(JawAt(0)>.5f,"Old recording still active");
                foreach(var bad in new[]{new float[2],new[]{0f,0,0,float.NaN,0,0},new[]{0f,1.1f,0,0,0,0}}){
                    bool rejected=false;
                    try{a.PlaySpeech(cues,bad,100);}catch(ArgumentException){rejected=true;}
                    Require(rejected,"Invalid recorded opening");
                }
                a.StopSpeech();
                bool invalid=false;
                try{a.PlaySpeech(new[]{new SpeechCue(.3f,SpeechShape.OH),new SpeechCue(.1f,SpeechShape.Rest)});}
                catch(ArgumentException){invalid=true;}
                Require(invalid,"Invalid speech line accepted");
                int heads=CheckHeadForms(a,mesh,points);
                Debug.Log($"FACE PASS {sex} {poses} poses {bakes} baked meshes, {heads} head/expression combinations");
            }finally{
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(obj);
            }
        }

        [MenuItem("Tools/Sengine/Check human faces")]
        public static void Run(){
            var scene=EditorSceneManager.NewPreviewScene();
            try{
                CheckActor("Male",scene);CheckActor("Female",scene);
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
