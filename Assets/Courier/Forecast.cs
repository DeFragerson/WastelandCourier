using System;
using UnityEngine;

namespace Courier
{
    // Front IDs, weather channels and elapsed seconds survive a round trip through
    // WorldState. Effects consume this data independently of how a front started.
    [Serializable]
    public sealed class ClimateState
    {
        public double hour=15;
        public int day=1;
        public float rate=1;
        public bool automatic=true;
        public uint seed;
        public string front="clear";
        public float strength, remaining, transition, duration;
        public Weather from, target;
        public Weather Current => duration<=0 ? target : Weather.Blend(from,target,Mathf.SmoothStep(0,1,transition/duration));
        public string Description => front=="rain" && strength>=Weather.StormThreshold ? "storm" : front;
        public string Clock => $"{(int)hour:00}:{(int)(hour*60+1e-8)%60:00}";
    }

    [Serializable]
    public struct Weather
    {
        public const float StormThreshold=.75f;
        public float rain, fog, cover;
        internal bool Wet => rain>.001f;
        public float Grip => Wet ? .85f : 1f;
        public float Storm => Mathf.SmoothStep(0,1,Mathf.InverseLerp(.64f,.88f,rain));

        public static Weather Blend(Weather a,Weather b,float t) => new()
        {
            rain=Mathf.Lerp(a.rain,b.rain,t),
            fog=Mathf.Lerp(a.fog,b.fog,t),
            cover=Mathf.Lerp(a.cover,b.cover,t)
        };
    }

    [Serializable]
    public struct Front
    {
        public string id;
        [Min(0)] public float weight;
        public Vector2 intensity;
        public Weather peak;
        public Weather Sample(float amount) => Weather.Blend(default,peak,Mathf.Clamp01(amount));
    }

    public sealed class Forecast
    {
        public readonly ClimateState state;
        readonly SkyProfile profile;
        public Forecast(ClimateState data,SkyProfile source)
        {
            state=data;
            profile=source;
            if(state.seed!=0) return;
            state.seed=(uint)UnityEngine.Random.Range(1,int.MaxValue);
            state.hour=source.startHour;
            state.remaining=Range(profile.clearSeconds);
        }

        float Random01()
        {
            // Keep the schedule independent of particle and gameplay randomness.
            uint n=state.seed;
            n^=n<<13;
            n^=n>>17;
            n^=n<<5;
            state.seed=n;
            return (n>>8)/16777216f;
        }
        float Range(Vector2 range) => Mathf.Lerp(range.x,range.y,Random01());

        public void Advance(float dt)
        {
            if(dt<=0) return;
            state.hour+=dt*state.rate*24.0/(60.0*Math.Max(1,profile.dayMinutes));
            while(state.hour>=24) { state.hour-=24; state.day++; }
            if(state.automatic)
            {
                // Spend only the part of the frame after a boundary on the
                // next fade, including when simulating a long interval in tools.
                while(dt>=state.remaining)
                {
                    state.transition=state.duration;
                    dt-=state.remaining;
                    Next();
                }
                state.remaining-=dt;
            }
            state.transition=Mathf.Min(state.duration,state.transition+dt);
        }

        float FrontSeconds() => Range(state.front=="clear" ? profile.clearSeconds : profile.eventSeconds);

        public void Auto()
        {
            state.automatic=true;
            state.remaining=FrontSeconds();
        }

        public void Next()
        {
            state.automatic=true;
            if(state.front=="clear")
            {
                float total=0;
                foreach(var f in profile.fronts) total+=Mathf.Max(0,f.weight);
                float roll=Random01()*total;
                foreach(var f in profile.fronts)
                {
                    roll-=Mathf.Max(0,f.weight);
                    if(roll>=0) continue;
                    Set(f.id,f.Sample(Range(f.intensity)),profile.fadeSeconds);
                    return;
                }
            }
            Set("clear",default,profile.fadeSeconds);
        }

        public bool Force(string id,float amount)
        {
            if(id=="clear") Set("clear",default,0);
            else
            {
                int i=Array.FindIndex(profile.fronts,f=>f.id==id);
                if(i<0) return false;
                Set(id,profile.fronts[i].Sample(amount),0);
            }
            state.automatic=false;
            state.remaining=0;
            return true;
        }

        void Set(string id,Weather target,float seconds)
        {
            state.from=state.Current;
            state.target=target;
            state.front=id;
            state.strength=Mathf.Max(target.rain,target.fog);
            state.transition=0;
            state.duration=seconds;
            state.remaining=seconds+Mathf.Max(1,FrontSeconds());
        }
    }
}
