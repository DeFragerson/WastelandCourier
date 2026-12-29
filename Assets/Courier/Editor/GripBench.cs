using UnityEngine;
using static TrialCheck;
using Courier;

public static class GripBench
{
    public static void Run()
    {
        Require(Application.isBatchMode, "Run GripBench in a batch project copy.");
        Simulate(() =>
        {
            float light=Test(8), medium=Test(40), heavy=Test(95);
            Require(light>medium && medium>heavy,"Mass response regression");
            for (int i=0;i<9;i++) Test(0,i);
        });
    }
    static float Test(float m,int index=-1)
    {
        var trial = OpenTrial();
        var box=index<0 ? trial.crates[0] : trial.depot[index];
        if(index>=0) m=box.mass;
        box.mass=m;
        var initial=box.rotation;
        box.interpolation=RigidbodyInterpolation.None;
        box.transform.position=new Vector3(20,5,20);
        var hand=trial.gameObject.AddComponent<CargoHands>();
        hand.Setup(trial);
        Physics.SyncTransforms();
        var tr=trial.chase.transform;
        tr.SetPositionAndRotation(box.worldCenterOfMass-Vector3.forward*2, Quaternion.identity);
        hand.Aim(true);
        Require(hand.Holding,"Miss");
        var step=typeof(CargoHands).GetMethod("FixedUpdate",Private);
        void Sim(int count)
        {
            for(int i=0;i<count;i++)
            {
                step.Invoke(hand,null);
                Physics.Simulate(.02f);
                Require(hand.Holding && !box.isKinematic && box.GetComponent<Collider>().enabled,"Grip failed");
            }
        }
        Sim(60);
        var rest=box.worldCenterOfMass;
        tr.position+=Vector3.right*.8f;
        Sim(7);
        float response=box.worldCenterOfMass.x-rest.x;
        Sim(110);
        float sag=hand.Target.y-hand.Grip.y;
        float miss=Vector3.Distance(hand.Target,hand.Grip);
        hand.Adjust(.6f,new Vector2(60,0),0);
        Sim(90);
        float angle=Quaternion.Angle(box.rotation, initial);
        tr.position+=Vector3.up*.55f;
        Sim(4);
        var before=box.linearVelocity;
        hand.Release();
        if ((before-box.linearVelocity).magnitude > .001f || before.magnitude<.1f) throw new System.Exception("Momentum lost");
        Debug.Log($"BENCH {box.name} {m}kg 140ms={response:F3} sag={sag:F3} restError={miss:F3} angle={angle:F1} release={before.magnitude:F2}");
        if(miss>.2f || Mathf.Abs(angle-60)>8) throw new System.Exception("Unstable grip on "+box.name);
        return response;
    }
}
