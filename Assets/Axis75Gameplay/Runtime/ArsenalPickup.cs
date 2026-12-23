using UnityEngine;
namespace Axis75.Gameplay {
    public sealed class ArsenalPickup:MonoBehaviour {
        [Range(0,36)] public int weaponId;
        [Min(1)] public int quantity=10;
        public bool includesWeapon;
        public bool Collect(ArsenalPlayer player){
            if(!isActiveAndEnabled||!player||!player.Initialize())return false;
            int id=weaponId==0?player.Inventory.Selected:weaponId;
            bool grant=includesWeapon&&player.Inventory.Grant(id,0,0);
            int taken=player.AddAmmo(id,quantity);
            if(!grant&&taken==0)return false;
            if(grant)includesWeapon=false;
            quantity-=taken;
            if(quantity<=0)gameObject.SetActive(false);
            return true;
        }
        void OnTriggerEnter(Collider other){
            if(other.TryGetComponent<HitVolume>(out _))return;
            var player=other.GetComponentInParent<ArsenalPlayer>();
            if(player&&!player.Incapacitated)Collect(player);
        }
    }
}
