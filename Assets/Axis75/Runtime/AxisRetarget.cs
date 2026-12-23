using UnityEngine;
namespace Axis75
{
    /// <summary>Optional post-process. Send this rig's humanoid muscles to a separate, valid Humanoid character.</summary>
    [RequireComponent(typeof(AxisRig)), DefaultExecutionOrder(110)]
    public sealed class AxisRetarget : MonoBehaviour
    {
        public Avatar sourceAvatar;
        public Animator destination;
        public bool hideSource = true;
        HumanPoseHandler source, target;
        HumanPose pose;
        SkinnedMeshRenderer[] skins;
        bool[] oldVisibility;
        void OnEnable()
        {
            if (!sourceAvatar || !sourceAvatar.isHuman || !sourceAvatar.isValid ||
                !destination || destination.transform == transform || !destination.avatar ||
                !destination.avatar.isHuman || !destination.avatar.isValid)
            {
                Debug.LogWarning("AXIS 75 needs its source Avatar and a separate Humanoid Animator.", this);
                enabled=false; return;
            }
            source = new HumanPoseHandler(sourceAvatar,transform);
            target = new HumanPoseHandler(destination.avatar,destination.transform);
            pose = new HumanPose { muscles = new float[HumanTrait.MuscleCount] };
            skins=GetComponentsInChildren<SkinnedMeshRenderer>(true);oldVisibility=new bool[skins.Length];
            for(int i=0;i<skins.Length;i++){oldVisibility[i]=skins[i].forceRenderingOff;if(hideSource)skins[i].forceRenderingOff=true;}
        }
        public void Transfer()
        {
            if(source==null || target==null) return;
            source.GetHumanPose(ref pose);
            target.SetHumanPose(ref pose);
        }
        void LateUpdate() => Transfer();
        void OnDisable()
        {
            if(skins!=null)for(int i=0;i<skins.Length;i++)if(skins[i])skins[i].forceRenderingOff=oldVisibility[i];
            source?.Dispose();target?.Dispose();source=null;target=null;
        }
    }
}
