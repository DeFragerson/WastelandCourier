using UnityEngine;
using static UnityEngine.Mathf;
using static Courier.Enamel;

namespace Courier
{
    // The quarry workers called this part of the northern ring High Street.
    // Its lights are reflected the wrong way up. There is no lake below it.
    sealed class NightVillage
    {
        readonly Transform island;
        readonly Vector3 position;
        internal Vector2 lookout { get; }
        internal Vector3 subject=>island.gameObject.activeSelf?island.TransformPoint(0,6,0):Vector3.zero;

        internal NightVillage(OutpostLife shop,Transform world)
        {
            var road=Basin.Roads[35];
            lookout=road.At(road.Length*.265f);
            float ground=Landscape.Height(lookout.x,lookout.y);
            position=new Vector3(lookout.x+15,ground+75,lookout.y-81);
            island=Yard.HighStreet(shop,world);
            var light=new MaterialPropertyBlock();
            light.SetFloat("_Bulb",.18f);
            foreach(var r in island.GetComponentsInChildren<MeshRenderer>())
            {
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                r.SetPropertyBlock(light,0);
            }
            Show(-1);
        }

        internal void Show(float seconds)
        {
            bool up=seconds>=0;
            if(island.gameObject.activeSelf!=up) island.gameObject.SetActive(up);
            if(!up) return;
            float w=seconds*.19f;
            var sway=new Vector3(6*Sin(w*.73f),2*Sin(w),3*Cos(w*.78f));
            island.SetPositionAndRotation(position+sway,Quaternion.Euler(-26+1.3f*Cos(w),181+8*Sin(w*.4f),176+3*Sin(w)));
        }
    }

    internal sealed partial class Yard
    {
        internal static Transform HighStreet(OutpostLife shop,Transform world)
        {
            var y=new Yard(shop,world,"High Street",Vector3.zero,Quaternion.identity);
            var rng=new System.Random(1928);
            // A section of basalt torn loose with the building foundations.
            for(int i=-5;i<=5;i++)
            {
                float x=i*5.6f;
                int deep=rng.Next(3,9);
                y.Box(SlateRock(i),x,-deep*.5f,0,5.85f,deep,15+deep);
                y.Box(Slab,x,.02f,0,5.84f,.43f,15.15f+deep);
                y.Glow(i%3==0?Ice:Mint,x,-deep+.2f,-7.52f-deep*.5f,4,.24f,.2f);
                for(int s=0;s<3;s++)
                {
                    float a=x+rng.Next(-2,3);
                    float h=rng.Next(5,12);
                    y.Drum(s%2==0?Tar:Iron,a,-deep-h*.2f,s*6-7,.21f,h,5,2.8f);
                }
            }
            for(int i=-2;i<=2;i++)
            {
                using(y.Place(i*11.5f,2+i%2*2.8f,7*i))
                    y.Tenement(i,rng);
            }
            using(y.Place(-13,0,0,10.5f)) y.Windmill();
            using(y.Place(10,-2,0,11.4f)) y.Windmill();
            for(int i=-1;i<=1;i++)
            {
                float x=i*25;
                y.Box(Tar,x,5,-8,.36f,11,.36f);
                y.Box(Iron,x,10,-8,1,.41f,4.61f);
                for(int w=-1;w<=1;w++)
                {
                    float z=-8+2*w;
                    y.Glow(Ice,x,10.38f,z,.41f,.52f,.42f);
                    if(i<1) y.Cable(V(x,10,z),V(x+25,10,z),1.3f+.15f*w,.093f);
                }
                y.Beam(Teal,V(x,6,-8),V(x,7,-11),.27f);
                y.Glow(Candle,x,6.73f,-10.76f,1,.41f,1.4f);
            }
            // The road lamps and posts provide the scale of this reflection.
            for(int i=-12;i<=12;i++)
            {
                y.Box(Paper,i*2.25f,.28f,-6.9f,1.2f,.18f,.22f);
                y.Box(Iron,i*2.25f,.89f,-9,.22f,1.38f,.22f);
                if(i%3==0) y.Glow(Honey,i*2.25f,1.53f,-9,.33f,.49f,.38f);
            }
            y.Box(Zinc,0,1,-9,54,.22f,.23f);
            y.Finish();
            return y.root;

            static Enamel SlateRock(int i)=>i%3==0?Navy:i%2==0?Iron:Glass;
        }

        void Tenement(int id,System.Random rng)
        {
            int floors=id==0?5:Mathf.Abs(id)==1?3:2;
            float h=floors*3.1f+.91f;
            var color=id switch { 0=>Forest,1 or -2=>Brick,_=>Blue };
            Box(color,0,h/2,0,10,h,7);
            for(int floor=0;floor<floors;floor++)
            {
                float y=floor*3.1f+2.3f;
                Box(Tar,0,y-1.53f,0,10.3f,.26f,7.24f);
                for(int i=-1;i<=1;i++)
                {
                    float x=i*2.92f;
                    Box(Zinc,x,y,-3.54f,1.88f,2.1f,.12f);
                    var glow=rng.Next(10) switch {0 or 1=>Glass,2 or 3=>Ice,4=>Candle,_=>Honey};
                    Box(glow,x,y,-3.65f,1.56f,1.86f,.14f,false,glow!=Glass);
                    Box(Iron,x,y,-3.77f,.12f,1.95f,.14f);
                    if(rng.Next(5)==0) Box(Coal,x+.4f,y-.35f,-3.81f,.56f,1.18f,.09f);
                    if((floor+i)%2==0) Glow(Candle,x,y,3.54f,1.6f,1.9f,.14f);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                using(Tilt(V(2.52f*s,h+1.14f,0),0,0,-s*26))
                    Box(Claret,0,0,0,6.32f,.6f,8.1f);
                Tri(At(V(-4.9f,h,3.42f*s)),At(V(0,h+2.4f,3.42f*s)),At(V(4.9f,h,3.42f*s)),life.UV(Slab),false);
                Box(Iron,s*5.02f,h*.5f,0,.23f,h,7.23f);
                Glow(Ice,s*5.16f,h*.58f,0,.19f,1.6f,2.05f);
            }
            Box(Soot,3.1f,h+1.64f,2,1.1f,4.7f,1.24f);
            Glow(Oxide,3.1f,h+3.74f,2,1.33f,.55f,1.46f);
            if(id!=0) return;
            // A second photographer aiming down from the fifth floor.
            using(Place(0,-4.9f,0,h-2.68f))
            {
                Box(Zinc,0,0,0,5,.27f,3);
                for(int i=-3;i<=3;i++) Box(Tar,.78f*i,.6f,-1.3f,.097f,1.23f,.11f);
                Box(Iron,0,1.2f,-1.3f,5.1f,.12f,.13f);
                Box(Coal,0,1.1f,-.97f,.72f,1.9f,.53f);
                Box(Boot,0,2.12f,-1,.48f,.47f,.5f);
                Box(Iron,0,2,-1.47f,.78f,.43f,.5f);
                Glow(Ice,.11f,1.99f,-1.77f,.24f,.24f,.14f);
            }
            Box(Navy,0,h+4.78f,0,3.75f,8.7f,4.91f);
            Drum(Teal,0,h+11.92f,0,3.72f,6.75f,4,.18f);
            Glow(Amber,0,h+15.4f,0,.52f,.69f,.55f);
            using(Tilt(V(0,h+6,-2.53f),90,0,0))
                Drum(Candle,0,0,0,1.63f,.22f,12,-1,true);
            Beam(Iron,V(0,h+6,-2.73f),V(-.58f,h+7,-2.73f),.18f);
            Beam(Iron,V(0,h+6,-2.73f),V(1.34f,h+5.75f,-2.73f),.17f);
        }

        void Windmill()
        {
            Drum(Mist,0,5.4f,0,.53f,11,7,.19f);
            Motor("Weather vane",V(0,10.8f,-1),Vector3.forward,19,m=>
            {
                for(int i=0;i<4;i++)
                using(m.Tilt(Vector3.zero,0,0,i*90))
                {
                    m.Box(Mist,3.7f,0,0,7.52f,.34f,.22f);
                    m.Box(Slab,4.92f,.61f,0,4.33f,1,.18f);
                    m.Glow(Mint,7.13f,.48f,0,.52f,1.23f,.26f);
                }
            });
        }
    }
}
