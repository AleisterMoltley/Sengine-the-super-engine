using UnityEngine;
namespace Axis75.Gameplay {
    [DefaultExecutionOrder(170),RequireComponent(typeof(ArsenalPlayer))]
    public sealed class FlightDisplay : MonoBehaviour {
        public Material lineMaterial;
        public bool manual;
        public sealed class Trail {
            public int id;
            public float remaining;
            public int count;
            public bool pulse,ended;
            public Vector3[] points=new Vector3[18];
            public LineRenderer line;
            public void Push(Vector3 v){
                if(count>0&&(v-points[count-1]).sqrMagnitude<.0000001f)return;
                if(count==points.Length){System.Array.Copy(points,1,points,0,count-1);count--;}
                points[count++]=v;
            }
        }
        public Trail[] trails{get;private set;}
        ArsenalPlayer player;GameObject pool;
        public Vector3 LastPoint{get;private set;}
        public float Flash{get;private set;}
        public float EffectSize{get;private set;}
        public void Setup(bool render){
            if(trails!=null)return;
            player=GetComponent<ArsenalPlayer>();if(!player.Initialize())return;
            player.Projectiles.Impact+=Hit;
            trails=new Trail[40];
            if(render){pool=new GameObject("Projectile trails");pool.transform.SetParent(transform,false);}
            for(int i=0;i<trails.Length;i++){
                var a=trails[i]=new Trail();
                if(!render)continue;
                var go=new GameObject("Flight "+i);go.transform.SetParent(pool.transform,false);
                var l=a.line=go.AddComponent<LineRenderer>();
                l.sharedMaterial=lineMaterial;l.useWorldSpace=true;l.enabled=false;l.numCapVertices=3;
                l.startWidth=.004f;l.endWidth=.027f;
            }
        }
        void Start(){Setup(true);}
        void OnDestroy(){if(player&&player.Projectiles!=null)player.Projectiles.Impact-=Hit;}
        void OnDisable(){Clear();}
        public void Clear(){
            Flash=0;
            if(trails!=null)foreach(var a in trails){a.remaining=0;a.count=0;if(a.line)a.line.enabled=false;}
        }
        Trail Find(int id,bool pulse){
            int best=0;
            for(int i=0;i<trails.Length;i++){
                if(trails[i].id==id&&trails[i].remaining>0)return trails[i];
                if(trails[i].remaining<trails[best].remaining)best=i;
            }
            var item=trails[best];item.id=id;item.count=0;item.ended=false;item.pulse=pulse;
            return item;
        }
        void Hit(Contact hit){
            LastPoint=hit.point;Flash=1;EffectSize=hit.profile.blast;
            var a=Find(hit.serial,hit.profile.blast>0);a.Push(hit.point);a.ended=true;a.remaining=.13f;
        }
        void LateUpdate(){if(!manual)Tick(Time.deltaTime);}
        public void Tick(float dt){
            Flash=Mathf.Max(0,Flash-dt*3.2f);
            if(trails==null)return;
            foreach(var a in trails)a.remaining=Mathf.Max(0,a.remaining-dt);
            for(int i=0;i<player.Projectiles.Count;i++){
                var f=player.Projectiles.Get(i);var a=Find(f.serial,f.profile.blast>0);
                if(a.count==0)a.Push(f.origin);
                a.Push(f.position);a.remaining=.18f;
            }
            foreach(var a in trails){
                if(!a.line)continue;
                a.line.enabled=a.remaining>0&&a.count>1;
                if(!a.line.enabled)continue;
                var color=a.pulse?new Color(1,.32f,.11f):new Color(1,.79f,.25f);
                color.a=Mathf.Clamp01(a.remaining*8);a.line.endColor=color;
                color.a*=.16f;a.line.startColor=color;a.line.endWidth=a.pulse?.055f:.021f;
                a.line.positionCount=a.count;
                for(int j=0;j<a.count;j++)a.line.SetPosition(j,a.points[j]);
            }
        }
    }
}
