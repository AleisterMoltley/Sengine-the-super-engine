using UnityEngine;
using Axis75.Animals;
using static UnityEngine.Mathf;
namespace Axis75
{
    public sealed partial class Groom
    {
        public const int SalonCount=40;
        public static bool IsSalonStyle(HairStyle cut)=>(uint)((int)cut-4)<SalonCount;
        // Length (cm), bulk, guide compliance and part. Profiles are shared
        // across body types. The original four style IDs remain unchanged.
        static readonly Vector4[] cuts={
            new Vector4(0.8f,.12f,.04f,0f), // BuzzCut
            new Vector4(3f,.32f,.18f,.08f), // CrewCut
            new Vector4(4f,.3f,.22f,0f), // CaesarCrop
            new Vector4(6f,.5f,.39f,-.16f), // TexturedCrop
            new Vector4(7f,.44f,.2f,.64f), // IvyLeague
            new Vector4(9f,.5f,.24f,-.67f), // SidePartFade
            new Vector4(11f,.68f,.36f,.38f), // Quiff
            new Vector4(14f,.85f,.15f,0f), // Pompadour
            new Vector4(12f,.25f,.09f,0f), // SlickUndercut
            new Vector4(9f,.78f,.35f,0f), // FauxHawk
            new Vector4(7f,.55f,.46f,0f), // SpikedTop
            new Vector4(14f,.38f,.71f,.06f), // Curtains
            new Vector4(8f,.67f,.5f,.1f), // CurlyFade
            new Vector4(9f,.85f,.35f,0f), // HighTop
            new Vector4(5f,.4f,.31f,0f), // ShortCoils
            new Vector4(23f,.42f,.82f,.37f), // Mullet
            new Vector4(26f,.49f,.9f,-.28f), // SurferFlow
            new Vector4(32f,.25f,.18f,0f), // ManBun
            new Vector4(26f,.36f,.19f,0f), // TopKnot
            new Vector4(19f,.36f,.22f,0f), // BraidedRows
            new Vector4(7f,.28f,.46f,-.7f), // Pixie
            new Vector4(11f,.35f,.59f,.73f), // SidePixie
            new Vector4(16f,.43f,.73f,-.38f), // Bixie
            new Vector4(20f,.37f,.63f,.05f), // FrenchBob
            new Vector4(24f,.27f,.72f,.17f), // BluntBob
            new Vector4(26f,.35f,.73f,-.47f), // AngledBob
            new Vector4(31f,.28f,.84f,.37f), // LongBob
            new Vector4(29f,.61f,.82f,.06f), // Shag
            new Vector4(38f,.55f,.92f,.1f), // WolfCut
            new Vector4(51f,.47f,.9f,-.21f), // LongLayers
            new Vector4(44f,.47f,.96f,.19f), // BeachWaves
            new Vector4(36f,.67f,.79f,-.35f), // Ringlets
            new Vector4(17f,.83f,.58f,0f), // RoundAfro
            new Vector4(46f,.53f,.9f,0f), // HighPony
            new Vector4(39f,.43f,.83f,0f), // LowPony
            new Vector4(36f,.43f,.95f,0f), // TwinTails
            new Vector4(35f,.39f,.25f,0f), // CrownBun
            new Vector4(31f,.48f,.23f,0f), // DoubleBuns
            new Vector4(52f,.41f,.69f,0f), // LongBraid
            new Vector4(43f,.43f,.75f,0f), // TwinBraids
        };
        public void SetStyle(HairStyle cut){
            if((int)cut<0||(int)cut>=4+SalonCount)throw new System.ArgumentOutOfRangeException(nameof(cut));
            if(GetComponent<AnimalRig>()||!GetComponent<FaceRig>())return;
            style=cut;
            if(!IsSalonStyle(cut)){Rebuild();return;}
            var preset=cuts[(int)cut-4];
            lengthCm=preset.x;volume=preset.y;flexibility=preset.z;part=preset.w;
            Rebuild();
        }
        void HairPalette(){
            ownedTex.Reinitialize(128,64);
            for(int i=0;i<128;i++)for(int j=0;j<64;j++){
                float s=i/127f;
                float streak=.91f+.08f*Sin(74*s+.19f*Sin(j*.25f))+.047f*Cos(146*s)+.06f*Sin(31*s);
                float tone=(.46f+.85f*j/63f)*streak;
                ownedTex.SetPixel(i,j,new Color(tone,tone,tone,1));
            }
            ownedTex.Apply();
            if(ownedMat.HasProperty("_Glossiness"))ownedMat.SetFloat("_Glossiness",.21f);
            if(ownedMat.HasProperty("_Smoothness"))ownedMat.SetFloat("_Smoothness",.21f);
        }

        // Guide roots are fixed on the skull. Five more points on each guide
        // drive skinning. The bind matrices carry rest coordinates for saved looks.
        const int RootSlots=6, Nodes=6;
        Mesh guideMesh;
        Transform[] guideBones;
        Vector3[] rest,current,previous;
        float[] lengths;
        bool guideLive;
        Transform chestJoint;
        Matrix4x4 torsoBind;
        Vector3[] studio;
        BodyProfile wearer;
        bool hasDrape;
        Vector3 lastHead;
        Quaternion lastTurn;
        public int GuideCount=>rest==null?0:rest.Length/Nodes;
        public float MaxStretch {get;private set;}
        // Maximum dynamic tip excursion in rig units. A reset frame has no inertia.
        public float TipMotion {get;private set;}
        void BindGuides(){
            guideLive=false;guideMesh=close;hasDrape=false;
            MaxStretch=TipMotion=0;
            rest=null;guideBones=null;
            if(fur||!layer)return;
            if(!close||close.blendShapeCount!=0){
                if(TryGetComponent<FaceRig>(out var face)&&face.Skin)layer.bones=face.Skin.bones;
                return;
            }
            var bind=close.bindposes;
            int n=bind.Length-RootSlots;
            if(n<0||n%Nodes!=0)return;
            var origins=GetComponent<FaceRig>().Skin.bones;
            chestJoint=origins[3];
            torsoBind=bind[3];
            wearer=GetComponent<BodyProfile>();
            studio=new Vector3[n];
            var bones=new Transform[bind.Length];
            System.Array.Copy(origins,bones,RootSlots);
            guideBones=new Transform[n];
            rest=new Vector3[n];current=new Vector3[n];previous=new Vector3[n];lengths=new float[n];
            // Reuse a single pool when changing styles. These are renderer
            // helpers, kept outside the 75-joint hierarchy.
            var group=layer.transform.Find("Hair guides");
            if(!group){
                group=new GameObject("Hair guides").transform;
                group.SetParent(layer.transform,false);
            }
            for(int i=0;i<n;i++){
                var node=i<group.childCount?group.GetChild(i):new GameObject("Guide "+i).transform;
                if(node.parent!=group)node.SetParent(group,false);
                bones[i+RootSlots]=guideBones[i]=node;
                studio[i]=bind[i+RootSlots].inverse.MultiplyPoint3x4(Vector3.zero);
                rest[i]=bind[5].MultiplyPoint3x4(bind[i+RootSlots].inverse.MultiplyPoint3x4(Vector3.zero));
                if(i%Nodes!=0)lengths[i]=(rest[i]-rest[i-1]).magnitude;
                node.SetPositionAndRotation(anchor.TransformPoint(rest[i]),anchor.rotation);
            }
            layer.bones=bones;
            for(int k=Nodes-1;k<n;k+=Nodes)hasDrape|=studio[k].y<1.589f;
        }
        static Vector3 Outside(Vector3 p,Vector3 c,Vector3 r){
            var v=p-c;
            float d=v.x*v.x/(r.x*r.x)+v.y*v.y/(r.y*r.y)+v.z*v.z/(r.z*r.z);
            if(d>=1||d<1e-8f)return p;
            return c+v/Sqrt(d);
        }
        void StepGuides(float dt){
            if(guideBones==null||!chestJoint)return;
            var origin=anchor.position;
            var rotation=anchor.rotation;
            float scale=Max(.01f,Abs(anchor.lossyScale.x));
            bool pause=!simulate||level==2||dt>.12f||dt<=0||flexibility<=0;
            bool reset=pause||!guideLive||(origin-lastHead).sqrMagnitude>.36f||
                Quaternion.Angle(rotation,lastTurn)>80;
            lastHead=origin;lastTurn=rotation;guideLive=!pause;
            MaxStretch=TipMotion=0;
            int steps=reset?1:Clamp(CeilToInt(dt*100),1,12);
            float h=pause?0:dt/steps;
            float drag=Exp(-h*12);
            float loose=Clamp01(flexibility);
            // Simulate in world space. Keep the shoulder envelope in the
            // animated chest frame, independent of the actor's root pose.
            var world=chestJoint.localToWorldMatrix*torsoBind;
            var torso=world.inverse;
            bool clothed=wearer&&hasDrape&&ReadClothing(torso);
            var axisBack=world.MultiplyVector(Vector3.back).normalized;
            float size=wearer?Clamp01((wearer.weightKg-76)/64):0;
            var inv=Quaternion.Inverse(rotation);
            age+=Min(.1f,Max(0,dt));
            // World-space inertia with per-chain length projection, bend
            // recovery toward the styled shape and a wind envelope.
            for(int k=0;k<rest.Length;k+=Nodes){
                float extent=lengths[k+1]+lengths[k+2]+lengths[k+3]+lengths[k+4]+lengths[k+5];
                float softness=loose*Clamp01(extent*5);
                bool rooted=studio[k+Nodes-1].y>1.635f&&extent<.20f;
                float omega=Lerp(51,11,softness);
                var force=(wind*(1+.16f*Sin(age*3+k*.68f))*.98f+Vector3.down*.68f)*scale;
                bool drape=studio[k+Nodes-1].y<1.589f;
                for(int s=0;s<steps;s++){
                    for(int j=0;j<Nodes;j++){
                        int i=k+j;
                        var target=origin+rotation*(rest[i]*scale);
                        if(drape&&j>0){
                            float fall=SmoothStep(0,1,InverseLerp(1.69f,1.515f,studio[i].y));
                            target=Vector3.Lerp(target,world.MultiplyPoint3x4(studio[i]),.82f*fall);
                        }
                        if(j==0||(reset&&!drape)){current[i]=previous[i]=target;continue;}
                        float u=j/(Nodes-1f);
                        var old=reset?target:current[i];
                        var vel=reset?Vector3.zero:(old-previous[i])*drag;
                        var point=old+vel+(force*softness*u+(target-old)*(omega*omega))*(h*h);
                        var basePoint=current[i-1];
                        float len=lengths[i]*scale;
                        var axis=rotation*(rest[i]-rest[i-1])*scale;
                        var delta=Vector3.Lerp(point-basePoint,axis,1-Exp(-h*(6+42*(1-softness)*(1-u))));
                        point=basePoint+Vector3.ClampMagnitude(delta,len);
                        if(delta.sqrMagnitude>1e-12f)point=basePoint+delta.normalized*len;
                        Vector3 local=inv*(point-origin)/scale;
                        local=Outside(local,new Vector3(0,.132f,-.015f),new Vector3(.085f,.115f,.110f));
                        point=origin+rotation*(local*scale);
                        var body=torso.MultiplyPoint3x4(point);
                        body=Outside(body,new Vector3(0,1.525f,-.014f),new Vector3(.080f,.113f,.083f));
                        body=Outside(body,new Vector3(0,1.345f,-.01f),new Vector3(.263f,.171f,.143f));
                        point=world.MultiplyPoint3x4(body);
                        // Limit wind excursion, then restore exact segment length.
                        point=target+Vector3.ClampMagnitude(point-target,scale*extent*(.025f+.53f*softness)*u);
                        delta=point-basePoint;
                        point=basePoint+(delta.sqrMagnitude<1e-12f?axis:delta.normalized*len);
                        if(drape){
                            // A long section cannot fold back on itself between
                            // the temple and collar when the head turns.
                            var neutral=world.MultiplyVector(studio[i]-studio[i-1]).normalized;
                            var strand=Vector3.RotateTowards(neutral,(point-basePoint).normalized,
                                Lerp(.40f,.69f,u),0);
                            point=basePoint+strand*len;
                            // Move a penetrating segment onto the back of the
                            // shoulders along a circular arc around its parent.
                            // The segment keeps its rest length after contact.
                            body=torso.MultiplyPoint3x4(point);
                            float drop=SmoothStep(0,1,InverseLerp(1.628f,1.502f,body.y));
                            float margin=.050f+.019f*size;
                            float back=.093f+.027f*SmoothStep(0,1,InverseLerp(1.51f,1.39f,body.y))
                                -.029f*SmoothStep(0,1,InverseLerp(.08f,.18f,Abs(body.x)));
                            float limit=Lerp(.09f,-back-margin,drop);
                            if(clothed)limit=ClothLimit(body,limit);
                            if(body.z>limit){
                                float into=Vector3.Dot(point-basePoint,axisBack);
                                float d=Clamp(into+(body.z-limit)*scale,-len,len);
                                var tangent=Vector3.ProjectOnPlane(point-basePoint,axisBack);
                                // Sweep down the shoulder, preserving the length
                                // constraint even when the predicted point is behind it.
                                if(Vector3.Dot(tangent,world.MultiplyVector(Vector3.down))<0)
                                    tangent=world.MultiplyVector(Vector3.down);
                                if(tangent.sqrMagnitude>1e-12f){
                                    point=basePoint+axisBack*d+tangent.normalized*Sqrt(Max(0,len*len-d*d));
                                }
                            }
                        }
                        // Remove normal energy added by the shoulder constraint.
                        previous[i]=reset?point:drape?Vector3.Lerp(old,point,.18f):old;
                        current[i]=point;
                    }
                }
                for(int j=0;j<Nodes;j++){
                    int i=k+j;
                    var turn=rotation;
                    if(j!=0){
                        var segment=current[i]-current[i-1];
                        turn=Quaternion.FromToRotation(rotation*(rest[i]-rest[i-1]),segment)*rotation;
                        // A shared short guide can sit on the other side of the
                        // skull. Do not rotate its locks around a distant pivot.
                        if(rooted)turn=rotation;
                        if(drape)turn=Quaternion.Slerp(turn,world.rotation,
                            .84f*SmoothStep(0,1,InverseLerp(1.675f,1.49f,studio[i].y)));
                        MaxStretch=Max(MaxStretch,Abs(segment.magnitude/scale-lengths[i]));
                    }
                    if(!reset&&j==Nodes-1)TipMotion=Max(TipMotion,(current[i]-origin-rotation*(rest[i]*scale)).magnitude/scale);
                    guideBones[i].SetPositionAndRotation(current[i],turn);
                }
            }
        }
    }
}
