using UnityEngine;
using static Courier.Enamel;

namespace Courier
{
    internal sealed partial class Yard
    {
        void IronMarket()
        {
            using(Place(-30,42,-4))
            {
                Rail(35);
                using(Place(-8,0)) FlatCar(false);
                using(Place(5.4f,0)) FlatCar(true);
                for(int j=0;j<4;j++) using(Place(j*7.4f-10,-7,j*5-7)) Stall(j);
            }
            using(Place(33,39,16)) Tenement(4,Oxide);
            using(Place(38,1,90)) Tenement(5,Teal);
            using(Place(-40,0,-90)) Tenement(3,Denim);
            using(Place(-30,-36,-143)) Storeyard();
            using(Place(33,-33,156)) Tenement(3,Claret);
            for(int i=0;i<3;i++)
            {
                using(Place(23,9-i*7,90+(i-1)*8)) Stall(4+i);
                using(Place(-13,-32+i*6,-80-i*7)) Stall(1+i);
            }
            using(Place(12,-29,81)) Stall(8);
            using(Place(-25,-7,-35)) WashLine();
            using(Place(-26,-17,-63)) Bicycle();
            using(Place(-23,-12,-63)) Person(7,Claret,false);
            using(Place(10,-10,106)) Person(4,Pea,false);
        }

        void Tenement(int floors,Enamel trim)
        {
            House(24,12,floors,trim,false);
            Box(Slab,.12f,floors*3.04f+.83f,1.74f,6.7f,1.95f,3.43f);
            for(int s=-1;s<=1;s+=2)
            {
                float x=6*s;
                Box(Iron,10.9f*s,1.53f*floors,-6.17f,.16f,floors*3.09f,.17f);
                for(int f=1;f<floors;f++)
                {
                    float y=.63f+3.04f*f;
                    Box(Slab,x,y,-6.69f,5.61f,.22f,1.54f);
                    Box(f%2==0?trim:Iron,x,y+.53f,-7.42f,5.42f,1.05f,.16f);
                    Box(Paper,x,y+1.05f,-7.42f,5.62f,.092f,.24f);
                    for(int i=-1;i<=1;i++)
                        Box(Iron,x+2.67f*i,y+.57f,-6.7f,.11f,1.19f,1.43f);
                    if(f*s%3==1)
                        for(int i=-1;i<=1;i++)
                            Box(i==1?Paper:i==0?Dust:Denim,x+1.41f*i,y+.47f,-7.56f,1.28f,1.41f,.06f);
                }
            }
            using(Place(-4,-9)) WashLine();
        }

        void Stall(int n)
        {
            Enamel shade=(n%4) switch { 0=>Red, 1=>Teal, 2=>Denim, _=>Brick };
            string label=(n%4) switch { 0=>"FRUIT", 1=>"FISH", 2=>"CLOTH", _=>"TEA" };
            Box(Pine,0,1.07f,1.32f,4.61f,2.26f,.17f,true);
            for(int i=-1;i<=1;i+=2)
            {
                Box(Oiled,i*2.18f,1.35f,-1.18f,.17f,2.86f,.17f,true);
                Box(Oiled,i*2.18f,1.51f,1.26f,.17f,3.24f,.17f);
            }
            for(int j=-4;j<=4;j++)
            {
                var cloth=j%2==0?shade:Paper;
                using(Tilt(V(j*.57f,2.86f,0),-12,0,0)) Box(cloth,0,0,0,.574f,.13f,3.5f);
                Box(cloth,j*.57f,2.36f,-1.69f,.572f,j%2==0?.42f:.34f,.088f);
            }
            Sign(label,0,2.91f,-1.76f,2.45f,.72f,shade,Paper);
            Box(Oiled,0,.46f,-1.08f,4.28f,1,.79f,true);
            Box(Wheat,0,.96f,-1.08f,4.57f,.11f,.86f);
            for(int i=-2;i<=2;i++)
            {
                float x=i*.78f;
                Box(Pine,x,1.14f,-1.08f,.71f,.26f,.61f);
                if(n%4==0)
                {
                    for(int k=-1;k<=1;k++)
                        Drum(i%2==0?Amber:Red,x+k*.24f,1.32f,-1.21f,.124f,.23f,7,.08f);
                    Drum(Enamel.Flare,x,1.46f,-1.11f,.13f,.23f,7,.094f);
                }
                else if(n%4==1)
                    for(int j=0;j<3;j++)
                        using(Tilt(V(x,1.32f,-1.27f+j*.19f),0,8,0))
                            Box(j==1?Mist:Zinc,0,0,0,.55f,.13f,.168f);
                else if(n%4==2)
                    for(int j=0;j<3;j++) Box(i==j?Paper:j==1?Teal:OldPink,x,1.34f+j*.13f,-1.06f,.69f,.12f,.51f);
                else
                    Drum(i%2==0?Blue:Wheat,x,1.48f,-1.08f,.22f,.45f,8);
            }
            Glow(Honey,1.69f,2.13f,-.69f,.29f,.35f,.31f);
            if(n%2==0) using(Place(-.54f,0,n-5)) Person(10+n,shade,false);
            else using(Place(.61f,.06f,3)) Stack(Leaf);
        }

        void MercyHill()
        {
            for(int i=0;i<3;i++)
                using(Place(-17,14+i*5,-93+i*4)) Tent(i==1?Paper:Sage);
            using(Place(15,16,84)) Tent(Plaster);
            using(Place(15,21,96)) Tent(Sage);
            using(Place(11,20,61)) Bicycle();
            using(Place(-14,20,-90)) WashLine();
            using(Place(-32,39,-9))
            {
                Tenement(3,Forest);
                Box(Teal,0,7.92f,-6.11f,4.13f,10.32f,.64f);
                using(Place(0,-6.63f,0,10.69f)) Aid(3.4f);
                Sign("MERCY HILL",0,4.6f,-6.48f,8.51f,1.56f,Forest,Paper);
                LightAt(0,9.62f,-7,16,12);
            }
            using(Place(31,38,4))
            {
                House(23,11,1,Teal,true);
                Sign("WARD B",0,3.47f,-5.76f,5.55f,1.1f,Teal,Paper);
                Reveal("Private channel",d=>d.chapter>=15 && d.quiet,m=>
                {
                    for(int i=0;i<8;i++)
                        if(i!=1) m.Glow(Candle,(i-3.5f)*23/8,2,-5.575f,1.62f,1.33f,.012f);
                    m.LightAt(0,3.51f,-7,15,12);
                });
                for(int i=-1;i<=1;i++) using(Place(i*5,-9,i*7)) Tent(Sage);
            }
            using(Place(-37,6,-90)) House(20,11,2,Forest,true);
            using(Place(-14,-27,-113)) FieldVan(Teal,"+  03  +",false,true);
            using(Place(15,27,23)) FieldVan(Forest,"+  11  +",false,true);
            using(Place(-30,-34,-148))
            {
                for(int j=-2;j<=2;j++)
                for(int k=0;k<3;k++)
                    using(Place(j*3,k*4,4*Mathf.Sin(j+k))) Memorial(j+k==3);
                using(Place(-9,6,15)) Flag(8,Paper);
            }
            using(Place(29,-35,144)) Chapel(true);
            using(Place(33,-12,90)) House(19,8,1,Brick,true);
            using(Place(29,9,90)) House(11,8,1,Sage,true);
            using(Place(-14,5,-94))
            {
                Box(Soot,0,1.49f,0,8.13f,3.09f,.47f,true);
                Box(Pine,0,2.91f,0,8.52f,.17f,1.77f);
                Box(Dust,0,1.19f,-.84f,8.31f,.19f,1.26f,true);
                Sign("MISSING",0,3.51f,-.44f,5.38f,1.13f,Forest,Paper);
                for(int i=0;i<13;i++)
                {
                    float x=(i-6)*.54f;
                    using(Tilt(V(x,1.98f+.22f*Mathf.Sin(3.9f*i),-.265f),0,0,8*Mathf.Sin(i)))
                    {
                        Box(i%3==0?Sand:Paper,0,0,0,.51f,.69f,.033f);
                        Box(Iron,0,.09f,-.028f,.38f,.39f,.031f);
                        Box(Slab,0,.13f,-.05f,.19f,.18f,.023f);
                        Box(Coal,0,-.22f,-.027f,.33f,.06f,.014f);
                    }
                    Drum(Paper,x,1.46f,-.83f,.105f,.42f,8);
                    Glow(Honey,x,1.74f,-.83f,.076f,.126f,.076f);
                }
                LightAt(0,2,-1,6,4.6f);
                using(Place(2.13f,-2.1f,176)) Person(20,Claret,false);
            }
        }

        void Aid(float size)
        {
            Glow(Snow,0,0,0,size,size*.31f,.19f);
            Glow(Snow,0,0,.01f,size*.31f,size,.19f);
        }

        void ReedPort()
        {
            // The dispatch launch sits on wooden chocks south of the net loft.
            using(Place(-27,-16,-48))
            {
                for(int s=-1;s<=1;s+=2)
                {
                    Box(Oiled,s*2,.33f,0,.66f,.79f,4.13f,true);
                    Box(Teal,0,1.46f,s*1.63f,7.76f,1.76f,.29f);
                    Box(Paper,0,2.36f,s*1.66f,7.88f,.22f,.34f);
                    Beam(Teal,V(-3.81f,1.46f,s*1.64f),V(-6.11f,1.66f,0),.29f,1.86f);
                    Beam(Paper,V(-3.81f,2.36f,s*1.64f),V(-6.11f,2.6f,0),.33f,.22f);
                }
                Box(Pine,0,2.19f,0,7.73f,.18f,3.32f);
                Box(Teal,3.73f,1.46f,0,.28f,1.76f,3.3f);
                Solid(-.42f,1.18f,0,8.77f,2.36f,3.46f);
                Box(Plaster,.72f,3.28f,0,3.56f,2.14f,2.81f);
                WallWindow(.72f,3.59f,-1.48f,2.43f,1.14f,true);
                Box(Oxide,.72f,4.46f,0,4.07f,.27f,3.28f);
                Box(Pine,-2.27f,4.63f,.39f,.17f,5.52f,.19f);
                Cable(V(-5.94f,2.73f,0),V(-2.27f,7.36f,.39f),.35f);
                Cable(V(-2.27f,7.36f,.39f),V(3.76f,2.64f,0),.35f);
                Glow(Honey,-2.27f,7.56f,.39f,.24f,.39f,.24f);
                Letter("R-9",Teal,Paper,-1.82f,1.52f,-1.79f,2,.69f);
            }
            using(Place(-31,40,-6)) Ferry();
            using(Place(26,39,23))
            {
                Drum(Slab,0,1,0,5.36f,2.51f,14);
                Drum(Paper,0,11.13f,0,4.22f,19,16,2.79f);
                Solid(0,10.43f,0,6.45f,20.86f,6.45f);
                for(int j=0;j<3;j++)
                {
                    float y=4.25f+6*j;
                    float r=4.2f-(y-2.96f)*.075f;
                    Drum(Oxide,0,y,0,r+.11f,2.87f,16,r-.11f);
                    WallWindow(0,y,-r-.041f,1,1.79f,true);
                }
                Drum(Tar,0,20.43f,0,3.91f,.71f,16);
                Drum(Glass,0,22.43f,0,2.17f,3.43f,12);
                for(int i=0;i<8;i++)
                using(Place(0,0,45*i))
                {
                    Box(Tar,0,22.48f,-2.15f,.17f,3.72f,.18f);
                    using(Place(0,-3.54f,0,20.66f)) Fence(2.88f,Soot);
                }
                Drum(Red,0,24.93f,0,3.26f,2.03f,12,.25f);
                Motor("Harbour lamp",V(0,22.43f,0),Vector3.up,48,m=>
                {
                    m.Glow(Honey,0,0,-2.18f,2.67f,2.67f,.55f);
                    m.Glow(Snow,0,0,-2.55f,2.1f,2.1f,.33f);
                });
                Glow(Signal,0,26.1f,0,.27f,.77f,.26f);
                Door(0,-4.23f,Teal);
            }
            using(Place(36,-39,143)) Storeyard();
            using(Place(-28,-37,-146)) House(21,9,2,Oxide,true);
            using(Place(-37,2,-90)) House(23,11,1,Denim,true);
            using(Place(35,10,90)) House(20,10,2,Teal,true);
            using(Place(33,-16,85)) Gantry("REED PORT");
            using(Place(-13,-28,-102)) Stall(1);
            using(Place(12,-27,87)) DrumRack();
        }

        void Ferry()
        {
            // The ferry has sat above the waterline since the valley flooded.
            Box(Oiled,0,.54f,0,28,1.31f,8,true);
            for(int x=-12;x<=12;x+=4) Box(Tar,x,.59f,0,.96f,1.52f,11.62f,true);
            for(int i=0;i<4;i++)
            {
                float w=26+i*1.59f;
                Box(i==0?Brick:i==1?Oxide:Navy,0,1.88f+i*.96f,0,w,1.04f,7.13f+i*.65f,true);
            }
            Box(Paper,0,5.3f,0,31.49f,.2f,9.53f);
            Box(Plaster,-2.3f,7.09f,0,18.43f,3.46f,7.95f,true);
            Box(Teal,-2.3f,8.78f,0,19.31f,.52f,8.44f);
            for(int i=0;i<8;i++) WallWindow(i*2.23f-10.19f,7.42f,-4,1.74f,1.23f,i==1);
            Box(Paper,4.16f,10.23f,0,7.28f,2.67f,6.11f);
            Box(Navy,4.16f,11.58f,0,8.46f,.52f,7.13f);
            for(int i=-1;i<=1;i++) WallWindow(4.16f+i*2.03f,10.38f,-3.1f,1.6f,1.53f,false);
            Box(Iron,3.04f,14.93f,0,.26f,6.27f,.27f);
            Box(Iron,3.04f,16.17f,0,4.41f,.16f,.19f);
            Glow(Honey,3.04f,18.21f,0,.41f,.57f,.42f);
            Cable(V(-9.3f,12.42f,0),V(3.04f,17.61f,0),1.3f,.08f);
            Cable(V(3.04f,17.61f,0),V(13.2f,5.38f,0),1.4f,.08f);
            for(int j=0;j<2;j++)
            {
                float x=-9.3f+j*6;
                Drum(Red,x,10.94f,0,1.46f,4.41f,12);
                Drum(Paper,x,11.77f,0,1.48f,.78f,12);
                Drum(Tar,x,13.16f,0,1.59f,.6f,12);
                using(Place(0,j==0?-4.44f:4.44f,0,5.43f)) Fence(31.34f,Paper);
            }
            Sign("REED  11",-2.5f,3.92f,-4.66f,8.24f,1.47f,Navy,Paper,false);
            for(int i=-1;i<=1;i+=2)
            {
                float x=i*12.5f;
                Drum(Tar,x,.91f,-9,.65f,2.12f);
                Drum(Oxide,x,1.91f,-9,.94f,.42f);
                Solid(x,.95f,-9,1.31f,1.95f,1.31f);
                Cable(V(x,1.77f,-9),V(x*.64f,5,-4.49f),.84f,.24f);
            }
        }
    }
}
