using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Axis75.Gameplay {
    public struct Flight {
        public GameProfile profile;
        public Vector3 origin,previous,position,velocity;
        public float travelled,age;
        public int serial;
    }
    public struct Contact {
        public GameProfile profile;
        public Vector3 point,normal;
        public float flightTime;
        public int serial;
    }
    // Projectiles use fixed simulation steps. Each step sweeps the entire displacement.
    public sealed class FlightPool {
        public const int Limit=192;
        const double StepSeconds=1.0/120;
        readonly Flight[] flights=new Flight[Limit];
        RaycastHit[] hits=new RaycastHit[16];
        Collider[] overlaps=new Collider[16];
        Damageable[] receivers=new Damageable[16];
        float[] distances=new float[16];
        Collider[] closest=new Collider[16];
        Vector3[] blastPoints=new Vector3[16];
        readonly Transform owner;
        double pending;
        int serial=0;
        public int Count{get;private set;}
        public LayerMask layers=~0;
        public int team;
        public bool friendlyFire;
        public Flight Get(int i){if(i<0||i>=Count)throw new IndexOutOfRangeException();return flights[i];}
        public event Action<Contact> Impact;
        public event Action<HitReport> Damage;
        public FlightPool(Transform source){owner=source;}
        public void Clear(){Count=0;pending=0;}
        public bool Space(int count)=>count>=1&&count<=Limit-Count;
        public bool Launch(GameProfile profile,Vector3 start,Vector3 direction,float dispersion){
            if(profile==null||!profile.Valid||!Space(profile.count)||!float.IsFinite(direction.sqrMagnitude+start.sqrMagnitude+dispersion)||direction.sqrMagnitude<.0001f)return false;
            var frame=Quaternion.LookRotation(direction.normalized,Abs(direction.normalized.y)>.99f?Vector3.right:Vector3.up);
            for(int i=0;i<profile.count;i++){
                float phase=(serial%997)*2.39996323f;
                float r=Tan(Min(25,profile.spread*Max(0,dispersion))*Deg2Rad)*Sqrt((i+.5f)/profile.count);
                Vector3 v=frame*new Vector3(Cos(phase)*r,Sin(phase)*r,1).normalized;
                flights[Count++]=new Flight{origin=start,previous=start,position=start,velocity=v*profile.speed,profile=profile,serial=++serial};
            }
            return true;
        }
        // Animated hit volumes are triggers. Pickups and the locomotion capsule must not intercept shots.
        bool Ignore(Collider c){
            if(!c||owner&&c.transform.IsChildOf(owner))return true;
            if(c.TryGetComponent<HitVolume>(out var v))return !v.isActiveAndEnabled||!v.owner||!v.owner.HasVolumes;
            if(c.isTrigger)return true;
            var receiver=c.GetComponentInParent<Damageable>();
            return receiver&&receiver.HasVolumes;
        }
        static Damageable Receiver(Collider c)=>c.TryGetComponent<HitVolume>(out var v)?v.owner:c.GetComponentInParent<Damageable>();
        int Near(Vector3 p,float radius){
            while(true){
                int n=Physics.OverlapSphereNonAlloc(p,radius,overlaps,layers,QueryTriggerInteraction.Collide);
                if(n<overlaps.Length)return n;
                Array.Resize(ref overlaps,overlaps.Length*2);
            }
        }
        bool Cast(Vector3 from,Vector3 unit,float distance,float radius,out RaycastHit hit){
            hit=default;
            if(distance<.000001f)return false;
            int n;
            do{
                n=radius>0?Physics.SphereCastNonAlloc(from,radius,unit,hits,distance,layers,QueryTriggerInteraction.Collide)
                          :Physics.RaycastNonAlloc(from,unit,hits,distance,layers,QueryTriggerInteraction.Collide);
                if(n<hits.Length)break;
                Array.Resize(ref hits,hits.Length*2);
            }while(true);
            float best=float.MaxValue;
            for(int i=0;i<n;i++)if(hits[i].distance<best&&!Ignore(hits[i].collider)){best=hits[i].distance;hit=hits[i];}
            return best!=float.MaxValue;
        }
        bool CanDamage(Damageable d)=>d&&d.isActiveAndEnabled&&!d.Down&&(friendlyFire||team==0||d.team!=team);
        void Apply(Damageable d,float power,GameProfile p,Vector3 point,bool area,Collider col,Vector3 dir){
            if(!CanDamage(d))return;
            BodyZone zone=col&&col.TryGetComponent<HitVolume>(out var v)?v.zone:BodyZone.None;
            HitReport h=d.Apply(power,p.id,point,owner,area,zone,dir);
            if(h.Total>0)Damage?.Invoke(h);
        }
        void Resolve(Flight f,Collider collider,Vector3 point,Vector3 normal){
            var p=f.profile;
            float power=p.power*Lerp(1,p.distantPower,InverseLerp(p.range*.35f,p.range,f.travelled));
            var primary=Receiver(collider);
            Apply(primary,power,p,point,false,collider,f.velocity.normalized);
            if(p.blast>0){
                Vector3 center=point+normal*.018f;
                int n=Near(center,p.blast),k=0;
                if(n>receivers.Length){Array.Resize(ref receivers,overlaps.Length);Array.Resize(ref distances,overlaps.Length);Array.Resize(ref closest,overlaps.Length);Array.Resize(ref blastPoints,overlaps.Length);}
                for(int i=0;i<n;i++){
                    var col=overlaps[i];if(!col||Ignore(col))continue;
                    var receiver=Receiver(col);
                    if(!CanDamage(receiver)||receiver==primary)continue;
                    var delta=col.ClosestPoint(center)-center;float dist=delta.magnitude;
                    if(dist>=p.blast)continue;
                    if(dist>.001f&&Cast(center,delta/dist,dist,0,out var obstruction)&&Receiver(obstruction.collider)!=receiver)continue;
                    int j=0;while(j<k&&receivers[j]!=receiver)j++;
                    if(j==k||dist<distances[j]){
                        if(j==k)k++;
                        receivers[j]=receiver;distances[j]=dist;closest[j]=col;blastPoints[j]=delta;
                    }
                }
                for(int i=0;i<k;i++){
                    var offset=blastPoints[i];
                    Apply(receivers[i],power*(1-distances[i]/p.blast),p,center+offset,true,closest[i],offset.sqrMagnitude>1e-8f?offset.normalized:normal);
                    receivers[i]=null;closest[i]=null;
                }
            }
            Impact?.Invoke(new Contact{profile=p,point=point,normal=normal,flightTime=f.age,serial=f.serial});
        }
        bool Advance(ref Flight f,float dt){
            var p=f.profile;
            if(f.age==0){
                int n=Near(f.position,p.radius);
                for(int k=0;k<n;k++)if(!Ignore(overlaps[k])){
                    Resolve(f,overlaps[k],f.position,-f.velocity.normalized);return false;
                }
            }
            Vector3 next=(f.velocity+Vector3.down*(p.gravity*dt))*Exp(-p.drag*dt);
            Vector3 step=(f.velocity+next)*(.5f*dt);float length=step.magnitude;
            Vector3 dir=step.normalized;float travel=Min(length,p.range-f.travelled);
            if(Cast(f.position,dir,travel,p.radius,out var hit)){
                f.age+=dt*hit.distance/Max(.000001f,length);f.travelled+=hit.distance;
                Resolve(f,hit.collider,hit.point,hit.normal);return false;
            }
            f.age+=dt;f.previous=f.position;f.position+=dir*travel;f.velocity=next;f.travelled+=travel;
            return f.travelled<p.range-.00001f&&f.age<8;
        }
        public void Tick(float dt){
            if(!float.IsFinite(dt)||dt<=0)return;
            pending+=dt;
            while(pending+1e-10>=StepSeconds){
                pending-=StepSeconds;
                for(int i=Count-1;i>=0;i--){
                    bool keep=Advance(ref flights[i],(float)StepSeconds);
                    if(!keep&&i<Count){flights[i]=flights[--Count];flights[Count]=default;}
                }
            }
        }
    }
}
