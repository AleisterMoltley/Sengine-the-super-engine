using UnityEngine;
using System.Collections.Generic;
using Axis75.Animals;
using static UnityEngine.Mathf;

namespace Axis75
{
    public enum HairStyle { Straight, Wavy, Curly, SweptBack,
        BuzzCut, CrewCut, CaesarCrop, TexturedCrop, IvyLeague,
        SidePartFade, Quiff, Pompadour, SlickUndercut, FauxHawk,
        SpikedTop, Curtains, CurlyFade, HighTop, ShortCoils,
        Mullet, SurferFlow, ManBun, TopKnot, BraidedRows,
        Pixie, SidePixie, Bixie, FrenchBob, BluntBob,
        AngledBob, LongBob, Shag, WolfCut, LongLayers,
        BeachWaves, Ringlets, RoundAfro, HighPony, LowPony,
        TwinTails, CrownBun, DoubleBuns, LongBraid, TwinBraids
    }
    /// <summary>Skin-bound locks. Build on a customization change, integrate guide motion after the pose.</summary>
    [DefaultExecutionOrder(145),DisallowMultipleComponent]
    public sealed partial class Groom : MonoBehaviour
    {
        public HairStyle style;
        [Min(0),Tooltip("Human 0–65 cm, coat 0–14 cm. Zero hides the entire layer.")] public float lengthCm=11;
        [Range(.1f,1.5f)] public float density=.9f;
        [Range(0,1)] public float volume=.45f;
        [Range(-1,1)] public float part=.13f;
        public Color hairColor=new Color(.27f,.15f,.092f);
        [Range(1,9999)] public int seed=927;
        [Header("Motion")]
        public bool simulate=true;
        [Range(0,1.5f)] public float flexibility=.83f;
        public Vector3 wind;
        [Header("Level of detail")]
        public Camera observer;
        public bool automaticLOD=true;
        [Min(.1f)] public float detailDistance=5;
        [SerializeField,HideInInspector] Mesh close,medium;
        [SerializeField,HideInInspector] SkinnedMeshRenderer layer;
        [SerializeField,HideInInspector] Transform anchor;
        [SerializeField,HideInInspector] bool fur;
        [SerializeField,HideInInspector] float builtLength;
        public Mesh NearMesh=>close;
        public Mesh MidMesh=>medium;
        public SkinnedMeshRenderer Renderer=>layer;
        [System.Serializable]
        sealed class Look
        {
            public string title;
            public Mesh source,near,mid;
            public Material material;
            public HairStyle style;
            public float length,density,volume,part,flex;
            public Color color;
            public int seed;
        }
        [SerializeField,HideInInspector] List<Look> looks=new List<Look>();
        public int VariantCount=>looks.Count;
        public string VariantName(int index)=>looks[index].title;
        public void RemoveVariant(int index)=>looks.RemoveAt(index);
        Mesh Source(){
            var rig=GetComponent<AnimalRig>();
            return rig?rig.Body.sharedMesh:GetComponent<FaceRig>().Skin.sharedMesh;
        }
        // Only store assets saved by the editor. Runtime-created resources are owned by this component.
        public bool StoreVariant(string title){
            if(!layer||ownedA||ownedB||ownedMat||!layer.sharedMaterial)return false;
            looks.Add(new Look{title=title,source=Source(),near=close,mid=medium,material=layer.sharedMaterial,
                style=style,flex=flexibility,length=builtLength*100,density=density,volume=volume,part=part,color=hairColor,seed=seed});
            return true;
        }
        public bool UseVariant(int index){
            if(index<0||index>=looks.Count||!layer)return false;
            if(fur&&TryGetComponent<PawGroundPass>(out var pass))pass.Release();
            var saved=looks[index];if(saved.source!=Source()||!saved.material)return false;
            ReleaseOwned();
            close=saved.near;medium=saved.mid;layer.sharedMaterial=saved.material;
            lengthCm=saved.length;style=saved.style;density=saved.density;volume=saved.volume;
            if(IsSalonStyle(style))flexibility=saved.flex;
            hairColor=saved.color;seed=saved.seed;part=saved.part;builtLength=lengthCm*.01f;
            frames=0;speed=offset=Vector3.zero;SetDetail(level);
            BindGuides();
            if(close&&close.blendShapeCount>=4)for(int i=0;i<4;i++)layer.SetBlendShapeWeight(i,0);
            return true;
        }
        Mesh ownedA,ownedB;
        Material ownedMat;
        Texture2D ownedTex;
        Vector3 prev,velocity,offset,speed;
        int frames,level;
        float age,check;
        public void RetainAssets(){ownedA=null;ownedB=null;ownedMat=null;ownedTex=null;}
        static void Free(Object o){if(o){if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);}}
        void OnDestroy(){ReleaseOwned();Free(garmentPose);}
        void ReleaseOwned(){Free(ownedA);Free(ownedB);Free(ownedMat);Free(ownedTex);RetainAssets();}
        // Earlier studio prefabs contain the procedural ingredients and
        // four wind shapes but lack the root bindings. Upgrade only saved
        // generated variants, leaving arbitrary custom renderers untouched.
        internal void EnsureCoatGuides(){
            if(!fur||!close||!medium||!layer||!layer.enabled||ownedA||
                close.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord2)||
                close.blendShapeCount!=4||close.GetBlendShapeName(0)!="Left"||
                close.GetBlendShapeName(3)!="Back")return;
            foreach(var look in looks){
                if(look.near!=close||look.mid!=medium)continue;
                int lod=level;
                var material=layer.sharedMaterial;
                Rebuild();SetDetail(lod);layer.sharedMaterial=material;
                break;
            }
        }
        public void SetLength(float cm){lengthCm=cm;Rebuild();}
        public void Rebuild(){
            var animal=GetComponent<AnimalRig>();fur=animal;
            if(fur&&TryGetComponent<PawGroundPass>(out var pass))pass.Release();
            var skin=fur?animal.Body:GetComponent<FaceRig>()?.Skin;
            if(!skin||!skin.sharedMesh)return;
            anchor=skin.bones[fur?3:5];
            lengthCm=Clamp(lengthCm,0,fur?14:65);builtLength=lengthCm*.01f;
            if(!layer){
                layer=new GameObject(fur?"Fur":"Hair").AddComponent<SkinnedMeshRenderer>();
                layer.transform.SetParent(transform,false);
            }
            ReleaseOwned();
            layer.bones=skin.bones;layer.rootBone=skin.rootBone;layer.localBounds=skin.localBounds;
            layer.quality=SkinQuality.Bone4;
            if(!fur){
                ownedMat=new Material(skin.sharedMaterial){name="Hair",color=hairColor};
                ownedTex=new Texture2D(32,2,TextureFormat.RGBA32,false){name="Hair tones",wrapMode=TextureWrapMode.Clamp};
                for(int i=0;i<32;i++)for(int j=0;j<2;j++)ownedTex.SetPixel(i,j,Color.white*(.47f+.53f*i/31));
                ownedTex.Apply();ownedMat.mainTexture=ownedTex;layer.sharedMaterial=ownedMat;
            }else layer.sharedMaterial=skin.sharedMaterial;
            if(!fur&&IsSalonStyle(style)&&builtLength>0){
                HairPalette();
                var cut=new HairBuilder(this,skin.sharedMesh);
                close=ownedA=cut.Build(false);
                medium=ownedB=cut.Build(true);
                layer.localBounds=new Bounds(new Vector3(0,1.58f,0),new Vector3(1.4f,1.65f,1.6f));
            }else{
                var builder=new Locks(this,skin.sharedMesh,fur?animal.Frame:null);
                close=ownedA=builtLength>0?builder.Build(false):null;
                medium=ownedB=builtLength>0?builder.Build(true):null;
            }
            BindGuides();
            level=0;frames=0;speed=offset=Vector3.zero;SetDetail(0);
        }
        public void SetDetail(int lod){
            if(!layer)return;
            level=Clamp(lod,0,2);
            layer.enabled=close&&!(fur&&level==2);
            var mesh=level==0?close:medium;
            if(layer.sharedMesh!=mesh)layer.sharedMesh=mesh;
        }
        void LateUpdate(){
            float dt=Time.deltaTime;
            if(automaticLOD&&(check-=dt)<=0){
                check=.19f;
                var cam=observer?observer:Camera.main;
                if(cam){
                    float ratio=(transform.position-cam.transform.position).magnitude/Max(.1f,detailDistance);
                    float a=level==0?1.08f:.92f,b=level==2?2.16f:2.46f;
                    int next=ratio<a?0:ratio<b?1:2;
                    if(next!=level)SetDetail(next);
                }
            }
            Step(dt);
        }
        public void Step(float dt){
            if(!layer||!anchor||!close||!layer.enabled){frames=0;guideLive=false;return;}
            if(!fur&&close.blendShapeCount==0){
                if(guideMesh!=close||guideBones==null)BindGuides();
                StepGuides(dt);return;
            }
            if(level==2||!simulate||dt>.12f){
                if(frames!=0){for(int i=0;i<4;i++)layer.SetBlendShapeWeight(i,0);}
                frames=0;speed=offset=Vector3.zero;return;
            }
            if(dt<.00001f)return;
            age+=dt;
            Vector3 p=anchor.TransformPoint(fur?new Vector3(0,.08f,-.04f):new Vector3(0,.128f,-.085f));
            var v=(p-prev)/dt;
            var a=anchor.InverseTransformDirection((velocity-v)/dt);
            bool cut=frames<2||(p-prev).sqrMagnitude>.36f;
            prev=p;velocity=v;frames=Min(frames+1,3);
            float len=Clamp01(builtLength/(fur?.11f:.49f));
            float omega=Lerp(34,12,Sqrt(len));
            var breeze=anchor.InverseTransformDirection(wind)*(.33f+.085f*Sin(age*3.1f)+.04f*Cos(age*5.7f));
            var down=anchor.InverseTransformDirection(Vector3.down);
            var target=Vector3.ClampMagnitude((cut?Vector3.zero:new Vector3(a.x+.18f*a.y,0,a.z-.34f*a.y)*.048f)+breeze+.64f*down,1);
            target.y=0;target*=flexibility;
            int steps=CeilToInt(dt*150);float h=dt/steps;
            for(int i=0;i<steps;i++){
                speed+=((target-offset)*omega*omega-speed*(1.22f*omega))*h;
                offset=Vector3.ClampMagnitude(offset+speed*h,1);
            }
            layer.SetBlendShapeWeight(0,100*Max(0,offset.x));layer.SetBlendShapeWeight(1,100*Max(0,-offset.x));
            layer.SetBlendShapeWeight(2,100*Max(0,offset.z));layer.SetBlendShapeWeight(3,100*Max(0,-offset.z));
        }
        // Mesh channels 1 and 2 hold the parent triangle, its barycentric
        // coordinates and the guide mobility on generated coat strips.
        sealed class Locks
        {
            readonly Groom g;
            readonly Mesh source;
            readonly AnimalFrame f;
            readonly List<Vector3> v=new(),norm=new();
            readonly List<Vector2> uv=new();
            readonly List<BoneWeight> bw=new();
            readonly List<int> tri=new();
            readonly List<float> mobility=new();
            readonly List<Vector4> surface=new(),binding=new();
            System.Random rng;
            float R()=>(float)rng.NextDouble();
            float S()=>2*R()-1;
            public Locks(Groom s,Mesh m,AnimalFrame frame){g=s;source=m;f=frame;}
            int Push(Vector3 p,Vector3 n,Vector2 color,BoneWeight b,float motion=0){
                int k=v.Count;v.Add(p);norm.Add(n.normalized);uv.Add(color);bw.Add(b);mobility.Add(motion);return k;
            }
            void Quad(int a,int b,int c,int d){
                if(Vector3.Dot(Vector3.Cross(v[b]-v[a],v[c]-v[a]),norm[a])<0)(b,c)=(c,b);
                tri.Add(a);tri.Add(b);tri.Add(c);tri.Add(b);tri.Add(d);tri.Add(c);
            }
            public Mesh Build(bool low){
                v.Clear();norm.Clear();uv.Clear();bw.Clear();tri.Clear();mobility.Clear();surface.Clear();binding.Clear();
                rng=new System.Random(g.seed);
                if(f==null)Hair(low);else Coat(low);
                var mesh=new Mesh{name=(f==null?"Hair":"Fur")+(low?"_Mid":"_Near")};
                if(v.Count>65534)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(v);mesh.SetNormals(norm);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
                if(f!=null){mesh.SetUVs(1,surface);mesh.SetUVs(2,binding);}
                mesh.bindposes=source.bindposes;mesh.boneWeights=bw.ToArray();
                var delta=new Vector3[v.Count];
                for(int j=0;j<4;j++){
                    var d=(j<2?Vector3.right:Vector3.forward)*(j%2==0?1:-1);
                    for(int i=0;i<v.Count;i++)delta[i]=mobility[i]*(d+Vector3.up*(j<2?.13f:.19f));
                    mesh.AddBlendShapeFrame(new[]{"Left","Right","Forward","Back"}[j],100,delta,null,null);
                }
                mesh.RecalculateBounds();return mesh;
            }
            static Vector3 Normal(float angle,float t)=>new Vector3(Sin(angle)*Sin(t),Cos(t),Cos(angle)*Sin(t));
            ScalpSurface scalp;
            float Line(float angle)=>scalp.Hairline(angle);
            void Hair(bool low){
                float length=g.builtLength,bulk=Min(.023f,length*.43f)*g.volume;
                scalp??=new ScalpSurface(g,source);

                var skin=new BoneWeight{weight0=1,boneIndex0=5};
                int cols=low?42:90,rows=low?11:21;
                for(int i=0;i<=rows;i++)for(int j=0;j<cols;j++){
                    float a=j*2*PI/cols;var n=Normal(a,Line(a)*i/rows);
                    float h=Lerp(1.6f+bulk*500,-1.6f,SmoothStep(0,1,InverseLerp(.82f,1,i/(float)rows)));
                    int k=Push(scalp.Point(n,h)*.001f,n,new Vector2(.27f,.5f),skin);
                    int next=j==cols-1?k-j:k+1;
                    if(i>0&&j>0)Quad(k-1-cols,k-cols,k-1,k);
                    if(i>0&&j==cols-1)Quad(k-cols,next-cols,k,next);
                }
                int count=RoundToInt(g.density*(low?125:615));
                int parts=low?6:Clamp(CeilToInt(7+length*19),7,20);
                for(int j=0;j<count;j++){
                    float a=PI*S(),limit=Line(a),start=(limit-.05f)*Pow(R(),.85f),shade=.36f+.62f*R();
                    float extent=length*(.77f+.32f*R()),phase=R()*2*PI;
                    float thick=(low?.013f:.0052f)*(.48f+.73f*R());
                    float curl=g.style==HairStyle.Wavy?.008f:g.style==HairStyle.Curly?.012f:.0018f;
                    float freq=g.style==HairStyle.Curly?123:58;
                    float sector=Sign(a-g.part*.85f);
                    float shortCut=SmoothStep(0,1,InverseLerp(.16f,.07f,length));
                    for(int i=0;i<=parts;i++){
                        float t=(float)i/parts,arc=extent*t;
                        float sweep=SmoothStep(0,1,Min(1,arc/.205f));
                        float theta=Lerp(a,sector*PI,(g.style==HairStyle.SweptBack?.91f:.59f)*sweep);
                        float turn=Min(start+arc*8.15f,1.81f+.38f*Max(0,-Cos(theta)));
                        float fall=Max(0,arc-Max(0,turn-start)/8.15f);
                        turn=Max(turn,start);
                        // Short cuts tuck around the ear and end at the
                        // nape. Longer locks can continue below the hairline.
                        float line=Line(theta)-.031f;
                        float tuck=Max(shortCut,SmoothStep(0,1,InverseLerp(1.38f,.81f,Abs(theta))));
                        turn=Lerp(turn,Min(turn,line-.014f),tuck);
                        fall*=1-tuck;
                        var n=Normal(theta,turn);
                        var across=new Vector3(Cos(theta),0,-Sin(theta));
                        float wave=Sin(arc*freq+phase)*curl*Min(1,arc*10);
                        var p=scalp.Point(n,Lerp(-1.6f,bulk*500,SmoothStep(0,1,t*5)))*.001f+n*(.00035f+(.003f+bulk)*Sin(PI*t)*.65f+wave*.48f);
                        p+=across*wave;
                        p.y-=fall;
                        p.x+=sector*SmoothStep(0,1,Min(1,fall/.18f))*(.011f+.015f*Sin(phase));
                        p.z-=.009f*(1-shortCut)*Sin(sweep*1.63f)+(.062f+.016f*Sin(phase))*SmoothStep(0,1,fall/.196f);
                        float width=thick*(.33f+Sin(PI*t)*.62f)*(1-.97f*Pow(t,6));
                        float free=Min(.128f,extent*.32f)*t*t*Clamp01(length*5);
                        var c=new Vector2(shade*(.73f+.27f*Sin(PI*t)),.5f);
                        var b=skin;
                        b.boneIndex1=3;b.weight1=.84f*SmoothStep(0,1,fall/.21f);b.weight0=1-b.weight1;
                        if(i==0){width*=.26f;free=0;}
                        else if(tuck<.999f){
                            p=.001f*ScalpSurface.ClearEar(p*1000);
                            float pin=SmoothStep(0,1,InverseLerp(1.593f,1.628f,p.y));
                            free*=1-pin;b.weight1*=1-pin;b.weight0=1-b.weight1;
                        }
                        int k=Push(p-across*width,n-across*.43f,c,b,free);
                        Push(p+across*width,n+across*.43f,c,b,free);
                        if(i>0)Quad(k-2,k-1,k,k+1);
                    }
                }
            }
            void Coat(bool low){
                var verts=source.vertices;var normal=source.normals;var color=source.uv;
                var skin=source.boneWeights;var idx=source.triangles;
                float frequency=g.density*(low?495:2750)/(f.unit*f.unit);
                for(int i=0;i<idx.Length;i+=3){
                    int a=idx[i],b=idx[i+1],c=idx[i+2];
                    if(color[a].y>.85f||color[b].y>.85f||color[c].y>.85f)continue;
                    var edge=verts[b]-verts[a];var side=verts[c]-verts[a];
                    float count=.5f*frequency*Vector3.Cross(edge,side).magnitude;
                    int num=FloorToInt(count+R());
                    for(int j=0;j<num;j++){
                        float x=R(),y=R();if(x+y>1){x=1-x;y=1-y;}
                        float z=1-x-y;
                        var root=verts[a]+x*edge+y*side;
                        var r=root/f.unit;var q=r-f.p[6];
                        var n=(normal[a]*z+normal[b]*x+normal[c]*y).normalized;
                        var pigment=color[a]*z+color[b]*x+color[c]*y;
                        var weight=skin[z>x&&z>y?a:x>y?b:c];
                        bool tail=weight.boneIndex0>=14&&weight.boneIndex0<=23;
                        float region=tail?.88f:Lerp(.043f,1,InverseLerp(.24f,.77f,r.y/f.h));
                        if(q.z>-f.rz*.48f&&q.y>-.98f*f.ry){
                            if(q.z>f.rz*.24f)continue;
                            region*=.4f;
                        }
                        float length=Min(.26f*f.unit,g.builtLength)*region*(.67f+.44f*R());
                        if(length<.0005f)continue;
                        var flow=tail?(f.p[23]-f.p[14]).normalized:Vector3.back*(.56f+.38f*r.y/f.h)+Vector3.down*(.77f+.21f*S());
                        var d=Vector3.ProjectOnPlane(flow,n);
                        if(d.sqrMagnitude<.0001f)d=Vector3.Cross(n,Vector3.right);
                        var across=Vector3.Cross(n,d).normalized;
                        d=(d.normalized+across*S()*.26f).normalized;
                        float width=Min(.26f*length,(low?.024f:.011f)*f.unit)*(.54f+.6f*R());
                        int steps=g.builtLength>.045f?(low?2:3):(low?1:2);
                        for(int k=0;k<=steps;k++){
                            float t=k/(float)steps;
                            float puff=(.21f+g.volume*.43f)*t*(1.46f-.56f*t)-.059f;
                            var p=root+length*(n*puff+d*.79f*t-Vector3.up*(.14f*t*t));
                            var w=across*width*(1-.98f*t*t);
                            float free=.23f*length*t*t;
                            int id=Push(p-w,n-across*.24f,pigment,weight,free);
                            Push(p+w,n+across*.24f,pigment,weight,free);
                            for(int l=0;l<2;l++){
                                surface.Add(new Vector4(a,b,c,2*(steps+1)));
                                binding.Add(new Vector4(z,x,y,free));
                            }
                            if(k>0)Quad(id-2,id-1,id,id+1);
                        }
                    }
                }
            }
        }
    }
}
