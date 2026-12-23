using UnityEngine;
namespace Axis75
{
    /// <summary>Optional input-independent character controller. Call Drive once per Update.</summary>
    [RequireComponent(typeof(AxisRig),typeof(CharacterController))]
    public sealed class AxisMotor : MonoBehaviour
    {
        public float walkSpeed = AxisRig.WalkSpeed, runSpeed = AxisRig.RunSpeed;
        public float turnSpeed = 600, jumpHeight = .78f, gravity = 22;
        CharacterController controller;
        AxisRig rig;
        float vertical;
        void Reset()
        {
            var c=GetComponent<CharacterController>();c.height=1.8f;c.skinWidth=.028f;c.center=Vector3.up*.928f;c.radius=.28f;c.stepOffset=.25f;
        }
        void Awake(){controller=GetComponent<CharacterController>();rig=GetComponent<AxisRig>();}
        public void Drive(Vector3 worldDirection,bool run,bool jump,float dt)
        {
            Vector3 input=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(worldDirection,Vector3.up),1);
            if(input.sqrMagnitude>.0001f)
                transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(input),turnSpeed*dt);
            float speed=(run?runSpeed:walkSpeed)*Mathf.Lerp(1,.46f,rig.crouch);
            if(controller.isGrounded){
                vertical=-1;
                if(jump){ vertical=Mathf.Sqrt(2*Mathf.Max(.01f,gravity*jumpHeight));rig.Jump(); }
            }
            vertical-=gravity*dt;
            var flags=controller.Move((speed*input+vertical*Vector3.up)*dt);
            if((flags & CollisionFlags.Above)!=0 && vertical>0)vertical=0;
            rig.speed=Vector3.ProjectOnPlane(controller.velocity,Vector3.up).magnitude;
        }
    }
}
