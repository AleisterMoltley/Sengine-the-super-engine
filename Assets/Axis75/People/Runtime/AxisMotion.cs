using UnityEngine;
namespace Axis75 {
    /// <summary>A 120 Hz recording in the local space of an Axis75 rig. Root travel is in the pelvis.</summary>
    public sealed class AxisMotion : ScriptableObject {
        [HideInInspector] public Vector3[] root;
        [HideInInspector] public Quaternion[] rotation;
        [HideInInspector] public float[] prop;
        public const int Fps=120;
        public float Duration => (root.Length-1f)/Fps;
        public float Sample(AxisRig rig,float seconds) {
            float u=Mathf.Clamp(seconds*Fps,0,root.Length-1);
            int i=(int)u,j=Mathf.Min(i+1,root.Length-1);
            float f=u-i;
            rig.Joint(0).localPosition=Vector3.LerpUnclamped(root[i],root[j],f);
            for(int n=0;n<AxisRig.BoneCount;n++) {
                rig.Joint(n).localRotation=Quaternion.SlerpUnclamped(rotation[i*AxisRig.BoneCount+n],rotation[j*AxisRig.BoneCount+n],f);
            }
            return Mathf.LerpUnclamped(prop[i],prop[j],f);
        }
    }
}
