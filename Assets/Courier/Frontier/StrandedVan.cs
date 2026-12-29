using UnityEngine;
using static UnityEngine.Mathf;
using static Courier.Enamel;

namespace Courier
{
    // Driven by the capstan. Keeping the suspension visual means a loose case
    // cannot torque the rescue vehicle or disturb a partly completed pull.
    internal sealed class StrandedVan
    {
        internal const float Track=1.036f, Axle=1.72f, Radius=.49f;
        internal static Vector3 Eye => new(0,.93f,-2.99f);
        internal Vector3 Hook => body.position+body.rotation*Eye;
        readonly Transform site;
        readonly Rigidbody body;
        readonly Transform[] wheels;
        readonly float[] bed=new float[4];
        float previous=-1;

        internal StrandedVan(Transform site,Transform shell,Transform[] wheels)
        {
            this.site=site;
            this.wheels=wheels;
            body=shell.gameObject.AddComponent<Rigidbody>();
            body.useGravity=false;
            body.isKinematic=true;
            Pull(0);
        }

        internal static Vector3 Ground(Transform site,float x,float z)
        {
            var p=site.TransformPoint(new Vector3(x,0,z));
            return new Vector3(x,Landscape.Height(p.x,p.z)-site.position.y,z);
        }

        internal static float X(int i) => (i&1)==0?-Track:Track;
        internal static float Z(int i) => i<2?-Axle:Axle;

        internal void Pull(float metres)
        {
            metres=Clamp(metres,0,8);
            if(metres==previous) return;
            previous=metres;
            float z=18-metres;
            float sink=SmoothStep(1,0,metres/2.3f);
            for(int i=0;i<4;i++)
            {
                // The right rear wheel is down in the soft lip of the ditch.
                bed[i]=Ground(site,X(i),z+Z(i)).y-sink*(i==3?.18f:i==1?.082f:.044f);
            }
            float height=(bed[0]+bed[1]+bed[2]+bed[3])*.25f;
            float pitch=Atan2(bed[0]+bed[1]-bed[2]-bed[3],4*Axle)*Rad2Deg;
            float roll=Atan2(bed[1]+bed[3]-bed[0]-bed[2],4*Track)*Rad2Deg;
            var slope=Quaternion.Euler(Clamp(pitch,-8,8),0,Clamp(roll,-9,9));
            body.position=site.TransformPoint(new Vector3(0,height,z));
            body.rotation=site.rotation*slope;
            var spin=Quaternion.Euler(-metres*Rad2Deg/Radius,0,0);
            float rise=(slope*Vector3.up).y;
            for(int i=0;i<4;i++)
            {
                var axle=new Vector3(X(i),Radius,Z(i));
                float travel=bed[i]+Radius-height-(slope*axle).y;
                axle.y+=Clamp(travel/rise,-.21f,.21f);
                wheels[i].SetLocalPositionAndRotation(axle,spin);
            }
        }

        internal void Clear() => site.gameObject.SetActive(false);
    }

    internal sealed partial class Yard
    {
        internal static StrandedVan Stranding(OutpostLife shop,Transform parent,int id,Vector3 road,Quaternion facing)
        {
            string name=id==0?"Tool wagon":id==1?"Night ward":"Wire crew";
            var site=new Yard(shop,parent,name,road,facing);
            site.Ditch(id);
            site.Finish();
            var van=new Yard(shop,site.root,"Tow chassis",V(0,0,18),Quaternion.identity);
            van.ServiceTruck(id,name);
            var wheels=new Transform[4];
            for(int i=0;i<wheels.Length;i++)
            {
                int side=StrandedVan.X(i)<0?-1:1;
                wheels[i]=van.Joint("Split rim",Vector3.zero,w=>w.DitchWheel(side));
            }
            van.Finish();
            return new StrandedVan(site.root,van.root,wheels);
        }

        void Ditch(int id)
        {
            Vector3 Floor(float x,float z) => StrandedVan.Ground(root,x,z);
            var flag=Floor(-3.42f,8.67f);
            using(Place(flag.x,flag.z,0,flag.y))
            {
                RoadSignal("TOW",true);
                for(int s=-1;s<=1;s+=2)
                {
                    Beam(Tar,V(0,.8f,0),V(s*.68f,.016f,.44f),.091f);
                    Beam(Tar,V(0,.8f,0),V(s*.68f,.016f,-.44f),.091f);
                }
                Box(Coal,0,1.46f,-.19f,2.04f,.46f,.13f);
                for(int i=-2;i<=2;i++)
                    using(Tilt(V(.39f*i,1.46f,-.26f),0,0,-24))
                        Glow(Amber,0,0,0,.181f,.44f,.052f);
            }

            var driver=Floor(3.29f,8.94f);
            using(Place(driver.x,driver.z,17,driver.y))
            {
                Traveller(id==0?1:id==1?0:2);
                if(id==1)
                {
                    Box(Salt,-.41f,.39f,-.131f,.49f,.64f,.31f);
                    Glow(Paper,-.41f,.39f,-.297f,.31f,.087f,.026f);
                    Glow(Paper,-.41f,.39f,-.297f,.087f,.31f,.027f);
                }
                LightAt(0,2.21f,-1.29f,6,4);
            }
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<3;i++)
                {
                    var cone=Floor(s*(2.61f-.22f*i),7.23f+i*3.16f);
                    using(Place(cone.x,cone.z,i*77,cone.y))
                    {
                        Box(Coal,0,.059f,0,.51f,.15f,.51f);
                        Drum(Enamel.Flare,0,.43f,0,.218f,.64f,8,.066f);
                        Drum(Paper,0,.51f,0,.152f,.13f,8,.117f,true);
                        Drum(Tar,0,.79f,0,.101f,.13f,8);
                        Glow(Flame,0,.93f,0,.13f,.18f,.14f);
                    }
                }
                // A pair of narrow strips sampled on both edges. The ditch
                // is deepest at the back, where mud ridges hug the wheels.
                float x=s*StrandedVan.Track;
                Vector3 Track(float dx,float z) => Floor(x+s*dx,z)+Vector3.up*.039f;
                var a=Track(-.3f,8.1f);
                var b=Track(.31f,8.1f);
                for(int i=1;i<=24;i++)
                {
                    float z=8.1f+i*.552f;
                    var c=Track(-.29f+.06f*Sin(i*6.4f+s),z);
                    var d=Track(.33f+.095f*Sin(i*2.26f+s),z);
                    var mud=i<8?Pine:i%3==1?Oiled:Boot;
                    var uv=new Rect(life.UV(mud),Vector2.zero);
                    if(s>0) Quad(a,c,d,b,uv,false);
                    else Quad(b,d,c,a,uv,false);
                    for(int n=1;n<=2;n++)
                    {
                        float t=.47f*n;
                        Beam(i%4==1?Soot:Earth,Vector3.Lerp(a,c,t-.22f),Vector3.Lerp(b,d,t),.091f,.032f);
                    }
                    if(i>12)
                    {
                        using(Tilt(d,9,i*31,s*14))
                            Box(i%2==0?Pine:Oiled,0,0,0,.31f,.14f+i*.013f,.55f);
                        if(i%2==0)
                            Box(Stain,d.x+s*.39f,d.y,d.z,.23f,.15f,.21f);
                    }
                    a=c; b=d;
                }
            }
        }

        void DitchWheel(int side)
        {
            float radius=StrandedVan.Radius;
            Pipe(Rubber,V(-.21f,0,0),V(.21f,0,0),radius,16);
            Pipe(Soot,Vector3.zero,V(side*.228f,0,0),.337f,14);
            Pipe(Zinc,Vector3.zero,V(side*.24f,0,0),.255f,12);
            Pipe(Oiled,Vector3.zero,V(side*.275f,0,0),.124f,8);
            for(int i=0;i<16;i++)
            using(Tilt(Vector3.zero,i*22.5f,0,0))
            {
                Box(i%5==0?Oiled:Tar,0,radius-.022f,0,.45f,.064f,.124f);
                if(i%2==0) Box(Coal,side*.244f,.195f,0,.031f,.053f,.056f);
                if(i==0) Box(Wheat,side*.236f,.355f,0,.031f,.084f,.06f);
            }
        }

        void ServiceTruck(int id,string name)
        {
            var cab=id==0?Safety:id==1?Paper:Sage;
            var paint=id==0?Denim:id==1?Paper:Forest;
            var belt=id==0?Safety:id==1?Teal:Amber;
            var lens=id==1?Ice:Flame;
            Box(Tar,0,.64f,0,1.71f,.45f,5.31f);
            Solid(0,.65f,0,2.34f,.75f,5.52f);
            Box(paint,0,1.97f,1.05f,2.39f,1.98f,3.34f,true);
            Box(paint,0,2.93f,1.05f,2.45f,.13f,3.42f);
            Box(cab,0,1.31f,-1.66f,2.29f,.81f,1.96f);
            Solid(0,1.82f,-1.66f,2.29f,1.82f,1.96f);

            // Forward control cab, sloping split screen and external wipers.
            Box(cab,0,2.11f,-1.51f,2.19f,.93f,1.65f);
            using(Tilt(V(0,2.11f,-2.51f),14,0,0))
            {
                Box(cab,0,0,.103f,2.21f,.96f,.36f);
                Box(Rubber,0,0,-.095f,2.09f,.88f,.058f);
                Box(Glass,0,0,-.124f,2.01f,.8f,.023f);
                Box(Slate,0,.19f,-.137f,2.01f,.39f,.012f);
                Box(cab,0,0,-.15f,.048f,.84f,.04f);
                for(int s=-1;s<=1;s+=2)
                {
                    var w=V(.52f*s,-.291f,-.169f);
                    Beam(Tar,w+V(-.32f,-.05f,0),w+V(.32f,.05f,0),.036f);
                    Beam(Tar,w+V(.27f,-.19f,0),w,.035f);
                }
            }
            Box(cab,0,2.615f,-1.66f,2.33f,.16f,1.88f);
            Box(paint,0,2.7f,-1.63f,2.26f,.07f,1.78f);
            Sign(name,0,2.935f,-2.19f,1.94f,.321f,Coal,id==1?Ice:Straw);
            Box(Oiled,0,1.07f,-2.644f,2.29f,.23f,.061f);
            Box(belt,0,1.53f,-2.652f,2.29f,.19f,.067f);
            Box(Coal,0,1.343f,-2.69f,1.13f,.51f,.13f);
            for(int j=0;j<5;j++) Box(Zinc,0,1.155f+.09f*j,-2.764f,1.055f,.035f,.059f);
            Box(Tar,0,.812f,-2.682f,2.47f,.308f,.26f);
            Box(Iron,0,.95f,-2.691f,2.48f,.073f,.28f);
            for(int s=-1;s<=1;s+=2)
            {
                using(Tilt(V(s*.841f,1.323f,-2.696f),90,0,0))
                {
                    Drum(Tar,0,0,0,.227f,.14f,12);
                    Drum(Candle,0,-.063f,0,.164f,.081f,12,.164f,true);
                }
                Glow(Flame,s*1.05f,1.539f,-2.702f,.146f,.087f,.056f);
                Beam(Tar,V(s*1.08f,2.42f,-2.33f),V(s*1.401f,2.23f,-2.43f),.051f);
                Box(Tar,s*1.401f,2.106f,-2.43f,.215f,.389f,.128f);
                Box(Mist,s*1.401f,2.106f,-2.36f,.18f,.336f,.018f);
                for(int j=0;j<3;j++)
                    using(Tilt(V(s*(.433f+j*.281f),.803f,-2.818f),0,0,-23*s))
                        Box(Straw,0,0,0,.134f,.216f,.022f);
                Drum(Tar,s*.89f,2.854f,-1.61f,.15f,.25f);
                Drum(lens,s*.89f,3.086f,-1.61f,.122f,.24f,10,.086f,true);
                for(int i=-1;i<=1;i+=2)
                {
                    float z=i*StrandedVan.Axle;
                    Box(Soot,s*1.085f,1.065f,z,.41f,.11f,1.09f);
                    for(int k=-1;k<=1;k+=2)
                        using(Tilt(V(s*1.099f,.91f,z+k*.594f),k*33,0,0))
                            Box(Soot,0,0,0,.38f,.346f,.106f);
                    Box(Rubber,s*1.053f,.606f,z+.693f,.426f,.553f,.046f);
                }
                Box(Tar,s*1.047f,.752f,0,.32f,.449f,1.93f);
                Box(Zinc,s*1.124f,.564f,-.59f,.42f,.084f,1.038f);
                Box(Tar,s*1.11f,2.102f,-1.594f,.053f,.832f,1.26f);
                Box(Glass,s*1.14f,2.102f,-1.594f,.022f,.747f,1.175f);
                Box(cab,s*1.149f,2.101f,-1.962f,.037f,.84f,.066f);
                Box(belt,s*1.15f,1.53f,-1.659f,.043f,.19f,1.962f);
                Box(Tar,s*1.183f,1.539f,-.939f,.063f,.08f,.259f);
                using(Place(s*1.196f,1.05f,-90*s)) ServicePanel(id,name,belt);
            }

            // The cable terminates inside this illuminated shackle.
            Box(Coal,0,.933f,-2.855f,.54f,.381f,.133f);
            Box(Ochre,0,1.086f,-2.919f,.212f,.13f,.194f);
            for(int i=0;i<10;i++)
                using(Tilt(StrandedVan.Eye,0,0,36*i))
                    Glow(Amber,0,.162f,0,.112f,.088f,.108f);
            LightAt(0,1.86f,-3.47f,7,4);

            using(Place(0,2.726f,180))
            {
                for(int s=-1;s<=1;s+=2)
                {
                    Box(Iron,.554f*s,1.97f,0,1.083f,1.792f,.036f);
                    Box(paint,.554f*s,1.97f,-.018f,1.015f,1.71f,.041f);
                    Box(belt,.554f*s,1.53f,-.053f,1.015f,.195f,.045f);
                    Box(Zinc,.213f*s,1.53f,-.089f,.246f,.06f,.05f);
                    Box(Glass,s*.563f,2.39f,-.055f,.796f,.51f,.048f);
                    Glow(Signal,s*1.021f,.84f,-.091f,.24f,.187f,.055f);
                }
                Box(Tar,0,.79f,-.038f,2.4f,.3f,.134f);
                Letter(id==0?"A3-76":id==1?"A5-27":"R4-48",Paper,Coal,0,.792f,-.113f,.693f,.2f);
            }
            using(Place(0,1.061f,0,2.992f)) ServiceRoof(id);
        }

        void ServicePanel(int id,string name,Enamel belt)
        {
            Box(belt,0,1.53f,0,3.34f,.19f,.043f);
            Box(Soot,0,1.142f,0,3.34f,.081f,.043f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(Soot,s*1.612f,1.98f,0,.089f,1.95f,.076f);
                Box(Zinc,s*1.612f,1.52f,-.049f,.114f,.259f,.05f);
                Glow(Amber,s*1.527f,2.8f,-.04f,.103f,.085f,.032f);
            }
            if(id==0)
            {
                for(int n=-1;n<=1;n++)
                {
                    Box(Navy,n*.963f,1.776f,-.041f,.9f,1.045f,.08f);
                    for(int i=0;i<3;i++)
                    {
                        float y=1.445f+i*.33f;
                        Box(i==2?Safety:Blue,n*.963f,y,-.086f,.834f,.289f,.072f);
                        Box(Tar,n*.963f,y+.045f,-.135f,.339f,.058f,.049f);
                    }
                }
                for(int s=-1;s<=1;s+=2)
                    using(Tilt(V(s*1.249f,2.486f,-.076f),0,0,s*46)) Spanner();
                Letter(name,Navy,Straw,0,2.59f,-.031f,1.963f,.335f);
            }
            else if(id==1)
            {
                Box(Teal,0,2.125f,-.039f,1.049f,1.098f,.067f);
                Glow(Paper,0,2.125f,-.081f,.826f,.257f,.043f);
                Glow(Paper,0,2.125f,-.082f,.254f,.826f,.043f);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(Tar,s*1.03f,2.29f,-.021f,.832f,.638f,.08f);
                    Glow(Peach,s*1.03f,2.29f,-.057f,.767f,.579f,.048f);
                    for(int i=-2;i<=2;i++) Box(Plaster,s*1.03f,2.27f+i*.099f,-.081f,.771f,.05f,.021f);
                }
            }
            else
            {
                Box(Pea,0,2.154f,-.048f,2.901f,.891f,.135f);
                for(int s=-1;s<=1;s+=2)
                {
                    for(int i=-2;i<=2;i++)
                        Box(Forest,s*1.087f,2.154f+i*.122f,-.13f,.51f,.064f,.04f);
                    for(int i=0;i<3;i++)
                        using(Tilt(V(s*(.8f+i*.243f),1.53f,-.036f),0,0,s*24))
                            Box(Coal,0,0,0,.107f,.205f,.023f);
                }
                Letter(name,Forest,Paper,0,2.157f,-.123f,1.431f,.29f);
            }
        }

        void ServiceRoof(int id)
        {
            if(id==0)
            {
                // Extension ladder, acetylene bottle and lengths of pipe.
                for(int s=-1;s<=1;s+=2)
                {
                    Box(Tar,0,.103f,s*1.306f,2.271f,.19f,.104f);
                    Box(Zinc,.56f+s*.34f,.294f,-.421f,.083f,.167f,3.991f);
                    Box(Boot,.557f,.399f,s*1.291f,.862f,.077f,.105f);
                    Box(Boot,-.561f,.642f,s*.876f,.803f,.096f,.096f);
                    for(int i=-1;i<=1;i+=2)
                        Box(Boot,-.561f+.366f*i,.362f,s*.876f,.07f,.556f,.096f);
                    Pipe(Rust,V(-.56f+s*.157f,.348f,-1.869f),V(-.56f+s*.157f,.348f,1.502f),.132f);
                }
                for(int n=0;n<11;n++) Box(Iron,.557f,.287f,-2.321f+n*.361f,.619f,.075f,.078f);
                Pipe(Oxide,V(-.561f,.538f,-.993f),V(-.561f,.538f,1.248f),.131f,10);
                Pipe(Brass,V(-.561f,.538f,-1.106f),V(-.561f,.538f,-.982f),.05f);
            }
            else if(id==1)
            {
                Box(Plaster,0,.083f,-.372f,1.816f,.175f,1.873f);
                Box(Paper,0,.216f,-.372f,1.643f,.206f,1.716f);
                for(int i=-3;i<=3;i++) Box(Soot,0,.321f,-.372f+i*.149f,1.36f,.034f,.062f);
                Box(Teal,0,.114f,.998f,1.942f,.194f,.296f);
                for(int s=-1;s<=1;s+=2) Glow(Ice,s*.702f,.226f,.998f,.523f,.241f,.319f);
            }
            else
            {
                using(Place(.139f,-.228f,-31)) Dish(.997f,false);
                Box(Tar,-.78f,.19f,1.192f,.355f,.396f,.355f);
                Pipe(Zinc,V(-.78f,.169f,1.192f),V(-.78f,2.805f,1.192f),.051f);
                for(int n=0;n<3;n++) Box(Paper,-.78f,2.53f-n*.32f,1.192f,.591f+n*.39f,.048f,.049f);
                Glow(Signal,-.78f,2.829f,1.192f,.098f,.104f,.098f);
                Cable(V(-.78f,1.861f,1.192f),V(.59f,.053f,1.38f),.379f,.029f);
            }
        }
    }
}
