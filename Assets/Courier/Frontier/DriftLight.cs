using UnityEngine;

namespace Courier
{
    // The same slow cycle drives the airborne material, light and actual
    // force. Watch for the debris to settle, or risk the crossing at peak.
    internal sealed class DriftLight
    {
        readonly LandscapeAssets assets;
        readonly Mesh flecks;
        readonly Material[] colors=new Material[3];

        public DriftLight(Transform world,int seed)
        {
            var root=new GameObject("Suspended rain");
            root.transform.SetParent(world,false);
            assets=root.AddComponent<LandscapeAssets>();
            var shader=Resources.Load<Shader>("Drift");
            for(int i=0;i<3;i++)
            {
                var m=colors[i]=assets.Own(new Material(shader) { name="Rain in reverse" });
                m.SetFloat("_Kind",i);
                m.SetVector("_Tint",i switch {
                    0=>new Vector4(.23f,.87f,1,1),
                    1=>new Vector4(1,.73f,.25f,1),
                    _=>new Vector4(1,.34f,.24f,1)
                });
            }
            const int count=247;
            var points=new Vector3[count*4];
            var triangles=new int[count*6];
            var rng=new System.Random(seed);
            for(int i=0;i<count;i++)
            {
                float n=i+(float)rng.NextDouble()*.95f;
                int j=i*4;
                points[j]=new(-1,-1,n);
                points[j+1]=new(-1,1,n);
                points[j+2]=new(1,1,n);
                points[j+3]=new(1,-1,n);
                int k=i*6;
                triangles[k]=j;
                triangles[k+1]=triangles[k+3]=j+1;
                triangles[k+2]=triangles[k+5]=j+3;
                triangles[k+4]=j+2;
            }
            flecks=assets.Own(new Mesh {name="Charged dust",vertices=points,triangles=triangles,
                bounds=new Bounds(Vector3.up*5,new Vector3(55,40,55))});
            flecks.UploadMeshData(true);
        }

        internal void Cloud(Vector3 centre,int kind)
        {
            var air=assets.Render("Air",flecks,colors[kind],false);
            air.transform.position=centre;
        }

        internal static float Pulse(Vector3 centre)
        {
            float wave=.5f+.5f*Mathf.Sin(Time.time*.391f+centre.x*.073f+centre.z*.017f);
            return Mathf.SmoothStep(.08f,1,wave);
        }
    }
}
