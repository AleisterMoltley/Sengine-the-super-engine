using UnityEngine;
namespace Axis75 {
    [DisallowMultipleComponent, RequireComponent(typeof(AxisRig)), DefaultExecutionOrder(89)]
    public sealed class AxisActionPlayer : MonoBehaviour {
        public AxisMotion clip;
        [Tooltip("Optional prop with its pivot at the leading face for the vehicle, at the center for the barrier.")]
        public Transform prop;
        public bool scaleProp=true;
        [Range(0,2)] public float speed=1;
        public bool loop;
        [Min(0)] public float seconds;
        AxisRig rig;
        bool playing,restore;
        void OnEnable(){rig=GetComponent<AxisRig>();seconds=0;}
        void Release(){if(playing&&rig){rig.ResetPose();rig.playAutomatically=restore;}playing=false;}
        void OnDisable(){Release();}
        void LateUpdate(){
            if(!clip){Release();return;}
            if(!playing){restore=rig.playAutomatically;rig.playAutomatically=false;rig.ResetPose();playing=true;}
            float z=clip.Sample(rig,seconds);
            if(prop){
                prop.SetPositionAndRotation(transform.TransformPoint(Vector3.forward*z),transform.rotation);
                if(scaleProp && prop.parent==transform.parent)prop.localScale=transform.localScale;
            }
            seconds+=Time.deltaTime*speed;
            seconds=loop?Mathf.Repeat(seconds,clip.Duration):Mathf.Clamp(seconds,0,clip.Duration);
        }
    }
}
