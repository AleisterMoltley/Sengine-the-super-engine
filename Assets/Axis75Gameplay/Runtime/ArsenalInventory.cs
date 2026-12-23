using System;
using UnityEngine;
namespace Axis75.Gameplay {
    // All state is per character. The shared asset only stores defaults.
    [Serializable] public struct AmmoSlot {
        public int id,loaded,reserve;
        public bool owned;
        public float cooldown;
    }
    public sealed class ArsenalInventory {
        [Serializable] sealed class Record {public int version=1,selected;public AmmoSlot[] slots;}
        readonly GameArsenal book;
        Record data;
        public int Selected=>data.selected;
        public AmmoSlot Current=>Get(Selected);
        public AmmoSlot Get(int id)=>id>=1&&id<=36?data.slots[id-1]:default;
        public ArsenalInventory(GameArsenal catalog,int first,bool unlockAll){
            if(!catalog||!catalog.Ready()||catalog.Find(first)==null)throw new ArgumentException("Incomplete arsenal or unknown initial ID");
            book=catalog;data=new Record{selected=first,slots=new AmmoSlot[36]};
            for(int id=1;id<=36;id++){
                data.slots[id-1].id=id;
                if(unlockAll||id==first){var p=book.Find(id);Grant(id,p.capacity,Mathf.Min(p.reserveLimit,p.capacity*2));}
            }
        }
        public bool Grant(int id,int loaded,int reserve){
            var p=book.Find(id);if(p==null||Get(id).owned||loaded<0||reserve<0)return false;
            data.slots[id-1]=new AmmoSlot{id=id,owned=true,loaded=Math.Min(loaded,p.capacity),reserve=Math.Min(reserve,p.reserveLimit)};
            return true;
        }
        public int Add(int id,int rounds){
            var p=book.Find(id);if(p==null||!Get(id).owned||rounds<=0)return 0;
            ref var slot=ref data.slots[id-1];
            int added=Math.Max(0,Math.Min(rounds,p.reserveLimit-slot.reserve));
            slot.reserve+=added;return added;
        }
        public bool Remove(int id,out AmmoSlot removed){
            removed=default;
            if(!Get(id).owned||id==Selected)return false;
            removed=Get(id);data.slots[id-1]=new AmmoSlot{id=id};return true;
        }
        public int Next(int step){
            int dir=step>=0?1:-1;
            for(int i=1;i<36;i++){int id=(Selected-1+i*dir+36)%36+1;if(Get(id).owned)return id;}
            return Selected;
        }
        internal bool Select(int id){
            if(!Get(id).owned)return false;
            data.selected=id;return true;
        }
        internal void Tick(float dt){
            for(int i=0;i<36;i++)data.slots[i].cooldown=Mathf.Max(0,data.slots[i].cooldown-dt);
        }
        internal void Consume(){
            ref var slot=ref data.slots[Selected-1];
            slot.loaded--;slot.cooldown=book.Find(Selected).interval;
        }
        public bool CanReload=>Current.reserve>0&&Current.loaded<book.Find(Selected).capacity;
        internal int Transfer(int id){
            if(id!=Selected||!CanReload)return 0;
            ref var slot=ref data.slots[id-1];
            int n=Math.Min(book.Find(id).capacity-slot.loaded,slot.reserve);
            slot.loaded+=n;slot.reserve-=n;return n;
        }
        public string Save()=>JsonUtility.ToJson(data);
        internal bool Restore(string json){
            if(string.IsNullOrEmpty(json)||json.Length>65536)return false;
            Record test;
            try{test=JsonUtility.FromJson<Record>(json);}catch(ArgumentException){return false;}
            if(test==null||test.version!=1||test.slots==null||test.slots.Length!=36||test.selected<1||test.selected>36||!test.slots[test.selected-1].owned)return false;
            for(int i=0;i<36;i++){
                AmmoSlot s=test.slots[i];var p=book.Find(i+1);
                if(s.id!=i+1||s.loaded<0||s.loaded>p.capacity||s.reserve<0||s.reserve>p.reserveLimit||
                    !float.IsFinite(s.cooldown)||s.cooldown<0||s.cooldown>p.interval+.00001f||
                    !s.owned&&(s.loaded!=0||s.reserve!=0||s.cooldown!=0))return false;
            }
            data=test;return true;
        }
    }
}
