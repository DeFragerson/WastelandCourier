using UnityEngine;
using UnityEngine.Rendering;
using static Courier.Enamel;
using static UnityEngine.Mathf;

namespace Courier
{
    // The upper deck of the broken T6 viaduct is 23 * .69 m above its
    // surveyed origin. Run west to east, from the lost span over the truss.
    internal sealed class NightTrain
    {
        internal Vector2 lookout => Basin.Roads[49].At(936);
        internal Vector3 subject { get; private set; }
        internal static NightTrain Build(OutpostLife shop,Transform world) => new(shop,world);

        readonly Transform track, train, rods;
        readonly Mesh mist;
        const int Quads=16+24+32+16+16+2; // rails, mist, steam, cinders, beam, lens
        readonly Vector3[] points=new Vector3[Quads*4], corners=new Vector3[Quads*4];
        readonly Color[] tints=new Color[Quads*4];
        int count;

        NightTrain(OutpostLife shop,Transform world)
        {
            track=new GameObject("The empty train").transform;
            track.SetParent(world,false);
            track.SetLocalPositionAndRotation(new Vector3(-862,Landscape.Height(-862,-1292)+23*.69f+.3f,-1292),
                Quaternion.Euler(0,2.81f*Rad2Deg-180,0));
            var yard=new Yard(shop,track,"Night mail",Vector3.zero,Quaternion.identity);
            train=yard.Express(out rods);
            var enamel=new MaterialPropertyBlock();
            enamel.SetFloat("_Bulb",.32f);
            foreach(var r in train.GetComponentsInChildren<MeshRenderer>())
            {
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.SetPropertyBlock(enamel,0);
            }

            // The same world-space transparent ink as chimney smoke, with
            // one dynamic batch for steam, the headlamp and both rails.
            var assets=track.gameObject.AddComponent<LandscapeAssets>();
            mist=assets.Own(new Mesh {name="Last crossing"});
            mist.MarkDynamic();
            var indices=new int[Quads*6];
            for(int i=0,k=0;i<Quads*4;i+=4,k+=6)
            {
                indices[k]=indices[k+3]=i;
                indices[k+1]=i+1;
                indices[k+2]=indices[k+4]=i+2;
                indices[k+5]=i+3;
            }
            mist.vertices=points;
            mist.SetTriangles(indices,0,false);
            mist.bounds=new Bounds(Vector3.up*6,new Vector3(200,42,24));
            var dye=assets.Own(new Material(Resources.Load<Shader>("RigDust")));
            assets.Render("Witch light",mist,dye,false);
            Show(-1);
        }

        internal void Show(float seconds)
        {
            float t=seconds<0 ? 0 : Repeat(seconds,30);
            float rise=SmoothStep(0,1,Min(t,28-t)/4);
            bool on=rise>.003f;
            if(track.gameObject.activeSelf!=on) track.gameObject.SetActive(on);
            subject=Vector3.zero;
            if(!on) return;
            // The vanishing point follows the track. At either end the
            // whole consist dwindles to a single spark in the mist.
            float x=(t-14)*3.95f;
            train.localPosition=new Vector3(x,0,0);
            train.localScale=Vector3.one*rise;
            rods.localPosition=new Vector3(Sin(x),Cos(x),0)*.55f;
            if(rise>.78f) subject=train.TransformPoint(2,3.48f,0);
            Steam(t,rise);
        }

        void Ink(Vector3 p,Color c,float x=.5f,float y=0,float r=0)
        {
            points[count]=p;
            corners[count]=new Vector3(x,y,r);
            tints[count++]=c;
        }

        void Wisp(float x,float y,float z,float radius,Color c)
        {
            var p=train.TransformPoint(x,y,z);
            Ink(p,c,-1,-1,radius); Ink(p,c,1,-1,radius);
            Ink(p,c,1,1,radius); Ink(p,c,-1,1,radius);
        }

        // Fade each transparent ribbon into the night at its far edge.
        void Ribbon(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,float fade)
        {
            Ink(train.TransformPoint(a),tint);
            Ink(train.TransformPoint(b),tint);
            tint.a*=fade;
            Ink(train.TransformPoint(c),tint);
            Ink(train.TransformPoint(d),tint);
        }

        void Steam(float t,float scale)
        {
            count=0;
            // RigDust applies the ambient light in the vertex stage. Restore
            // the self-lit part of the vapour, keeping the low moonlit blue.
            var sky=Shader.GetGlobalVector("_CourierLight");
            Color Lamp(float r,float g,float b,float a) =>
                new(r/Max(.06f,sky.x),g/Max(.06f,sky.y),b/Max(.09f,sky.z),a*scale);
            var ice=Lamp(.15f,.77f,.93f,.84f);
            for(int side=-1;side<=1;side+=2)
            for(int dir=-1;dir<=1;dir+=2)
            {
                float z=side*.93f;
                for(int i=0;i<2;i++)
                {
                    float a=i==0?0:18*dir, b=i==0?18*dir:35*dir;
                    Ribbon(new(a,-.17f,z),new(a,0,z),new(b,0,z),new(b,-.17f,z),ice,1-i);
                    Ribbon(new(a,0,z-.088f),new(a,0,z+.088f),new(b,0,z+.088f),new(b,0,z-.088f),ice,1-i);
                }
            }
            for(int i=0;i<24;i++)
            {
                float x=Repeat(i*2.78f-3.95f*t,66)-33;
                float age=Abs(x)/33;
                Wisp(x,-.22f+.21f*Sin(i*3+t),.98f*(i%2==0?1:-1),1.94f*scale,
                    Lamp(.082f,.59f,.83f,.2f*(1-age*age)));
            }
            // Faceted exhaust unrolls in the wake, carrying a few cinders.
            for(int i=0;i<32;i++)
            {
                float age=Repeat(t/6.8f+i/32f,1);
                float eddy=Sin(age*17+t*.93f),heat=Max(0,1-age*5);
                Wisp(12.78f-age*30,5.72f+7.4f*Sqrt(age)+eddy*age*1.55f,(eddy+1.6f)*age,
                    (.82f+age*(4.16f+.75f*eddy))*scale,
                    Lamp(.27f+.49f*heat,.62f-.14f*heat,.81f-.48f*heat,.58f*(1-age)));
                if(i%2==0)
                {
                    float spark=Repeat(age*2.2f+i*.74f,1);
                    Wisp(12.8f-14*spark,5.7f+6.7f*Sqrt(spark),.8f*Sin(i*23+spark*8),
                        .177f*scale,Lamp(1,.51f,.12f,1-spark));
                }
            }
            for(int i=0;i<16;i++)
            {
                float spread=i<8?.18f:.048f;
                Vector3 Rim(float a,float d) => new(15.11f+d,3.78f-d*.09f+
                    (.3f+spread*d)*Sin(a),(.3f+spread*d)*Cos(a));
                float a=i*PI/4,b=(i+1)*PI/4;
                Ribbon(Rim(a,0),Rim(b,0),Rim(b,17),Rim(a,17),Lamp(1,.67f,.28f,.177f),0);
            }
            Wisp(15.27f,3.78f,0,2.6f*scale,Lamp(1,.52f,.14f,.38f));
            Wisp(15.22f,3.78f,0,1.03f*scale,Lamp(1,.87f,.55f,.96f));
            mist.SetVertices(points,0,count,MeshUpdateFlags.DontRecalculateBounds);
            mist.SetUVs(0,corners);
            mist.SetColors(tints);
        }
    }

    internal sealed partial class Yard
    {
        internal Transform Express(out Transform rods)
        {
            // One frame shared by locomotive, coal tender and sorting coach.
            Box(Tar,-1,.92f,0,31.2f,.35f,.92f);
            foreach(float x in new[]{-16.92f,-15.53f,-8.64f,-7.25f,-3.7f,-2.38f,.46f,1.78f,3.5f,12.42f,13.87f})
            {
                Pipe(Coal,V(x,.58f,-1.21f),V(x,.58f,1.21f),.58f,12);
                Pipe(Zinc,V(x,.58f,-1.26f),V(x,.58f,1.26f),.25f);
            }
            // The three crankpins describe the same circle, so the two
            // coupling rods can move together as one very small mesh.
            for(int i=0;i<3;i++)
            {
                float x=5.55f+2.16f*i;
                Pipe(Mist,V(x,1,-1.19f),V(x,1,1.19f),1,16);
                Pipe(Claret,V(x,1,-1.22f),V(x,1,1.22f),.89f,16);
                Pipe(Coal,V(x,1,-1.25f),V(x,1,1.25f),.68f,12);
                Pipe(Copper,V(x,1,-1.29f),V(x,1,1.29f),.31f);
            }
            rods=Joint("Coupling rods",Vector3.zero,p=>{
                for(int s=-1;s<=1;s+=2)
                {
                    p.Box(Paper,7.71f,1,1.39f*s,4.42f,.17f,.12f);
                    for(int i=0;i<3;i++)
                    {
                        float x=5.55f+2.16f*i;
                        p.Pipe(Amber,V(x,1,s*1.24f),V(x,1,s*1.51f),.18f);
                    }
                }
            });
            Box(Teal,8.64f,1.53f,0,11.98f,.45f,2.17f);
            Box(Claret,8.64f,1.88f,0,12.1f,.32f,3.17f);
            Pipe(Forest,V(5.25f,3.04f,0),V(13.18f,3.04f,0),1.29f,14);
            Pipe(Tar,V(13.15f,3.04f,0),V(14.54f,3.04f,0),1.34f,14);
            foreach(float x in new[]{6.83f,8.79f,10.75f,12.71f,14.5f})
                Pipe(Wheat,V(x-.067f,3.04f,0),V(x+.067f,3.04f,0),1.37f,14);
            Pipe(Coal,V(14.53f,3.04f,0),V(14.76f,3.04f,0),1.12f,14);
            Pipe(Copper,V(14.58f,3.78f,0),V(15.07f,3.78f,0),.54f);
            using(Tilt(V(15.07f,3.78f,0),0,0,-90))
                Drum(Candle,0,0,0,.423f,.12f,lit:true);
            Drum(Tar,12.78f,4.83f,0,.52f,1.32f,10,.37f);
            Drum(Coal,12.78f,5.49f,0,.46f,.42f,10,.67f);
            Drum(Wheat,12.78f,5.71f,0,.69f,.13f);
            Drum(Oiled,9.45f,4.25f,0,.53f,.89f);
            Drum(Copper,9.45f,4.78f,0,.54f,.24f,10,.31f);
            Drum(Copper,7.09f,4.52f,0,.19f,.81f);
            Box(Teal,4.39f,3.29f,0,3.57f,3.31f,3.15f);
            Box(Tar,4.39f,5.04f,0,4.16f,.31f,3.6f);
            Box(Mist,4.39f,5.24f,0,3.89f,.18f,3.12f);
            Box(Red,14.6f,1.37f,0,.46f,.46f,3.48f);
            for(int i=-4;i<=4;i++)
                Beam(Iron,V(14.5f,1.31f,.38f*i),V(15.59f,.26f,.42f*i),.19f);

            // Half-full bunker behind the cab.
            Box(Tar,-.95f,1.32f,0,6.49f,.38f,3.25f);
            Box(Navy,-.95f,2.34f,0,6.26f,1.75f,3.12f);
            for(int i=-2;i<=2;i++)
                Drum(Coal,-.91f+i*1.02f,3.18f,0,1.28f,1.52f-i*i*.17f,6,.44f);

            Box(Claret,-12,2.56f,0,13.48f,3.2f,3.21f);
            Box(Tar,-12,4.25f,0,13.85f,.3f,3.59f);
            Box(Sage,-12,4.54f,0,13.73f,.31f,3.17f);
            Box(Mist,-12,4.77f,0,13.58f,.19f,2.32f);
            for(int s=-1;s<=1;s+=2)
            {
                float z=s*1.64f;
                Glow(Candle,14.83f,1.74f,s*1.4f,.23f,.31f,.31f);
                Box(Wheat,9.76f,2.91f,s*1.31f,7.82f,.14f,.1f);
                Glow(Amber,4.59f,3.97f,z,2.24f,1.31f,.138f);
                Box(Tar,4.26f,3.97f,s*1.74f,.15f,1.36f,.12f);
                Box(Coal,5.16f,3.51f,s*1.78f,.52f,.51f,.19f);
                Box(Coal,5.22f,3.92f,s*1.78f,.38f,.43f,.24f);
                Box(Coal,5.31f,4.14f,s*1.78f,.59f,.14f,.28f);
                Glow(Straw,-.95f,1.79f,z,6.24f,.097f,.09f);
                using(Place(-.95f,z,s>0?180:0))
                    Letter("POST",Navy,Honey,0,2.52f,-.025f,3.32f,1.11f,true);
                Glow(Red,-18.75f,2.12f,s*1.28f,.145f,.44f,.31f);
                Glow(Amber,-12,1.53f,z,13.43f,.14f,.12f);
                Box(Oiled,-17.21f,2.64f,z,1.57f,2.75f,.12f);
                Glow(Honey,-17.21f,3.17f,z*1.06f,1.02f,1.23f,.11f);
                for(int i=0;i<6;i++)
                {
                    float x=-15.44f+i*1.737f;
                    using(Place(x,z,s>0?180:0)) MailWindow(i);
                }
            }
            Finish();
            return root;
        }

        void MailWindow(int i)
        {
            Box(Tar,0,3.1f,-.03f,1.56f,1.79f,.12f);
            if(i==2) return;
            Glow(i==1||i>=4?Amber:Candle,0,3.1f,-.12f,1.31f,1.51f,.095f);
            if(i==0 || i==3)
            {
                Box(Coal,.16f,2.63f,-.21f,.64f,.6f,.17f);
                Box(Coal,.12f,3.11f,-.22f,.44f,.52f,.19f);
            }
            if(i!=4) return;
            // A passenger with a punched ticket, just outside the sill.
            Box(Navy,-.19f,2.51f,-.26f,.55f,.76f,.35f);
            Drum(Coal,-.21f,3.13f,-.29f,.241f,.51f,8,.208f);
            Drum(Coal,-.21f,3.39f,-.29f,.26f,.19f,8,.084f);
            Box(Coal,-.41f,3.06f,-.28f,.21f,.68f,.35f);
            Glow(Red,-.21f,2.88f,-.29f,.56f,.14f,.43f);
            Beam(Navy,V(.04f,2.66f,-.31f),V(.31f,3.27f,-.39f),.19f);
            using(Tilt(V(.34f,3.4f,-.42f),0,0,14))
            {
                Box(Coal,0,0,.021f,.57f,.41f,.084f);
                Glow(Snow,0,0,-.043f,.44f,.29f,.05f);
                Box(Tar,.103f,.018f,-.075f,.097f,.097f,.02f);
            }
        }
    }
}
