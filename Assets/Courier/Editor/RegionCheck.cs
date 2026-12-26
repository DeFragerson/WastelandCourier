using UnityEngine;
using UnityEditor.SceneManagement;
using Courier;
public class RegionCheck
{
    public static void Run()
    {
        if (!Application.isBatchMode) throw new System.InvalidOperationException("Run RegionCheck in a batch project copy.");
        var mode=Physics.simulationMode;
        Physics.simulationMode=SimulationMode.Script;
        try
        {
            EditorSceneManager.OpenScene("Assets/Scenes/HaulTest.unity");
            var trial=Object.FindAnyObjectByType<HaulTrial>();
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
            if(!hand.IsHolding(held)) throw new System.Exception("Failed pickup");
            var region=BedResistance.Bind(car,hand);
            if (car.GetComponents<BedResistance>().Length!=1) throw new System.Exception("Duplicate bed volume");
            foreach(var rb in new[]{held,outside,other})
            {
                rb.useGravity=false;
                rb.linearVelocity=Vector3.up;
            }
            float expected = 1 - (1-Mathf.Exp(-region.upward*.02f))*region.Strength;
            region.Apply(.02f);
            Physics.Simulate(.02f);
            Debug.Log($"CHECK strength={region.Strength:F2} held={held.linearVelocity.y:F3} outside={outside.linearVelocity.y:F3} loose={other.linearVelocity.y:F3}");
            if(held.linearVelocity.y<.99f||outside.linearVelocity.y<.99f||Mathf.Abs(other.linearVelocity.y-expected)>.002f)throw new System.Exception("Region filter mismatch");
            hand.Release();
            held.linearVelocity = Vector3.up;
            region.Apply(.02f);
            Physics.Simulate(.02f);
            if(Mathf.Abs(held.linearVelocity.y-expected)>.002f)throw new System.Exception("Drop not damped");
            Debug.Log($"CHECK released={held.linearVelocity.y:F3}");

            // Check saturated horizontal corrections and angular response, too.
            other.angularDamping = 0;
            other.linearVelocity = car.rotation * Vector3.right * 5;
            other.angularVelocity = Vector3.up * 2;
            region.Apply(.02f);
            Physics.Simulate(.02f);
            float speed = other.linearVelocity.magnitude;
            float spin = other.angularVelocity.y;
            Debug.Log($"CHECK slip={speed:F3} spin={spin:F3}");
            if (Mathf.Abs(speed - (5 - 32*.02f*region.Strength)) > .002f ||
                Mathf.Abs(spin - 2*(1 - (1-Mathf.Exp(-region.angular*.02f))*region.Strength)) > .002f)
                throw new System.Exception("Incorrect bed strength");
        }
        finally {Physics.simulationMode=mode;}
    }
}
