using UnityEngine;
using UnityEngine.Rendering;

namespace Courier
{
    // One bounded, world-space batch, independent of the optional particle module.
    // Keep the marks where the rubber met the ground as the suspension moves on.
    sealed class RigWake
    {
        struct Puff
        {
            public Vector3 position, velocity;
            public Color tint;
            public float age, life, size, gravity;
        }
        struct Print
        {
            public Vector3 start, end, right;
            public float life, strength;
        }

        const int Puffs=100, Marks=300, Vertices=4*(Puffs+Marks);
        readonly Puff[] smoke=new Puff[Puffs];
        readonly Print[] tread=new Print[Marks];
        readonly Vector3[] last;
        readonly Vector3[] positions=new Vector3[Vertices];
        readonly Color32[] colors=new Color32[Vertices];
        readonly Vector3[] corners=new Vector3[Vertices];
        readonly int[] triangles=new int[(Puffs+Marks)*6];
        readonly Mesh mesh;
        readonly Material material;
        readonly MeshRenderer renderer;
        readonly System.Random rng=new(8787);
        int cloud, mark, count;
        float exhaustDelay;

        public RigWake(Transform parent,int wheels)
        {
            last=new Vector3[wheels];
            var go=new GameObject("Tire prints and exhaust");
            go.transform.SetParent(parent,false);
            mesh=new Mesh { name="Courier wake", hideFlags=HideFlags.DontSave };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            renderer.sharedMaterial=material=CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("RigDust"));
            renderer.enabled=false;
            for(int i=0,j=0;i<Vertices;i+=4,j+=6)
            {
                triangles[j]=i; triangles[j+1]=i+1; triangles[j+2]=i+2;
                triangles[j+3]=i; triangles[j+4]=i+2; triangles[j+5]=i+3;
            }
        }

        float Chance() => (float)rng.NextDouble();

        public void Tracks(int i,WheelHit hit,Rigidbody body,int surface,float speed,float slip,float rain,bool water)
        {
            var p=hit.point+hit.normal*.019f;
            var q=last[i];
            float gap=(p-q).sqrMagnitude;
            if(gap<.29f*.29f) return;
            last[i]=p;
            if(speed<1 || gap>2.25f) return;
            var local=body.transform.InverseTransformPoint(p);
            bool sliding=slip>.37f, wet=water || rain>.02f;
            if(local.z> -2.1f && !sliding && !water) return;
            if(surface==0 && !sliding && !wet) return;
            if(!water && (surface>0 || sliding))
            {
                tread[mark]=new Print
                {
                    start=q,end=p,right=hit.sidewaysDir*.139f,life=1,
                    strength=(sliding?.55f:.19f)*(1-rain*.56f)
                };
                mark=(mark+1)%Marks;
            }
            if(!water && (speed<2 || Chance()>.64f)) return;
            var drift=body.transform.right*(Mathf.Sign(local.x)*((water?1.5f:.4f)+Chance()));
            float lift=wet ? 1.4f+Chance()*1.1f : .54f+Chance()*.64f;
            Color tint=water ? new(.47f,.61f,.62f) : wet ? new(.44f,.51f,.59f) :
                surface==0 ? new(.28f,.27f,.26f) : new(.53f,.35f,.19f);
            tint.a=water ? .22f*Mathf.Clamp01(speed/6) : (wet?.075f+.1f*rain:.12f)*Mathf.Clamp01(speed/9);
            smoke[cloud]=new Puff
            {
                position=p,velocity=drift+Vector3.up*lift-body.linearVelocity*.047f,
                size=(wet?.31f:.51f)*(.7f+Chance()*.6f),
                life=wet?.48f:.67f+Chance()*.39f,tint=tint,gravity=wet?5:0
            };
            cloud=(cloud+1)%Puffs;
        }

        public void Exhaust(Rigidbody body,bool running,float thrust,float health,float dt)
        {
            if(!running || (exhaustDelay-=dt)>0) return;
            float soot=1-Mathf.Clamp01(health/40);
            exhaustDelay=.185f-.10f*thrust;
            smoke[cloud]=new Puff
            {
                position=body.transform.TransformPoint(1.015f,2.52f,-.187f),
                velocity=new Vector3(.23f+Chance()*.26f,.83f+Chance()*.61f,-.18f)+body.linearVelocity*.31f,
                tint=new Color(.094f,.10f,.117f,.067f+.075f*thrust+.19f*soot),
                size=.298f+.09f*soot+.061f*Chance(),life=.72f+.22f*Chance()
            };
            cloud=(cloud+1)%Puffs;
        }

        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 tint,float size)
        {
            positions[count]=a; positions[count+1]=b; positions[count+2]=c; positions[count+3]=d;
            colors[count]=colors[count+1]=colors[count+2]=colors[count+3]=tint;
            corners[count]=new(-1,-1,size);
            corners[count+1]=new(1,-1,size);
            corners[count+2]=new(1,1,size);
            corners[count+3]=new(-1,1,size);
            count+=4;
        }

        public void Draw(float dt)
        {
            count=0;
            for(int i=0;i<Marks;i++)
            {
                ref var strip=ref tread[i];
                if(strip.life<=0 || (strip.life-=dt/8)<=0) continue;
                var side=strip.right;
                var color=new Color(.041f,.032f,.021f,strip.strength*Mathf.Min(1,strip.life*3));
                Quad(strip.start-side,strip.start+side,strip.end+side,strip.end-side,color,0);
            }
            for(int i=0;i<Puffs;i++)
            {
                ref var puff=ref smoke[i];
                if(puff.age>=puff.life) continue;
                puff.age+=dt;
                puff.velocity.y-=dt*puff.gravity;
                puff.position+=puff.velocity*dt;
                var p=puff.position;
                var tint=puff.tint;
                float age=Mathf.Clamp01(puff.age/puff.life);
                tint.a*=1-age*age;
                Quad(p,p,p,p,tint,puff.size*(.17f+age));
            }
            renderer.enabled=count>0;
            if(count==0) return;
            mesh.Clear();
            mesh.SetVertices(positions,0,count);
            mesh.SetColors(colors,0,count);
            mesh.SetUVs(0,corners,0,count);
            mesh.SetTriangles(triangles,0,count/4*6,0,false);
            // Vertex positions are absolute in the shader. The owner follows the truck.
            mesh.bounds=new Bounds(Vector3.zero,Vector3.one*100);
        }

        public void Dispose()
        {
            if(renderer) CoreUtils.Destroy(renderer.gameObject);
            CoreUtils.Destroy(mesh);
            CoreUtils.Destroy(material);
        }
    }
}
