using System;
using System.Linq;
using Courier;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Isolated, repeatable batch checks. Never open a user's scene for these tests.
public static class WeatherCheck
{
    static void Require(bool ok,string message)
    {
        if(!ok) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        Require(Application.isBatchMode,"Run WeatherCheck in batch mode.");
        var source=Resources.Load<SkyProfile>("Valley");
        Require(source && source.skybox && source.skybox.GetTexture("_Veil"),"Sky assets missing.");
        var state=new ClimateState{seed=1984,remaining=1};
        var forecast=new Forecast(state,source);
        var command=new ConsoleCommands(forecast);
        string Snap() => JsonUtility.ToJson(state);
        string before=Snap();
        command.Execute("time 7");
        command.Execute("weather storm");
        Require(before==Snap() && !command.Enabled,"Locked commands changed state.");
        command.Execute("cheats on");
        foreach(string bad in new[]{"time -1","time 24:00","time 9:60","time speed NaN",
            "weather dust","weather rain -1","weather fog 1.1","weather rain NaN","weather clear 0.5","time speed 121"})
        {
            command.Execute(bad);
            Require(before==Snap(),"Invalid command changed climate: "+bad);
        }
        command.Execute("time 23:59");
        forecast.Advance(source.dayMinutes*60/720f);
        Require(state.day==2 && state.hour>=0 && state.hour<.02,"Clock failed to roll over.");
        command.Execute("time speed 0");
        command.Execute("weather rain 75%");
        Require(state.Description=="storm" && state.Current.Grip==.85f && !state.automatic,"Expected pinned storm.");
        double held=state.hour;
        forecast.Advance(600);
        Require(state.Current.rain==.75f && state.hour==held,"Manual overrides expired.");
        command.Execute("weather fog 0.8");
        Require(state.Current.Grip==1 && state.Current.fog==.8f,"Fog affected grip.");
        command.Execute("weather clear");
        command.Execute("weather auto");
        command.Execute("time speed 1");
        command.Execute("cheats off");
        command.Execute("weather rain 1");
        Require(!command.Enabled && state.automatic && state.front=="clear","Relock failed.");
        var restored=new Forecast(JsonUtility.FromJson<ClimateState>(Snap()),source);
        int storm=0,rain=0,fog=0;
        for(int i=0;i<80;i++)
        {
            void Step(float seconds)
            {
                forecast.Advance(seconds);
                restored.Advance(seconds);
                Require(Snap()==JsonUtility.ToJson(restored.state),"Restored forecast diverged.");
            }
            Step(state.remaining+.01f);
            Require(state.duration>0 && state.transition<state.duration,"Missing fade.");
            Step(state.duration*.45f);
            Require(state.Current.cover>0 && state.Current.cover<Mathf.Max(state.target.cover,state.from.cover),
                "Expected intermediate cover.");
            Step(state.duration);
            if(state.Description=="storm") storm++;
            if(state.Description=="rain") rain++;
            if(state.Description=="fog") fog++;
        }
        Require(storm>0 && rain>0 && fog>0,"Missing random weather type.");
        for(int i=0;i<24*60;i++)
        {
            float hour=i/60f;
            var sun=source.Sun(hour);
            Require(Mathf.Abs(sun.magnitude-1)<.001f && source.Evaluate(hour).ambient>0,"Sky failed at hour "+hour);
        }
        Debug.Log($"WEATHER OK 80 transitions, rain={rain} storms={storm} fog={fog}, replay + clock + console lock");

        var mode=Physics.simulationMode;
        Physics.simulationMode=SimulationMode.Script;
        try
        {
            float dry=Corner(1), wet=Corner(new Weather{rain=.5f}.Grip);
            Debug.Log($"WEATHER TURN dry={dry:F3} wet={wet:F3} degrees peak sideslip");
            Require(wet>dry,"Rain did not increase sideslip.");
        }
        finally { Physics.simulationMode=mode; }
    }

    static float Corner(float ratio)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/HaulTest.unity");
        var trial=Object.FindAnyObjectByType<HaulTrial>();
        var car=trial.driver.vehicleRB;
        var wheels=car.GetComponentsInChildren<WheelCollider>();
        var tires=new RoadGrip(car);
        Require(wheels.Length==6 && wheels.All(w=>Mathf.Abs(w.radius-.46805f)<.0001f),"Incorrect wheel setup.");
        var pad=GameObject.CreatePrimitive(PrimitiveType.Cube);
        pad.transform.localScale=new Vector3(400,2,400);
        pad.transform.position=new Vector3(500,-1,0);
        car.position+=Vector3.right*500;
        car.interpolation=RigidbodyInterpolation.None;
        Physics.SyncTransforms();
        float dt=Time.fixedDeltaTime;
        for(int n=0;n<60;n++) Physics.Simulate(dt);
        car.linearVelocity=Vector3.forward*14;
        for(int n=0;n<45;n++) Physics.Simulate(dt);
        float peak=0;
        for(int n=0;n<70;n++)
        {
            tires.Apply(ratio);
            float steer=Mathf.Min(18,n*1.3f);
            trial.driver.frontRightWheelCollider.steerAngle=steer;
            trial.driver.frontLeftWheelCollider.steerAngle=steer;
            Physics.Simulate(dt);
            Vector3 local=Quaternion.Inverse(car.rotation)*car.linearVelocity;
            peak=Mathf.Max(peak,Mathf.Atan2(Mathf.Abs(local.x),local.z)*Mathf.Rad2Deg);
        }
        return peak;
    }
}
