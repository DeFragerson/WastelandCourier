using UnityEngine;
using static Courier.Enamel;

namespace Courier
{
    internal sealed partial class Yard
    {
        void Longwave()
        {
            using(Place(-18,-14,-35,3.41f)) Dish(4.04f,false);
            using(Place(15,18,108)) FieldVan(Navy,"RELAY");
            using(Place(14.87f,23,-158)) Dish(3.1f,false);
            using(Place(-19,19,-78)) Container(Blue,"FM 87");
            using(Place(-19,19,-78,2.65f)) Dish(3.4f,false);
            using(Place(-13,23,-64)) DrumRack();
            using(Place(-17,12,-80)) WashLine();
            using(Place(31,38,21)) Mast(42);
            using(Place(-27,-36,-18)) Mast(28);
            using(Place(-30,40,-11))
            {
                House(26,11,2,Denim,false);
                Sign("LONGWAVE",0,7.98f,-5.88f,12,1.97f,Navy,Paper);
                using(Place(5,-1,-4,6.86f)) Dish(3.7f,false);
                using(Place(-9,-9)) DrumRack();
            }
            using(Place(33,-36,147)) Substation();
            using(Place(-38,2,-90)) House(16,10,1,Iron,true);
            using(Place(35,3,90)) Storeyard();
            using(Place(-16,4,-64)) Bicycle();
            using(Place(12,-28,98)) Flag(7,Red);
        }

        void Mast(float height)
        {
            Box(Slab,0,1,0,7,2.32f,7,true);
            for(int i=0;i<3;i++)
            using(Place(0,0,i*120))
            {
                for(int j=0;j<7;j++)
                {
                    var color=j%2==0?Oxide:Paper;
                    float y=j*height/7, next=(j+1)*height/7;
                    float r=3-j*.334f;
                    var a=V(0,y,r);
                    var b=V(0,next,r-.334f);
                    var q=Quaternion.Euler(0,120,0);
                    Beam(color,a,b,.33f);
                    Beam(color,q*a,a,.21f);
                    Beam(color,q*a,b,.17f);
                    Beam(color,q*b,a,.17f);
                }
                var anchor=V(0,.67f,14);
                Beam(Iron,V(0,height*.72f,1.26f),anchor,.071f);
                Beam(Iron,V(0,height*.34f,2.26f),anchor,.064f);
                Box(Slab,0,.51f,14,1.21f,1.37f,1.71f,true);
                Box(Tar,0,height*.87f,1.62f,.26f,.23f,2.15f);
                Box(Mist,0,height*.87f,2.6f,.86f,3.29f,.54f);
                Glow(Signal,0,height*.72f,1.46f,.47f,.54f,.52f);
            }
            Drum(Tar,0,height,0,1.55f,.39f);
            Drum(Paper,0,height+2.7f,0,.18f,5.49f);
            for(int i=0;i<4;i++) Box(Red,0,height+1+i*1.23f,0,5.2f-.78f*i,.16f,.22f);
            Glow(Signal,0,height+5.58f,0,.56f,.66f,.56f);
        }

        void Northstar()
        {
            using(Place(-31,40,-18))
            {
                Box(Slab,0,4.25f,0,14,8.75f,12,true);
                for(int i=-2;i<=2;i++) WallWindow(i*2.51f,6.49f,-6.05f,2.07f,2.83f,i%2==0);
                Box(Navy,0,2.31f,0,14.09f,.91f,12.14f);
                Box(Iron,0,8.8f,0,16,.57f,14);
                using(Place(0,-7,0,9)) Fence(15.9f);
                using(Place(0,0,0,9)) Dish(11,true);
                Sign("ARRAY 01",0,2.31f,-6.16f,6.3f,1.51f,Navy,Paper);
                Ladder(6.31f,0,-6.37f,9.32f);
            }
            using(Place(-18.5f,18,-21)) Dish(7.9f,true);
            using(Place(32,-36,151)) House(17,9,1,Red,true);
            using(Place(26,20,90))
            {
                House(11,7,1,Teal,false);
                for(int j=0;j<6;j++)
                for(int k=0;k<2;k++)
                    Box((j+k)%2==0?Plaster:Red,0,2.88f+.67f*k,j*.99f-2.45f,11.36f,.67f,.991f);
            }
            using(Place(25,20,-137,3.78f)) Anemometer(5);
            using(Place(21.4f,17,90)) Bicycle();
            using(Place(28,38,8))
            {
                Drum(Teal,0,5,0,6.7f,10.19f,16);
                Solid(0,5,0,11.7f,10,11.7f);
                Drum(Iron,0,10,0,7.1f,.51f,16);
                for(int i=-2;i<5;i++)
                {
                    float a=i*Mathf.PI/10, b=(i+1)*Mathf.PI/10;
                    float y=15+4.6f*(Mathf.Sin(a)+Mathf.Sin(b));
                    using(Place(0,0,11))
                        Drum(i%3==2?Mist:Plaster,0,y,0,Mathf.Cos(a)*9.2f,
                            9.2f*(Mathf.Sin(b)-Mathf.Sin(a)),16,Mathf.Max(0,Mathf.Cos(b)*9.2f));
                }
                Glow(Signal,0,24.43f,0,.51f,.71f,.51f);
                Sign("WX",0,5.1f,-6.8f,5.47f,3.06f,Teal,Paper);
            }
            using(Place(-37,3,-90)) Substation();
            using(Place(36,4,90)) House(25,11,2,Navy,true);
            using(Place(-31,-34,-140)) House(20,12,2,Denim,false);
            using(Place(-16,-26,-97)) Flag(9,Red);
            using(Place(11,-27,88)) Flag(8,Paper);
        }

        void Anemometer(float height)
        {
            Drum(Iron,0,height*.5f,0,.13f,height,8,.075f);
            Motor("Wind cups",V(0,height,0),Vector3.up,171,m=>
            {
                for(int j=0;j<3;j++)
                using(m.Place(0,0,j*120))
                {
                    m.Box(Iron,.53f,0,0,1.12f,.076f,.076f);
                    m.Pipe(Amber,V(1.1f,0,-.15f),V(1.1f,0,.15f),.24f);
                }
            });
            Box(Slab,0,.5f,0,.64f,1.17f,.64f,true);
        }

        void Dish(float radius,bool scan)
        {
            float h=1.04f*radius;
            Drum(Slab,0,.17f*h,0,.55f*h,.36f*h,12,.45f*h);
            Solid(0,.17f*h,0,.91f*h,.36f*h,.91f*h);
            Drum(Iron,0,.39f*h,0,.48f*h,.19f*h,12);
            for(int s=-1;s<=1;s+=2)
                Beam(Brick,V(.31f*s,.45f*h,0),V(s*.22f*h,h,0),.2f*h,.33f*h);
            Motor("Sky survey",V(0,h,0),Vector3.up,scan?12:0,m=>
            {
                using(m.Tilt(Vector3.zero,26,0,0))
                {
                    int count=radius>4?24:12;
                    float step=360f/count;
                    for(int i=0;i<count;i++)
                    {
                        // Parabolic steel skin with a dark backing and radial trusses.
                        Vector3 Ring(int n,float r) => m.At(Quaternion.AngleAxis(n*step,Vector3.forward)
                            *V(r*radius,0,-.39f*r*r*radius));
                        var origin=Ring(i,0);
                        var a=Ring(i,.52f); var b=Ring(i+1,.52f);
                        var c=Ring(i+1,1); var d=Ring(i,1);
                        var uv=life.UV(i%5==0?Mist:Paper);
                        m.Tri(origin,b,a,uv,false);
                        m.Quad(a,b,c,d,new Rect(uv,Vector2.zero),false);
                        m.Tri(origin,a,b,life.UV(Zinc),false);
                        m.Quad(d,c,b,a,new Rect(life.UV(Zinc),Vector2.zero),false);
                        using(m.Tilt(Vector3.zero,0,0,i*step))
                        {
                            if(i%2==0)
                                m.Beam(Tar,V(0,0,.14f*radius),V(radius,0,-.38f*radius),.025f*radius);
                            if(i%(count/4)==0)
                                m.Beam(Brick,V(radius*.93f,0,-.33f*radius),V(0,0,-1.03f*radius),.018f*radius);
                        }
                    }
                    m.Pipe(Oxide,V(0,0,-.91f*radius),V(0,0,-1.17f*radius),.088f*radius);
                    m.Glow(Signal,0,0,-1.2f*radius,.07f*radius,.07f*radius,.08f*radius);
                }
            },radio:true);
        }
    }
}
