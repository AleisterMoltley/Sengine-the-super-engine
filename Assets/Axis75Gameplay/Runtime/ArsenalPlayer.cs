using UnityEngine;
using Axis75.Motion;
using System;
namespace Axis75.Gameplay {
    public enum FireResult { Shot, Cooling, Empty, Reloading, PoolFull, NotReady }
    [RequireComponent(typeof(WeaponMotion)), DisallowMultipleComponent, DefaultExecutionOrder(88)]
    public sealed class ArsenalPlayer:MonoBehaviour {
        public GameArsenal catalog;
        [Range(1,36)] public int startWeapon=31;
        public bool unlockAll=true, automaticStep=true, friendlyFire;
        public int team=1;
        public LayerMask collisionLayers=~0;
        public Transform aimTarget;
        public bool useAimPoint;
        public Vector3 aimPoint;
        public ArsenalInventory Inventory{get;private set;}
        public FlightPool Projectiles{get;private set;}
        public WeaponMotion Motion{get;private set;}
        public GameProfile Current=>Inventory==null?null:catalog.Find(Inventory.Selected);
        public event Action<int> Equipped;
        public event Action<int,int> Reloaded,Collected;
        public event Action<int,Vector3> Fired;
        bool trigger,edge,manualWasOn;
        int loading;
        AxisRig rig;
        // Keep projectiles in flight when the carrier falls.
        public bool Incapacitated{get;private set;}
        public void SetIncapacitated(bool value){
            if(Incapacitated==value)return;
            Incapacitated=value;
            ReleaseTrigger();
            if(value)CancelReload();
            if(Motion&&Motion.Model)Motion.Model.gameObject.SetActive(!value&&Motion.isActiveAndEnabled);
        }
        public bool Initialize(){
            if(Inventory!=null)return true;
            if(!catalog||!catalog.Ready()||catalog.Find(startWeapon)==null)return false;
            rig=GetComponent<AxisRig>();Motion=GetComponent<WeaponMotion>();
            Inventory=new ArsenalInventory(catalog,startWeapon,unlockAll);
            Projectiles=new FlightPool(transform);
            Motion.library=catalog.models;
            manualWasOn=Motion.playAutomatically;Motion.playAutomatically=false;
            Motion.OnReloaded+=Finish;
            if(!Motion.Equip(startWeapon))return false;
            if(Incapacitated)Motion.Model.gameObject.SetActive(false);else Motion.Step(0);return true;
        }
        void Start(){if(!Initialize()){Debug.LogError("Axis75 Gameplay requires a complete GameArsenal",this);enabled=false;}}
        void OnEnable(){if(Inventory!=null){Motion.playAutomatically=false;Motion.OnReloaded-=Finish;Motion.OnReloaded+=Finish;}}
        void OnDisable(){
            if(!Motion)return;
            CancelReload();Motion.OnReloaded-=Finish;Motion.playAutomatically=manualWasOn;
            trigger=edge=false;Projectiles.Clear();
        }
        public bool Equip(int id){
            if(Incapacitated||!Initialize()||!Inventory.Get(id).owned)return false;
            if(id==Inventory.Selected&&Motion.Current==catalog.models.Find(id))return true;
            CancelReload();ReleaseTrigger();
            if(!Motion.Equip(id))return false;
            Inventory.Select(id);Motion.Step(0);Equipped?.Invoke(id);return true;
        }
        public bool Cycle(int delta)=>Initialize()&&Equip(Inventory.Next(delta));
        public int AddAmmo(int id,int amount){
            if(!Initialize())return 0;
            int n=Inventory.Add(id,amount);
            if(n>0)Collected?.Invoke(id,n);
            return n;
        }
        public bool Reload(){
            if(Incapacitated||!Initialize()||loading!=0||!Inventory.CanReload||!Motion.Reload())return false;
            loading=Inventory.Selected;return true;
        }
        public void CancelReload(){loading=0;if(Motion)Motion.CancelReload();}
        void Finish(int id){
            if(loading==id){loading=0;int n=Inventory.Transfer(id);if(n>0)Reloaded?.Invoke(id,n);}
        }
        public void SetTrigger(bool value){if(Incapacitated)return;if(!trigger&&value)edge=true;trigger=value;}
        public void ReleaseTrigger(){trigger=edge=false;}
        public string SaveInventory()=>Initialize()?Inventory.Save():null;
        public bool RestoreInventory(string data){
            if(Incapacitated||!Initialize()||!Inventory.Restore(data))return false;
            CancelReload();ReleaseTrigger();Projectiles.Clear();
            Motion.Equip(Inventory.Selected);Motion.Step(0);Equipped?.Invoke(Inventory.Selected);return true;
        }
        public FireResult TryFire(){
            if(Incapacitated||!Initialize()||!Motion.isActiveAndEnabled||!isActiveAndEnabled||!Motion.Muzzle||Motion.Current!=catalog.models.Find(Inventory.Selected))return FireResult.NotReady;
            if(loading!=0||Motion.Reloading)return FireResult.Reloading;
            var slot=Inventory.Current;
            if(slot.loaded==0)return FireResult.Empty;
            if(slot.cooldown>.00001f)return FireResult.Cooling;
            var p=Current;if(!Projectiles.Space(p.count))return FireResult.PoolFull;
            Vector3 start=Motion.Muzzle.position,dir=Motion.Muzzle.forward;
            if(aimTarget||useAimPoint){
                Vector3 delta=(aimTarget?aimTarget.position:aimPoint)-start;
                if(delta.sqrMagnitude>.0001f&&Vector3.Dot(delta.normalized,dir)>.5f)dir=delta.normalized;
            }
            float spread=(1+.21f*Mathf.Abs(rig.speed))*(1-.38f*Mathf.Clamp01(rig.crouch))*(1.55f-.55f*Motion.AimWeight);
            if(!p.Valid||!float.IsFinite(start.sqrMagnitude+dir.sqrMagnitude+spread)||!Motion.Fire())return FireResult.NotReady;
            Projectiles.Launch(p,start,dir,spread);Inventory.Consume();
            Fired?.Invoke(slot.id,start);return FireResult.Shot;
        }
        void LateUpdate(){if(automaticStep)Tick(Time.deltaTime);}
        public void Tick(float dt){
            if(!Initialize()||!float.IsFinite(dt)||dt<0)return;
            if(Motion.weapon!=Inventory.Selected||Motion.Current!=catalog.models.Find(Inventory.Selected)){
                CancelReload();Motion.Equip(Inventory.Selected);
            }
            Projectiles.layers=collisionLayers;Projectiles.team=team;Projectiles.friendlyFire=friendlyFire;
            Inventory.Tick(dt);Projectiles.Tick(dt);
            if(Incapacitated)return;
            Motion.Step(dt);
            if(loading!=0&&!Motion.Reloading)loading=0;
            if(edge||trigger&&Current.automatic)TryFire();
            edge=false;
            if(Current.id==34&&Inventory.Current.loaded==0&&!Motion.Reloading)Motion.Model.Find("Feed").localScale=Vector3.one*.0001f;
        }
    }
}
