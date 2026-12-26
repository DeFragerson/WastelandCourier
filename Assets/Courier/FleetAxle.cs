using UnityEngine;

namespace Courier
{
    // The two driven axles use the Ezereal controller. These hubs follow the
    // independent, unpowered rear suspension on the longer cargo chassis.
    public sealed class FleetAxle : MonoBehaviour
    {
        public WheelCollider left, right;
        public Transform leftHub, rightHub;

        void FixedUpdate()
        {
            Sync(left,leftHub);
            Sync(right,rightHub);
        }

        static void Sync(WheelCollider wheel, Transform hub)
        {
            wheel.GetWorldPose(out Vector3 p,out Quaternion q);
            hub.SetPositionAndRotation(p,q);
        }
    }
}
