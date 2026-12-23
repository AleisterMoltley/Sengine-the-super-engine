using System;
using UnityEngine;
using Axis75.Motion;
namespace Axis75.Gameplay {
    public enum RoundKind { Single, Scatter, Pulse }
    [Serializable]
    public sealed class GameProfile {
        public int id;
        public string title;
        public RoundKind kind;
        public bool automatic;
        [Min(1)] public int capacity=12;
        [Min(0)] public int reserveLimit=48;
        [Min(.05f)] public float interval=.24f;
        [Range(1,12)] public int count=1;
        [Min(.1f)] public float power=20, speed=18, range=36;
        [Min(0)] public float gravity=5, drag=.1f, spread=.3f, blast;
        [Range(.005f,.2f)] public float radius=.022f;
        [Range(.1f,1)] public float distantPower=.65f;
        public bool Valid => id>=1&&id<=36&&capacity>0&&reserveLimit>=0&&interval>=.05f&&count>=1&&count<=12&&speed>.01f&&power>0&&range>0&&gravity>=0&&drag>=0&&spread>=0&&blast>=0&&radius>0&&distantPower>=0&&distantPower<=1&&float.IsFinite(interval+power+speed+range+gravity+drag+spread+blast+radius+distantPower);
    }
    [CreateAssetMenu(menuName="Axis 75/Game Arsenal")]
    public sealed class GameArsenal:ScriptableObject {
        public WeaponSet models;
        public GameProfile[] profiles;
        public GameProfile Find(int id){
            if(profiles==null||id<1||id>36)return null;
            if(id<=profiles.Length&&profiles[id-1]?.id==id)return profiles[id-1];
            foreach(var p in profiles)if(p?.id==id)return p;
            return null;
        }
        public bool Ready(){
            if(!models||profiles==null||profiles.Length!=36)return false;
            for(int i=1;i<=36;i++){
                var p=Find(i);var m=models.Find(i);
                if(p==null||!p.Valid||m==null||!m.model)return false;
            }
            return true;
        }
    }
}
