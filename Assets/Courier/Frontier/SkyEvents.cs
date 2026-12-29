using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Courier
{
    // A world-direction sky layer, behind the rain and opaque silhouettes.
    // It shares the forecast clock but never consumes the weather RNG.
    [DefaultExecutionOrder(200)]
    public sealed class SkyEvents : MonoBehaviour
    {
        HaulTrial game;
        Mesh triangle;
        MeshRenderer sky;
        Material light;
        AudioSource thunder;
        AudioClip roll;
        readonly System.Random random=new(84161);
        float elapsed,wait=5,age=5;
        bool fork;

        public void Setup(HaulTrial trial)
        {
            game=trial;
            var layer=new GameObject("Beyond the aerials");
            layer.transform.SetParent(game.chase.transform,false);
            triangle=new Mesh {
                name="Far sky",hideFlags=HideFlags.DontSave,
                vertices=new[]{new Vector3(-1,-1,0),new Vector3(-1,3,0),new Vector3(3,-1,0)},
                triangles=new[]{0,1,2},bounds=new Bounds(Vector3.forward,Vector3.one*6)
            };
            triangle.UploadMeshData(true);
            layer.AddComponent<MeshFilter>().sharedMesh=triangle;
            sky=layer.AddComponent<MeshRenderer>();
            sky.enabled=false;
            sky.shadowCastingMode=ShadowCastingMode.Off;
            sky.receiveShadows=false;
            sky.lightProbeUsage=LightProbeUsage.Off;
            light=CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("SkyEvent"));
            light.SetTexture("_Veil",Resources.Load<Texture2D>("CloudVeil"));
            sky.sharedMaterial=light;
            thunder=layer.AddComponent<AudioSource>();
            thunder.playOnAwake=false;
            thunder.clip=roll=Thunder();
        }

        // Low-pass the crack, remove subsonic drift and let two broad echoes
        // roll off the surrounding hills. Generate once, outside audio callbacks.
        static AudioClip Thunder()
        {
            const int rate=12000;
            var samples=new float[rate*4];
            var noise=new System.Random(935);
            float crack=0,bass=0,low=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=(float)i/rate;
                crack+=.26f*((float)noise.NextDouble()*2-1-crack);
                bass+=.059f*(crack-bass);
                low+=.017f*(bass-low);
                float echo=Exp(-1.9f*t)+.63f*Exp(-Abs(t-.65f)*3)+.42f*Exp(-Abs(t-1.79f)*2.4f);
                float envelope=Clamp01(t*13)*Clamp01(8-2*t)*echo;
                samples[i]=envelope*(2.5f*(bass-low)+.22f*crack*Exp(-5*t));
            }
            var clip=AudioClip.Create("Distant thunder",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        float Roll(float a,float b) => Lerp(a,b,(float)random.NextDouble());

        void Strike()
        {
            var view=game.chase.transform.forward;
            float yaw=Atan2(view.x,view.z)+Roll(-.82f,.82f);
            fork=Roll(0,1)<.67f;
            light.SetVector("_Strike",new Vector4(Sin(yaw),Cos(yaw),Roll(.32f,.49f),Roll(2,88)));
            thunder.volume=game.Weather.Current.Storm*(fork?.28f:.19f);
            thunder.pitch=Roll(.83f,1.12f);
            thunder.PlayDelayed(Roll(2.1f,4.7f));
            age=0;
            wait=Roll(14,34);
        }

        void LateUpdate()
        {
            if(!game || Time.deltaTime<=0 || game.chase.cullingMask==0) return;
            var weather=game.Weather.Current;
            var clock=game.State.climate;
            float hour=(float)clock.hour;
            elapsed+=Time.deltaTime;

            // A single drifting window each night, continuous over midnight and
            // save/load. Most of the time the weather hides some or all of it.
            int night=clock.day-(hour<12?1:0);
            float peak=21.4f+Repeat(night*.618034f,1)*5.7f;
            float distance=Abs((hour<12?hour+24:hour)-peak);
            float window=1-SmoothStep(0,1,(distance-.48f)/.87f);
            float clear=1-SmoothStep(0,1,(weather.cover+weather.fog+weather.rain)*1.65f);
            float band=window*clear;

            float sheet=0,bolt=0;
            if(weather.Storm>.01f)
            {
                if((wait-=Time.deltaTime)<=0) Strike();
                age+=Time.deltaTime;
                // One soft rise and a longer afterglow, with no second strike.
                float pulse=HaulTrial.Options.noFlashes?0:SmoothStep(0,1,age/.17f)*weather.Storm;
                sheet=pulse*(1-SmoothStep(0,1,(age-.17f)/1.07f));
                if(fork) bolt=pulse*(1-SmoothStep(0,1,(age-.17f)/.51f));
            }
            else age=5;

            sky.enabled=band+sheet>.001f;
            if(sky.enabled) light.SetVector("_Energy",new Vector4(band,sheet,bolt,elapsed));
        }

        void OnDestroy()
        {
            if(sky) CoreUtils.Destroy(sky.gameObject);
            CoreUtils.Destroy(light);
            CoreUtils.Destroy(triangle);
            CoreUtils.Destroy(roll);
        }
    }
}
