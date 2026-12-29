using UnityEngine;
using UnityEngine.Rendering;

namespace Courier
{
    // Repeating world-space volume with a single draw. Each seed controls one
    // three-sided streak. Moving or orbiting the camera never drags the drops.
    sealed class RainField
    {
        const int Count=7200;
        readonly GameObject field;
        readonly Material material;
        readonly Mesh mesh;
        readonly AudioSource taps,wind;
        Vector3 offset;
        float windTime;

        public RainField(Transform view)
        {
            field=new GameObject("Rain");
            field.transform.SetParent(view,false);
            field.SetActive(false);
            // Unequal loop lengths keep the drops and gusts out of sync.
            AudioSource Loop(string name)
            {
                var sound=field.AddComponent<AudioSource>();
                sound.clip=Resources.Load<AudioClip>(name);
                sound.loop=sound.playOnAwake=true;
                sound.volume=0;
                return sound;
            }
            taps=Loop("Drizzle");
            wind=Loop("Squall");
            var seed=new System.Random(412);
            var points=new Vector3[Count*3];
            var corner=new Vector2[points.Length];
            var indices=new int[points.Length];
            float Next() => (float)seed.NextDouble();
            for(int i=0;i<points.Length;i+=3)
            {
                points[i]=points[i+1]=points[i+2]=new Vector3(Next(),Next(),Next());
                corner[i]=new Vector2(-1,0);
                corner[i+1]=new Vector2(1,0);
                corner[i+2]=new Vector2(0,1);
                indices[i]=i; indices[i+1]=i+1; indices[i+2]=i+2;
            }
            mesh=new Mesh{name="Rain volume",vertices=points,uv=corner,triangles=indices,
                bounds=new Bounds(Vector3.zero,Vector3.one*100),hideFlags=HideFlags.DontSave};
            mesh.UploadMeshData(true);
            field.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=field.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            material=CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("Rain"));
            renderer.sharedMaterial=material;
        }

        public void Step(Weather weather,float dt,float night)
        {
            bool wet=weather.Wet;
            if(wet!=field.activeSelf) field.SetActive(wet);
            if(!wet) return;
            windTime+=dt;
            float storm=weather.Storm;
            float gust=storm*(1+.25f*Mathf.Sin(windTime*1.41f));
            taps.volume=.21f*Mathf.Sqrt(weather.rain);
            wind.volume=.08f*weather.rain*weather.rain+.096f*gust;
            var velocity=new Vector3(-1.4f-6*gust,-11-6*weather.rain,1.1f+2*gust);
            offset+=velocity*dt;
            offset=new Vector3(Mathf.Repeat(offset.x,40),Mathf.Repeat(offset.y,24),Mathf.Repeat(offset.z,40));
            material.SetVector("_Fall",offset);
            material.SetVector("_Velocity",velocity);
            material.SetVector("_Rain",new Vector4(weather.rain,night,storm,0));
        }

        public void Dispose()
        {
            CoreUtils.Destroy(field);
            CoreUtils.Destroy(mesh);
            CoreUtils.Destroy(material);
        }
    }
}
