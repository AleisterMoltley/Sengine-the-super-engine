using UnityEngine;
namespace Axis75.Motion {
 public enum ChangeStyle { Grip, Cylinder, Magazine, Curved, Drum, Rear, Hinge, Tube, Case, Side, Rocket }
 [System.Serializable]
 public sealed class WeaponEntry {
    public string title;
    public int id;
    public GameObject model;
    public ChangeStyle style;
    public float rise, push, settle, drift, aimTime, reloadTime;
    public Vector3 support, muzzle, sight, stock, feed, action;
    public bool verticalGrip, burst;
    public bool Small => id<=6;
    public bool Carrier => id>=33 && id<=35;
    public bool Short => Small||id==7||id==25;
    public float FireTime => Mathf.Max(.82f,settle*.83f);
 }
 public sealed class WeaponSet : ScriptableObject {
    public WeaponEntry[] entries;
    public WeaponEntry Find(int id){
        if(entries==null)return null;
        for(int i=0;i<entries.Length;i++)if(entries[i].id==id)return entries[i];
        return null;
    }
 }
}
