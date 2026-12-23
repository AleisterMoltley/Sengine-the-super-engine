using UnityEngine;
using System;
namespace Axis75.Gameplay {
    public struct HitReport {
        public int weapon;
        public Vector3 point,direction;
        public BodyZone zone;
        public float shield,health;
        public bool destroyed,area;
        public Damageable target;
        public Transform source;
        public float Total=>health+shield;
    }
    [Serializable]
    public sealed class ZoneWeights {
        [Range(0,3)] public float head=1.35f,neck=1.1f,chest=1f,abdomen=1f,pelvis=.95f,
            shoulder=.85f,upperArm=.75f,forearm=.65f,hand=.5f,thigh=.85f,shin=.72f,foot=.55f;
        public float Weight(BodyZone z){
            switch(z){
                case BodyZone.Head:return head;
                case BodyZone.Neck:return neck;
                case BodyZone.Chest:return chest;
                case BodyZone.Abdomen:return abdomen;
                case BodyZone.Pelvis:return pelvis;
                case BodyZone.LeftShoulder:case BodyZone.RightShoulder:return shoulder;
                case BodyZone.LeftUpperArm:case BodyZone.RightUpperArm:return upperArm;
                case BodyZone.LeftForearm:case BodyZone.RightForearm:return forearm;
                case BodyZone.LeftHand:case BodyZone.RightHand:return hand;
                case BodyZone.LeftThigh:case BodyZone.RightThigh:return thigh;
                case BodyZone.LeftShin:case BodyZone.RightShin:return shin;
                case BodyZone.LeftFoot:case BodyZone.RightFoot:return foot;
                default:return 1;
            }
        }
    }
    public sealed class Damageable:MonoBehaviour {
        [Min(.01f)] public float maxHealth=100;
        [Min(0)] public float maxShield=25;
        [Range(0,1)] public float resistance;
        public int team;
        public ZoneWeights zones=new ZoneWeights();
        public bool HasVolumes{get;internal set;}
        public float Health{get;private set;}
        public float Shield{get;private set;}
        public bool Down=>Health<=0;
        public event Action<HitReport> Damaged,Defeated;
        public event Action LifeReset;
        void Awake(){ResetLife();}
        public void ResetLife(){Health=Mathf.Max(.01f,maxHealth);Shield=Mathf.Max(0,maxShield);LifeReset?.Invoke();}
        public void Heal(float amount){if(!Down&&amount>0)Health=Mathf.Min(maxHealth,Health+amount);}
        public HitReport Apply(float amount,int weapon,Vector3 point,Transform source,bool area)
            =>Apply(amount,weapon,point,source,area,BodyZone.None,source?(point-source.position).normalized:Vector3.zero);
        public HitReport Apply(float amount,int weapon,Vector3 point,Transform source,bool area,BodyZone zone,Vector3 direction){
            var h=new HitReport{weapon=weapon,point=point,source=source,area=area,target=this,zone=zone,direction=direction.normalized};
            if(Down||!isActiveAndEnabled||!float.IsFinite(amount+direction.sqrMagnitude+point.sqrMagnitude)||amount<=0)return h;
            h.shield=Mathf.Min(Shield,amount);Shield-=h.shield;
            float weight=area||zones==null?1:Mathf.Clamp(zones.Weight(zone),0,3);
            h.health=Mathf.Min(Health,(amount-h.shield)*weight*(1-Mathf.Clamp01(resistance)));Health-=h.health;
            h.destroyed=Down;
            if(h.Total>0){Damaged?.Invoke(h);if(h.destroyed)Defeated?.Invoke(h);}
            return h;
        }
    }
}
