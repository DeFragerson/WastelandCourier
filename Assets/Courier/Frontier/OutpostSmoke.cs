using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Courier
{
    // A single transparent batch serves every chimney, burn barrel and stack.
    // Absolute positions and corner data follow the truck's RigDust shader.
    sealed class OutpostSmoke
    {
        readonly List<(Vector3 position,float size)> vents=new();
        readonly List<Vector3> points=new(), corners=new();
        readonly List<Color32> tones=new();
        readonly List<int> triangles=new();
        Material material;
        Mesh mesh;
        MeshRenderer renderer;

        public void Add(Vector3 origin,float size) => vents.Add((origin,size));

        void Init(Transform group)
        {
            var go=new GameObject("Chimney smoke");
            go.transform.SetParent(group,false);
            mesh=new Mesh {name="Haze",hideFlags=HideFlags.DontSave};
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            renderer.sharedMaterial=material=CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("RigDust"));
        }

        public void Draw(Transform group,Vector3 eye,float time)
        {
            if(vents.Count==0 || Time.frameCount%2!=0) return;
            points.Clear(); triangles.Clear(); tones.Clear(); corners.Clear();
            foreach(var (origin,size) in vents)
            {
                bool factory=size>1, fire=size<.3f;
                float range=factory?660:fire?150:295;
                if((eye-origin).sqrMagnitude>range*range) continue;
                float phase=time/(factory?12:fire?3:5)+origin.x*.016f;
                for(int i=0;i<11;i++)
                {
                    float age=Mathf.Repeat(phase+i/11f,1);
                    float wind=Mathf.Sin(time*.56f+age*8+origin.z);
                    var p=origin+new Vector3((7+wind)*age*age,age*11,(2.7f-wind)*age*age)*size;
                    var tint=factory?new Color(.074f,.063f,.058f,.19f):new Color(.21f,.21f,.22f,.147f);
                    tint.a*=1-age;
                    Puff(p,size*(.98f+2.5f*age),tint);
                    if(fire && i<3)
                    {
                        float ember=Mathf.Repeat(phase*4+i/3f,1);
                        var offset=new Vector3(.46f*Mathf.Sin(i*2f+ember*4),ember*1.8f,.27f*wind);
                        Puff(origin+offset,.045f,new Color(1,.33f,.058f,1-ember));
                    }
                }
            }
            if(points.Count==0)
            {
                if(renderer) renderer.enabled=false;
                return;
            }
            if(!mesh) Init(group);
            renderer.enabled=true;
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetColors(tones);
            mesh.SetUVs(0,corners);
            mesh.SetTriangles(triangles,0,false);
            mesh.bounds=new Bounds(group.InverseTransformPoint(eye),Vector3.one*1440);
        }

        void Puff(Vector3 p,float r,Color32 tint)
        {
            int n=points.Count;
            for(int j=0;j<4;j++)
            {
                points.Add(p);
                tones.Add(tint);
                corners.Add(new Vector3(j==1||j==2?1:-1,j>1?1:-1,r));
            }
            triangles.Add(n); triangles.Add(n+1); triangles.Add(n+2);
            triangles.Add(n); triangles.Add(n+2); triangles.Add(n+3);
        }

        public void Dispose()
        {
            CoreUtils.Destroy(mesh);
            CoreUtils.Destroy(material);
        }
    }
}
