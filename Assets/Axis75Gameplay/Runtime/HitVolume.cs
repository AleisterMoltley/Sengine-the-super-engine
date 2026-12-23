using UnityEngine;
namespace Axis75.Gameplay {
    // All zones on a character share one Damageable. Unzoned targets remain supported.
    public enum BodyZone {
        None, Pelvis, Abdomen, Chest, Head,
        LeftUpperArm, LeftForearm, LeftHand, RightUpperArm, RightForearm, RightHand,
        LeftThigh, LeftShin, LeftFoot, RightThigh, RightShin, RightFoot,
        Neck, LeftShoulder, RightShoulder
    }
    [DisallowMultipleComponent]
    public sealed class HitVolume:MonoBehaviour {
        public Damageable owner;
        public BodyZone zone;
        public int link;
        public CapsuleCollider shape;
        public Vector3 Center=>shape.transform.TransformPoint(shape.center);
    }
}
