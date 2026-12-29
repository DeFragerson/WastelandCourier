using UnityEngine;
using static TrialCheck;
using Courier;

public class RegionCheck
{
    public static void Run()
    {
        Require(Application.isBatchMode, "Run RegionCheck in a batch project copy.");
        Simulate(() =>
        {
            var trial = OpenTrial();
            var car=trial.driver.vehicleRB;
            car.useGravity=false; // Keep the reference frame at rest for the impulse measurements.
            var held=trial.crates[0];
            var outside=trial.crates[1];
            var other=GameObject.CreatePrimitive(PrimitiveType.Cube).AddComponent<Rigidbody>();
            other.transform.localScale=Vector3.one*.3f;
            var hand=trial.gameObject.AddComponent<CargoHands>();
            hand.Setup(trial);
            car.transform.SetPositionAndRotation(new Vector3(5,12,7),Quaternion.Euler(0,53,0));
            held.transform.position=car.transform.TransformPoint(0,2.6f,-1);
            outside.transform.position=car.transform.TransformPoint(2,3,-2);
            other.transform.position=car.transform.TransformPoint(0,3,-3);
            trial.crates[2].gameObject.SetActive(false);
            trial.crates[3].gameObject.SetActive(false);
            Physics.SyncTransforms();
            var eye=trial.chase.transform;
            eye.position=held.worldCenterOfMass+2*Vector3.up;
            eye.LookAt(held.worldCenterOfMass);
            hand.Aim(true);
            Require(hand.IsHolding(held),"Failed pickup");
            var region=BedResistance.Bind(car,hand);
            Require(car.GetComponents<BedResistance>().Length==1,"Duplicate bed volume");
            foreach(var rb in new[]{held,outside,other})
            {
                rb.useGravity=false;
                rb.linearVelocity=Vector3.up;
            }
            const float dt = .02f;
            void Step()
            {
                region.Apply(dt);
                Physics.Simulate(dt);
            }
            float expected = 1 - (1-Mathf.Exp(-region.upward*dt))*region.Strength;
            Step();
            Debug.Log($"CHECK strength={region.Strength:F2} held={held.linearVelocity.y:F3} outside={outside.linearVelocity.y:F3} loose={other.linearVelocity.y:F3}");
            if (held.linearVelocity.y<.99f || outside.linearVelocity.y<.99f || Mathf.Abs(other.linearVelocity.y-expected)>.002f)
                throw new System.Exception("Region filter mismatch");
            hand.Release();
            held.linearVelocity = Vector3.up;
            Step();
            if (Mathf.Abs(held.linearVelocity.y-expected)>.002f) throw new System.Exception("Drop not damped");
            Debug.Log($"CHECK released={held.linearVelocity.y:F3}");

            // Check saturated horizontal corrections and angular response, too.
            other.angularDamping = 0;
            other.linearVelocity = car.rotation * Vector3.right * 5;
            other.angularVelocity = Vector3.up * 2;
            Step();
            float speed = other.linearVelocity.magnitude;
            float spin = other.angularVelocity.y;
            Debug.Log($"CHECK slip={speed:F3} spin={spin:F3}");
            if (Mathf.Abs(speed - (5 - 32*dt*region.Strength)) > .002f ||
                Mathf.Abs(spin - 2*(1 - (1-Mathf.Exp(-region.angular*dt))*region.Strength)) > .002f)
                throw new System.Exception("Incorrect bed strength");
        });
    }
}
