using System.Collections.Generic;
using UnityEngine;
using UnityEditor.SceneManagement;
using Axis75;
using Axis75.Animals;
using Axis75.Gameplay;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Sengine.Editor {
    public static class JumpChecks {
        static void Check(bool ok,string message){
            if(!ok)throw new System.InvalidOperationException(message);
        }
        public static void Run(){
            Check(Application.isBatchMode,"Run in batch mode.");
            EditorSceneManager.OpenScene("Assets/Axis75Impact/Demo/AnimalJumpLab.unity");
            var demo=Object.FindFirstObjectByType<AnimalJumpLab>();
            Check(demo&&demo.dog&&demo.cat&&demo.view&&demo.ground,"Incomplete jump scene");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var grip=TerrainCourse.Traction();
            try{
                int total=0;
                foreach(int hz in new[]{30,60,120})
                    for(int i=0;i<AnimalJumpTrial.Profiles.Length*2;i++)total+=RunSteps(i,hz,false,grip);
                for(int i=0;i<4;i++)total+=RunSteps(i,60,true,grip);
                Refusals(0);Refusals(2);
                Debug.Log($"JUMPS PASS jumps={total}");
            }finally{Object.DestroyImmediate(grip);}
        }
        static int RunSteps(int i,int hz,bool compact,PhysicsMaterial grip){
            var r=AnimalRig.Create(AnimalJumpTrial.Shape(i));
            var face=r.GetComponent<FaceRig>();var coat=r.GetComponent<Groom>();
            coat.automaticLOD=false;coat.SetDetail(1);
            if(compact){
                AnimalJumpTrial.DenseCoat(coat);
                coat.SetDetail(1);
            }
            var ground=AnimalJumpTrial.Course(i,null,grip,compact);
            float rise=compact&&i<2?.17f:AnimalJumpTrial.Rise(i/2);
            float tread=compact?(i<2?.28f:.35f):AnimalJumpTrial.Tread(i/2);
            Physics.SyncTransforms();var lab=new AnimalJumpTrial(r);
            float dt=1f/hz,dy=rise*(i%2==0?1:-1);
            float FloorY(float z)=>Floor(z/tread+.5f)*dy;
            int begins=0,ends=0,seen=0,air=0,samples=0,front=0;
            float y0=0,y1=0,acc=0,low=100,peak=0,slip=0;
            bool firstContact=false;
            float headCorrection=0;
            string label=AnimalJumpTrial.Profiles[i/2]+" "+hz+"Hz "+(dy>0?"up":"down");
            r.JumpStarted+=()=>{begins++;seen=0;firstContact=false;Check(Abs(r.StepRiseMetres-dy)<.0002f,label+" wrong rise");};
            r.Landed+=()=>{ends++;Check(seen==62&&firstContact&&Abs(r.transform.position.y-ends*dy)<.0002f,label+" incomplete jump");};
            var mesh=new Mesh();var vertices=new List<Vector3>(64000);
            void Clearance(SkinnedMeshRenderer part){
                if(!part||!part.enabled)return;
                part.BakeMesh(mesh,true);mesh.GetVertices(vertices);
                var m=part.localToWorldMatrix;
                foreach(var v in vertices){
                    var p=m.MultiplyPoint3x4(v);
                    low=Min(low,p.y-FloorY(p.z));
                }
            }
            int tick=0;
            for(;tick<hz*7&&!lab.Done;tick++){
                lab.Tick(dt);face.Step(dt);coat.Step(dt);
                var stage=r.JumpStage;
                if(r.Jumping)seen|=1<<(int)stage;
                if(stage==AnimalJumpStage.Flight){
                    Check(!r.Grounded&&r.Busy,label+" false ground contact");
                    float y2=r.transform.position.y;
                    if(air>=2)acc=Max(acc,Abs((y2-2*y1+y0)/(dt*dt)-Physics.gravity.y));
                    y0=y1;y1=y2;air++;
                }else air=0;
                if(stage==AnimalJumpStage.Land&&(r.PawPlanted(0)||r.PawPlanted(1))&&
                    !r.PawPlanted(2)&&!r.PawPlanted(3)){front++;firstContact=true;}
                for(int k=0;k<4;k++){
                    var p=r.Paw(k).position;
                    Check(float.IsFinite(p.sqrMagnitude),label+" invalid paw");
                    if(!r.PawPlanted(k))continue;
                    Check(stage!=AnimalJumpStage.Flight,label+" paw locked during flight");
                    slip=Max(slip,Abs(p.y-r.PawRadius-FloorY(p.z)));
                }
                if(compact||tick%(hz/10)==0||lab.Done){
                    r.FinishPose();samples++;
                    Clearance(r.Body);Clearance(coat.Renderer);
                    var skinned=r.Body.bones;
                    for(int j=4;j<=7;j++)
                        headCorrection=Max(headCorrection,Vector3.Distance(r.Joint(j).position,skinned[j].position));
                    peak=Max(peak,r.GetComponent<PawGroundPass>().MaxCoatStretch);
                }
            }
            Debug.Log($"HOPS {label} rise={rise:F3} tread={tread:F3} landed={ends} front={front} seconds={tick*dt:F3} gravityError={acc:F5} meshSamples={samples} min={low:F6} padGap={slip:F6} stretch={peak:F6} head={headCorrection:F6}");
            Check(lab.Done&&begins==3&&ends==3&&r.Grounded&&!r.Busy,label+" stalled");
            Check(headCorrection<.01f,label+" excessive muzzle lift");
            Check(front>=3&&acc<.012f&&low>-.0002f&&slip<.009f&&peak<.001f,label+" contact or flight failed");
            Object.DestroyImmediate(mesh);Object.DestroyImmediate(r.gameObject);Object.DestroyImmediate(ground);
            return ends;
        }
        static void Refusals(int i){
            var r=AnimalRig.Create(AnimalJumpTrial.Shape(i),null,true);
            var root=new GameObject("Step");
            Transform Box(float z,float top,float depth,float height){
                var b=new GameObject("Block").AddComponent<BoxCollider>();
                b.transform.SetParent(root.transform);
                b.transform.position=new Vector3(0,top-height*.5f,z);
                b.size=new Vector3(2,height,depth);
                return b.transform;
            }
            Box(-.29f,0,1,1);
            Physics.SyncTransforms();
            var lab=new AnimalJumpTrial(r);
            r.autoStepJumps=false;
            for(int j=0;j<90;j++)lab.Tick(1f/60);
            void Reject(string reason){
                Physics.SyncTransforms();
                Check(!r.TryJumpStep()&&!r.Jumping,"Unexpected jump at "+reason);
            }
            Reject("open edge");
            var target=Box(.71f,.8f,1,1);
            Reject("wall");
            target.position-=Vector3.up*1.6f;
            Reject("deep drop");
            target.position=new Vector3(0,.02f-.5f,.71f);
            Reject("ordinary curb");
            target.position=new Vector3(0,.137f-.5f,.25f);
            target.localScale=new Vector3(1,1,.08f);
            Reject("narrow tread");
            target.position=new Vector3(0,.137f-.5f,.71f);
            target.localScale=Vector3.one;
            var roof=Box(.37f,.41f,.25f,.03f);
            Reject("low ceiling");
            Object.DestroyImmediate(roof.gameObject);
            Physics.SyncTransforms();
            for(int j=0;j<60;j++)lab.Tick(1f/60);
            Check(!r.Jumping&&lab.Count==0,"Ignored autoStepJumps");
            var host=r.gameObject.AddComponent<BoxCollider>();
            var start=r.transform.position;
            Check(r.TryJumpStep()&&!host.enabled&&!r.TryJumpStep(),"Manual jump or reentry");
            r.Step(.4f);r.CancelJump();
            Check(!r.Busy&&host.enabled&&Vector3.Distance(r.transform.position,start)<.0002f,"Cancel failed");
            Object.DestroyImmediate(r.gameObject);Object.DestroyImmediate(root);
        }
    }
}
