using System;
using Ezereal;
using UnityEngine;

namespace Courier
{
    [Serializable]
    public sealed class RigState
    {
        public float fuel=Rig.BaseTank, condition=100f;
        public int beams;
        public double metres;
        public int[] levels=new int[Rig.Names.Length];
    }

    // The fleet controller still drives the truck. Sample its actual wheel torque,
    // then supply a dry grip multiplier before WeatherSystem applies the rain.
    [DefaultExecutionOrder(150), DisallowMultipleComponent]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Rig : MonoBehaviour
    {
        public const float BaseTank=42;
        public const int MaxLevel=3;
        // Order is persisted in the driver's record.
        const int Tires=0, Springs=1, Engine=2, Brakes=3, Tank=4, Bed=5;
        public static readonly string[] Names={
            "mud tires","suspension","injectors","air brakes","saddle tank","bed liner"
        };
        public static readonly string[] Descriptions={
            "+9% grip, extra bite on loose ground",
            "less body roll and hard landing wear",
            "+10% pull, +5 km/h, -4% consumption",
            "+12% front brakes and tandem assist",
            "+12 L capacity for longer circuits",
            "+9 points of slip and bounce control"
        };
        static readonly int[] Prices={150,170,240,140,180,165};
        public static int Cost(int index,int currentLevel) =>
            currentLevel>=MaxLevel ? 0 : Prices[index]*(1+currentLevel);

        public float Capacity => BaseTank+12*(state?.levels?[Tank]??0);
        public float PayloadKg { get; private set; }
        public float BurnPerMinute { get; private set; }
        public int Surface { get; private set; }
        public float Grip => traction*Climate.Grip;

        // Planning allowance at a steady working pace. Stops and idling are
        // deliberately excluded. Actual burn uses live wheel torque.
        public float Estimate(Itinerary trip,float payload=-1) =>
            Estimate(trip,payload<0?PayloadKg:payload,state);

        internal static float Estimate(Itinerary trip,float payload,RigState vehicle)
        {
            float litres=0;
            for(int i=1;i<trip.path.Count;i++)
            {
                var a=trip.path[i-1];
                var b=trip.path[i];
                float rise=Landscape.Height(b.x,b.y)-Landscape.Height(a.x,a.y);
                float surface=Basin.KindAt((a+b)*.5f);
                litres+=Vector2.Distance(a,b)*(.0061f+surface*.00092f)+.011f*Mathf.Max(0,rise);
            }
            return litres*(1+Mathf.Min(payload,500)*.00034f)*(1-.04f*vehicle.levels[Engine]);
        }

        Weather Climate => weather && weather.Forecast!=null ? weather.Current : default;

        RigState state;
        WeatherSystem weather;
        EzerealCarController driver;
        EzerealWheelFrictionController friction;
        EzerealLightController lamps;
        Light[] beams;
        Rigidbody body;
        BedResistance resistance;
        CargoHands hands;
        WheelCollider[] wheels;
        JointSpring[] stock;
        FleetAxle trailer;
        RigAudio sound;
        RigWake wake;
        RigFittings fittings;
        float power, speedLimit, brakes, liner;
        float sampleTime, impactDelay, lastVertical, wading, traction=1;
        Vector2 samplePoint;
        bool empty, winching, wasStarted;
        int grounded, equipment;

        public void Setup(HaulTrial game,RigState data)
        {
            state=data??new RigState();
            if(driver) { Refresh(); return; }
            weather=game.Weather;
            driver=game.driver;
            friction=driver.GetComponent<EzerealWheelFrictionController>();
            lamps=driver.GetComponent<EzerealLightController>();
            body=driver.vehicleRB;
            beams=body.GetComponentsInChildren<Light>(true);
            hands=game.GetComponent<CargoHands>();
            trailer=body.GetComponent<FleetAxle>();
            resistance=BedResistance.Bind(body,hands);
            power=driver.horsePower;
            speedLimit=driver.maxForwardSpeed;
            brakes=driver.brakePower;
            liner=resistance.strengthPercent;
            wheels=body.GetComponentsInChildren<WheelCollider>();
            stock=Array.ConvertAll(wheels,w=>w.suspensionSpring);
            if(Application.isPlaying)
            {
                sound=new RigAudio(body.transform,game.State.player);
                wake=new RigWake(body.transform,wheels.Length);
                fittings=new RigFittings(body.transform);
            }
            Refresh();
        }

        System.Collections.IEnumerator Start()
        {
            // Both components can start during a scene handoff. Wait for
            // the lamp controller to finish its all-off startup routine.
            if(!lamps || state.beams==0) yield break;
            int saved=state.beams;
            yield return null;
            lamps.SendMessage(saved==2?"OnHighBeamLight":"OnLowBeamLight");
        }

        internal void RememberBeams()
        {
            state.beams=0;
            foreach(var spot in beams)
                if(spot.type==LightType.Spot && spot.isActiveAndEnabled)
                    state.beams=Mathf.Max(state.beams,spot.range>40?2:1);
        }

        // Always derive settings from the stock values, including after resume,
        // repeated garage visits or an in-place recovery.
        public void Refresh()
        {
            if(state.levels==null || state.levels.Length!=Names.Length)
                Array.Resize(ref state.levels,Names.Length);
            var levels=state.levels;
            for(int i=0;i<levels.Length;i++) levels[i]=Mathf.Clamp(levels[i],0,MaxLevel);
            state.condition=Mathf.Clamp(state.condition,0,100);
            state.fuel=Mathf.Clamp(state.fuel,0,Capacity);
            driver.brakePower=brakes*(1+.12f*levels[Brakes]);
            resistance.strengthPercent=Mathf.Clamp(liner+9*levels[Bed],0,100);
            for(int i=0;i<wheels.Length;i++)
            {
                var spring=stock[i];
                spring.damper*=1+.08f*levels[Springs];
                spring.spring*=1+.025f*levels[Springs];
                wheels[i].suspensionSpring=spring;
            }
            if(empty && state.fuel>0) driver.isStarted=true;
            empty=state.fuel<=0;
            if(empty) StopEngine();
            lastVertical=body.linearVelocity.y;
            grounded=0;
            wading=0;
            Sample(true);
            Tune();
            FitGear(equipment);
        }

        public void FitGear(int bits)
        {
            equipment=bits;
            ShowKit();
        }

        // A trial fit changes only the mesh. The saved inventory, cargo
        // colliders and wheel settings never need a rollback.
        internal void ShowKit(int item=-1)
        {
            int Tier(int id)=>Mathf.Min(MaxLevel,state.levels[id]+(id==item?1:0));
            int bits=item<Names.Length?equipment:equipment|1<<(item-Names.Length);
            fittings?.Fit(Tier(Tires),Tier(Springs),Tier(Engine),Tier(Brakes),Tier(Tank),Tier(Bed),bits);
        }

        internal string Rating(int id,int tier) => id switch {
            Tires=>$"{(1+.09f*tier)*100:0}% road grip",
            Springs=>$"{100+8*tier}% damping",
            Engine=>$"{speedLimit+5*tier:0} km/h",
            Brakes=>$"{100+12*tier}% brakes",
            Tank=>$"{BaseTank+12*tier} L",
            _=>$"{Mathf.Clamp(liner+9*tier,0,100):0}% assist"
        };

        void Sample(bool force=false)
        {
            var p=Basin.XZ(body.position);
            if(force || (p-samplePoint).sqrMagnitude>.36f)
            {
                samplePoint=p;
                Surface=Basin.KindAt(p);
            }
            sampleTime=.15f;
            PayloadKg=0;
            if(!hands) return;
            foreach(var load in hands.Bodies)
                if(load && load.gameObject.activeInHierarchy && !hands.IsHolding(load) &&
                    BedResistance.Contains(body.transform.InverseTransformPoint(load.worldCenterOfMass)))
                    PayloadKg+=load.mass;
        }

        void Tune()
        {
            // Even at zero condition, retain enough launch torque to get a
            // full heavy consignment moving on the 13.6% climb to Northstar.
            float wear=1-Mathf.Clamp01(state.condition/40);
            driver.horsePower=power*(1+.10f*state.levels[Engine])*(1-.27f*wear);
            driver.maxForwardSpeed=(speedLimit+5*state.levels[Engine])*(1-.5f*wear);
            float ground=Surface switch { 0=>1f, 1=>.95f, 2=>.85f, _=>.73f };
            traction=(ground+state.levels[Tires]*(.09f+(1-ground)*.12f))*(1-.10f*wading);
            // At rest PhysX pins zero-torque wheels to the surface. During
            // recovery let the cable overcome static tread friction.
            if(winching) traction=Mathf.Min(.24f,traction);
            if(weather) weather.TireScale=traction;
        }

        void StopEngine()
        {
            if(driver.isStarted) driver.SendMessage("OnStartCar");
            foreach(var wheel in wheels) wheel.motorTorque=0;
            BurnPerMinute=0;
        }

        void FixedUpdate()
        {
            if(state==null) return;
            float dt=Time.fixedDeltaTime;
            if((sampleTime-=dt)<=0) Sample();
            Tune();
            impactDelay-=dt;
            if(empty && driver.isStarted) StopEngine();
            // The original controller only updates motor torque in drive/reverse.
            if(driver.currentGear==AutomaticGears.Neutral)
                foreach(var wheel in wheels) wheel.motorTorque=0;

            var velocity=body.linearVelocity;
            float speed=driver.enabled ? velocity.magnitude : 0;
            float thrust=driver.enabled ? Mathf.Clamp01(Mathf.Abs(driver.frontLeftWheelCollider.motorTorque)/driver.horsePower) : 0;
            if(driver.isStarted)
            {
                float load=1+Mathf.Min(500,PayloadKg)*.00034f;
                float terrain=1+Surface*.085f+wading*.16f;
                // Drive torque falls away near the governor. Distinguish a
                // light pull at road speed from coasting with a closed rack.
                float cruise=thrust>.0001f?.00495f:.00068f;
                float pull=speed*cruise+thrust*(.022f+.00075f*speed)+Mathf.Max(0,velocity.y)*.008f;
                float litres=(.0055f+pull*terrain*load)*(1-.04f*state.levels[Engine]);
                // Let the dashboard needle settle over bumps without smoothing
                // the actual fuel withdrawn on each physics step.
                BurnPerMinute=BurnPerMinute>0 ? Mathf.Lerp(BurnPerMinute,60*litres,1-Mathf.Exp(-4*dt)) : 60*litres;
                state.fuel=Mathf.Max(0,state.fuel-litres*dt);
                if(state.fuel<=0)
                {
                    empty=true;
                    StopEngine();
                }
            }
            else BurnPerMinute=0;

            // The controller ignores a handbrake release on a dead engine.
            // Undo its temporary drift curve on the falling ignition edge.
            if(wasStarted!=driver.isStarted)
            {
                wasStarted=driver.isStarted;
                if(!wasStarted && friction) friction.StopDrifting();
                if(wasStarted && lamps && driver.currentGear==AutomaticGears.Reverse)
                    lamps.ReverseLightsOn();
            }

            var climate=Climate;
            int previous=grounded;
            grounded=0;
            float slip=0;
            if(driver.enabled)
            {
                float assist=driver.frontLeftWheelCollider.brakeTorque*.16f*state.levels[Brakes];
                if(trailer) trailer.left.brakeTorque=trailer.right.brakeTorque=assist;
                int wet=0;
                for(int i=0;i<wheels.Length;i++)
                {
                    if(!wheels[i].GetGroundHit(out var hit)) continue;
                    grounded++;
                    bool water=Landscape.Shallows(hit.point);
                    if(water) wet++;
                    float slide=Mathf.Max(Mathf.Abs(hit.sidewaysSlip),Mathf.Abs(hit.forwardSlip));
                    slip=Mathf.Max(slip,slide);
                    wake?.Tracks(i,hit,body,Surface,speed,slide,climate.rain,water);
                }
                wading=grounded>0 ? wet/(float)grounded : 0;
                if(grounded>0)
                {
                    if(previous==0 && lastVertical< -3.5f) Hit(-lastVertical,true);
                    if(speed>.15f)
                    {
                        float distance=speed*dt;
                        state.metres+=distance;
                        float wear=.00075f+Surface*.0008f*(1-.10f*state.levels[Springs]);
                        state.condition=Mathf.Max(0,state.condition-wear*distance);
                        // The bare wheel solver can coast for hundreds of
                        // metres at walking speed on level asphalt. Allow a
                        // downhill run with a dead engine, with some drag in gear.
                        float drag=.01f*Surface*Surface+.055f*wading;
                        if(!driver.isStarted && !winching)
                            drag+=(driver.currentGear==AutomaticGears.Neutral?.14f:.36f)/Mathf.Max(1,speed);
                        if(drag>0)
                            body.AddForce(-Vector3.ProjectOnPlane(velocity,Vector3.up)*drag,ForceMode.Acceleration);
                    }
                    if(state.levels[Springs]>0)
                    {
                        var roll=Vector3.ProjectOnPlane(body.angularVelocity,body.transform.up);
                        body.AddTorque(-roll*(1.25f*state.levels[Springs]),ForceMode.Acceleration);
                    }
                }
            }
            float shock=Mathf.Abs(velocity.y-lastVertical);
            lastVertical=velocity.y;
            sound?.Drive(driver,speed,thrust,slip,grounded>0,Surface,climate,wading,shock,dt);
            wake?.Exhaust(body,driver.isStarted,thrust,state.condition,dt);
            // Release the wheel solver's parked state during a cable pull.
            // The tiny torque is enough to free the hubs on a dead engine.
            if(winching)
                foreach(var wheel in wheels)
                    if(wheel.motorTorque==0) wheel.motorTorque=.1f;
        }

        void LateUpdate()
        {
            if(Time.deltaTime<=0) return;
            wake?.Draw(Time.deltaTime);
            sound?.Walk();
        }

        void OnCollisionEnter(Collision collision)
        {
            if(!body || !driver.enabled || collision.rigidbody || impactDelay>0) return;
            Hit(collision.impulse.magnitude/body.mass,false);
        }

        void Hit(float severity,bool vertical)
        {
            if(impactDelay>0 || severity<1.5f) return;
            impactDelay=.35f;
            float damage=Mathf.Max(0,severity-2.5f)*(vertical ? 2.4f*(1-.14f*state.levels[Springs]) : 3f);
            state.condition=Mathf.Max(0,state.condition-damage);
            sound?.Impact(severity);
        }

        internal void Echo(int id,Vector3 point) => sound?.Echo(id,point);
        public void Chime(string cue) => sound?.Chime(cue);
        public void SetEffects(bool running,float anomaly,bool door=false)
        {
            bool recovery=running && !door;
            if(winching && !recovery)
                foreach(var wheel in wheels)
                    if(wheel && wheel.motorTorque==.1f) wheel.motorTorque=0;
            winching=recovery;
            sound?.SetEffects(running,anomaly);
            fittings?.Field(anomaly);
        }

        void OnDestroy()
        {
            wake?.Dispose();
            sound?.Dispose();
            fittings?.Dispose();
            if(weather) weather.TireScale=1;
        }
    }
}
