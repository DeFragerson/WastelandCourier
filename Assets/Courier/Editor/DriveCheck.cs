using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor.SceneManagement;
using Ezereal;

// Edit-mode simulation for isolated batch runs only.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class DriveCheck
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    const float length = TestTrack.Length;
    static Vector3 Road(float s) => TestTrack.Center(s);

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run DriveCheck in batch mode only.");
        var prev = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        try {
            Drive(0, false);
            Drive(1, false);
            Drive(4, false);
            Drive(4, true);
            if (Environment.GetCommandLineArgs().Contains("-sweep"))
                foreach (int speed in new[] {20,30,35,40,45,50,55}) Drive(4, false, speed);
        } finally { Physics.simulationMode = prev; }
    }

    static void Drive(int keep, bool fast, int targetKmh = 25)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/HaulTest.unity");
        var trial = UnityEngine.Object.FindAnyObjectByType<Courier.HaulTrial>();
        var driver = trial.driver;
        var body = driver.vehicleRB;
        var region = Courier.BedResistance.Bind(body,null);
        bool damped = !Environment.GetCommandLineArgs().Contains("-undamped");
        float bounce = 0, peakRise = 0;
        if (Environment.GetCommandLineArgs().Contains("-fullDamping")) region.strengthPercent = 100;
        var bodies = trial.crates;
        if (bodies.Length != 4 || bodies.Any(b=>!b || b.isKinematic || b.transform.IsChildOf(body.transform)))
            throw new InvalidOperationException("Expected four loose cargo bodies.");
        foreach (var extra in bodies.Skip(keep)) UnityEngine.Object.DestroyImmediate(extra.gameObject);
        var cargo = bodies.Take(keep).ToArray();
        body.interpolation = RigidbodyInterpolation.None;
        foreach (var box in cargo) box.interpolation = RigidbodyInterpolation.None;
        var type = driver.GetType();
        var gas = type.GetField("currentAccelerationValue",Private);
        var brake = type.GetField("currentBrakeValue",Private);
        var target = type.GetField("targetSteerAngle",Private);
        var steering = type.GetField("currentSteerAngle",Private);
        var tick = type.GetMethod("FixedUpdate",Private);
        type.GetMethod("Awake",Private).Invoke(driver,null);
        Physics.SyncTransforms();
        string tag = $"DRIVE {(fast?"rush":targetKmh.ToString())} {cargo.Length}";
        Debug.Log($"{tag} start {body.position} cargo {string.Join(", ",cargo.Select(b=>b.name))} dt={Time.deltaTime}");
        float dt = Time.fixedDeltaTime, s = 0, next = 2, maxErr = 0, maxSpeed = 0;
        float firstLoss = -1, peakSway = 0, maxTilt = 0, stopped = 0, steerAngle = 0;
        int aboard = cargo.Length;
        bool done = false;
        Physics.SyncTransforms();
        var initial = cargo.Select(b=>body.transform.InverseTransformPoint(b.worldCenterOfMass)).ToArray();
        for (int i = 0; i * dt < 110f; ++i)
        {
            Vector3 pos = body.position;
            float best = float.MaxValue;
            float nearest = s;
            for(int j = -8; j <= 12; ++j)
            {
                float u = s+j*0.1f;
                Vector3 delta = Road(u)-pos;
                float e = delta.x*delta.x + delta.z*delta.z;
                if(e < best) { best=e; nearest=u; }
            }
            s = nearest;
            maxErr = Mathf.Max(maxErr, Mathf.Sqrt(best));
            Vector3 fwd = body.rotation*Vector3.forward;
            float v = Vector3.Dot(fwd,body.linearVelocity);
            maxSpeed = Mathf.Max(maxSpeed,v*3.6f);
            maxTilt = Mathf.Max(maxTilt,Vector3.Angle(body.rotation*Vector3.up,Vector3.up));
            if (s >= next)
            {
                Debug.Log($"{tag} s={s:F1} pos={pos:F2} kmh={v*3.6f:F1} on={aboard} offset={Mathf.Sqrt(best):F2} steer={steerAngle:F1} ground={driver.frontLeftWheelCollider.isGrounded}/{driver.rearRightWheelCollider.isGrounded}");
                if (s>=next) next = s<10 ? 25 : next+25;
            }
            if (s >= length-0.2f || best > 100 || pos.y < -2 || maxTilt>80 || (i*dt>6 && s<1)) break;
            float ahead = Mathf.Clamp(v*0.65f+3,6,15);
            Vector3 aim = Quaternion.Inverse(body.rotation)*(Road(s+ahead) - pos);
            float steer = Mathf.Atan2(2*3.05f*aim.x, Mathf.Max(1,aim.x*aim.x+aim.z*aim.z))*Mathf.Rad2Deg;
            float factor = 1-Mathf.InverseLerp(20,driver.maxForwardSpeed,v*3.6f);
            float request = Mathf.Clamp(steer/Mathf.Max(factor,0.1f), -driver.maxSteerAngle,driver.maxSteerAngle);
            float goal = targetKmh/3.6f;
            if (!done)
                goal = Mathf.Min(goal,Mathf.Sqrt(2*2.3f*Mathf.Max(0,TestTrack.Stop-3f-s)));
            float power = fast?1:Mathf.Clamp01(0.14f+(goal-v)*0.65f);
            float drag = fast?0:Mathf.Clamp01((v-goal)*0.4f);
            if (i*dt < 1) { power = 0; drag = 1; }
            if (!fast && !done && s>=TestTrack.Stop-3.1f)
            {
                power = 0; drag = 1;
                if (Mathf.Abs(v)<0.1f) stopped += dt;
                if(stopped >= 1) { Debug.Log($"{tag} stop s={s:F1} v={v:F2}"); done=true; }
            }
            gas.SetValue(driver,power);
            brake.SetValue(driver,drag);
            target.SetValue(driver,request);
            tick.Invoke(driver,null);
            // Edit-mode calls do not supply FixedUpdate's usual Time.deltaTime.
            steerAngle = Mathf.Lerp(steerAngle, request*factor, dt*driver.steeringSpeed);
            steering.SetValue(driver,steerAngle);
            driver.frontLeftWheelCollider.steerAngle=steerAngle;
            driver.frontRightWheelCollider.steerAngle=steerAngle;
            if (damped) region.Apply(dt);
            Physics.Simulate(dt);
            aboard = 0;
            for (int n=0;n<cargo.Length;n++)
            {
                Vector3 p = Quaternion.Inverse(body.rotation)*(cargo[n].worldCenterOfMass-body.position);
                if (Courier.CargoHands.InsideBed(p))
                {
                    aboard++;
                    if (s >= 22 && s < 67)
                    {
                        var relative = cargo[n].linearVelocity - body.GetPointVelocity(cargo[n].worldCenterOfMass);
                        peakRise = Mathf.Max(peakRise, Vector3.Dot(body.transform.up,relative));
                        bounce = Mathf.Max(bounce,p.y-initial[n].y);
                    }
                    peakSway = Mathf.Max(peakSway,Mathf.Abs(p.x-initial[n].x));
                }
                else if(firstLoss<0) firstLoss=s;
            }
        }
        Debug.Log($"{tag} RESULT damping={damped} strength={(damped?region.Strength:0):F2} lift={bounce:F3} rise={peakRise:F3} distance={s:F1}/{length:F1} stop={done} retained={aboard}/{cargo.Length} firstOutside={firstLoss:F1} maxSway={peakSway:F2} maxOffset={maxErr:F2} maxTilt={maxTilt:F1} topKmh={maxSpeed:F1} endPos={body.position:F2}");
        if (targetKmh == 25 && !fast && (s < length - .3f || !done || aboard != keep || firstLoss >= 0))
            throw new InvalidOperationException(tag + " failed lap, stop or retention check.");
        if (fast && (maxSpeed < 45 || (!damped && firstLoss < 0)))
            throw new InvalidOperationException(tag + " failed to exercise cargo loss at speed.");
    }
}
