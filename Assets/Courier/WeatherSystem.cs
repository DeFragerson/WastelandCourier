using UnityEngine;
using UnityEngine.Rendering;

namespace Courier
{
    // Runs after the vehicle controller. Handbraking writes its own wheel curves
    // so always retain those slip values and only change the dry stiffness.
    [DefaultExecutionOrder(200)]
    public sealed class WeatherSystem : MonoBehaviour
    {
        public Forecast Forecast { get; private set; }
        public SkyProfile Profile { get; private set; }
        public Color DistanceTint { get; private set; }
        public float Extinction { get; private set; }
        public Weather Current => Forecast.state.Current;
        internal float TireScale { get; set; } = 1;
        internal float Echo { get; set; }
        RoadGrip tires;
        Light sun;
        Material sky,previous;
        RainField rain;
        Vector2 drift;
        static readonly int LightScale=Shader.PropertyToID("_CourierLight");

        public void Setup(ClimateState state,Rigidbody truck,SkyProfile source)
        {
            Forecast=new Forecast(state,source);
            previous=RenderSettings.skybox;
            sun=RenderSettings.sun;
            tires=new RoadGrip(truck);
            rain=new RainField(transform);
            SetSky(source);
        }

        // An anomaly can supply a different palette or even a different sky shader.
        // Keep the same clock, forecast, and lighting when switching back.
        public void SetSky(SkyProfile source)
        {
            if(!source || source==Profile) return;
            Profile=source;
            var old=sky;
            var template=source.skybox ? source.skybox : previous;
            sky=new Material(template){hideFlags=HideFlags.DontSave};
            RenderSettings.skybox=sky;
            CoreUtils.Destroy(old);
            Refresh(0);
        }

        void FixedUpdate()
        {
            if(Forecast!=null) tires.Apply(Current.Grip * TireScale);
        }

        void LateUpdate()
        {
            if(Forecast==null) return;
            Forecast.Advance(Time.deltaTime);
            Refresh(Time.deltaTime);
        }

        void Refresh(float dt)
        {
            var weather=Current;
            float hour=(float)Forecast.state.hour;
            var p=Profile.Evaluate(hour);
            var ray=Profile.Sun(hour);
            float storm=weather.Storm;
            float cover=Mathf.Clamp01(weather.cover+.24f*weather.rain);
            float night=p.stars;
            float light=(p.ambient+.055f*night)*(1-.28f*cover-.12f*storm);
            float dim=Mathf.Lerp(1,.32f,night);
            var slate=new Color(.57f,.63f,.7f)*dim;
            var haze=Color.Lerp(new Color(.755f,.69f,.65f),p.horizon,.42f);
            haze=Color.Lerp(p.horizon,haze,p.ambient);
            var mist=Color.Lerp(slate,new Color(.79f,.79f,.74f)*dim,weather.fog);
            mist*=1-.26f*storm;
            DistanceTint=Color.Lerp(haze,mist,Mathf.Clamp01(cover*1.5f+weather.fog));
            Extinction=weather.fog*(.012f+.065f*weather.fog)+weather.rain*(.006f+.013f*storm);
            // Local marsh light. The forecast, clock, rain and grip continue
            // normally even while the instrument clock has lost its signal.
            if(Echo>0)
            {
                var sea=new Color(.087f,.306f,.306f);
                DistanceTint=Color.Lerp(DistanceTint,sea,Echo);
                mist=Color.Lerp(mist,sea,Echo);
                slate=Color.Lerp(slate,new Color(.044f,.14f,.19f),Echo);
                cover=Mathf.Lerp(cover,1,Echo);
                light=Mathf.Lerp(light,.36f,Echo);
                Extinction=Mathf.Lerp(Extinction,.013f,Echo);
            }

            if(sun)
            {
                sun.transform.rotation=Quaternion.LookRotation(ray.y>=0 ? -ray : ray);
                sun.color=Color.Lerp(p.direct,new Color(.77f,.83f,.93f),cover*.76f);
                sun.intensity=p.power*(1-.86f*cover);
                sun.intensity*=1-Echo*.84f;
                sun.shadowStrength=1-.65f*cover;
            }
            float ambient=Mathf.Sqrt(light);
            RenderSettings.ambientSkyColor=Color.Lerp(new Color(.68f,.75f,.82f),p.zenith,.48f*cover)*ambient;
            RenderSettings.ambientEquatorColor=Color.Lerp(new Color(.56f,.55f,.49f),p.horizon,.37f)*ambient;
            RenderSettings.ambientGroundColor=new Color(.36f,.31f,.27f)*ambient;
            Shader.SetGlobalVector(LightScale,new Vector4(light*(1-.49f*night)*(1-.58f*Echo),light*(1-.24f*night),
                light*(1+.5f*night+.28f*Echo),weather.rain));

            drift+=new Vector2(.0032f,.00085f)*(dt*(1+cover+storm*2));
            if(sky.HasProperty("_Veil"))
            {
                sky.SetVector("_Drift",drift);
                sky.SetVector("_SunRay",ray);
                sky.SetVector("_Front",new Vector4(cover,weather.fog,night,storm));
                sky.SetVector("_Horizon",Color.Lerp(p.horizon,mist,cover));
                sky.SetVector("_Zenith",Color.Lerp(p.zenith,slate*.54f,cover));
                sky.SetVector("_Cloud",Color.Lerp(p.cloud,slate*(1-.36f*storm),cover));
                sky.SetVector("_Mist",mist);
            }
            rain.Step(weather,dt,night);
        }

        void OnDestroy()
        {
            tires?.Apply(1);
            rain?.Dispose();
            if(RenderSettings.skybox==sky) RenderSettings.skybox=previous;
            Shader.SetGlobalVector(LightScale,Vector4.zero);
            CoreUtils.Destroy(sky);
        }
    }

    public sealed class RoadGrip
    {
        readonly WheelCollider[] wheels;
        readonly Vector2[] grip;

        public RoadGrip(Rigidbody truck)
        {
            wheels=truck.GetComponentsInChildren<WheelCollider>();
            grip=new Vector2[wheels.Length];
            for(int i=0;i<wheels.Length;i++)
                grip[i]=new Vector2(wheels[i].forwardFriction.stiffness,wheels[i].sidewaysFriction.stiffness);
        }

        public void Apply(float scale)
        {
            for(int i=0;i<wheels.Length;i++)
            {
                var wheel=wheels[i];
                if(!wheel) continue;
                var f=wheel.forwardFriction;
                var s=wheel.sidewaysFriction;
                float x=grip[i].x*scale, y=grip[i].y*scale;
                if(f.stiffness!=x) { f.stiffness=x; wheel.forwardFriction=f; }
                if(s.stiffness!=y) { s.stiffness=y; wheel.sidewaysFriction=s; }
            }
        }
    }
}
