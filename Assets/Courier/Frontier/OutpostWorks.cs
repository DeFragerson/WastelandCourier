using UnityEngine;
using static Courier.Enamel;

namespace Courier
{
    internal sealed partial class Yard
    {
        void Works(int id)
        {
            switch(id)
            {
                case 0: Switchyard(); break;
                case 1: Cinder(); break;
                case 2: Longwave(); break;
                case 3: KilnNine(); break;
                case 4: IronMarket(); break;
                case 5: Siphon(); break;
                case 6: MercyHill(); break;
                case 7: Floodgate(); break;
                case 8: Northstar(); break;
                case 9: ReedPort(); break;
            }
        }


        void Switchyard()
        {
            Reveal("Nell's bunting",d=>d.chapter>=12,m=>
            {
                var start=V(-8.3f,7,-18); var finish=V(8.3f,7,-18);
                m.Cable(start,finish,1.45f);
                for(int i=0;i<26;i++)
                {
                    float t=(i+.5f)/26;
                    var p=Vector3.Lerp(start,finish,t)-Vector3.up*(5.8f*t*(1-t));
                    using(m.Tilt(p,i%5*7,0,11*Mathf.Sin(i)))
                    {
                        m.Box(i%3==1?Wheat:Paper,0,-.23f,0,.55f,.47f,.042f);
                        m.Box(i%2==1?Red:Teal,.16f,-.13f,0,.11f,.1f,.053f);
                    }
                }
            });
            using(Place(-28,39,0))
            {
                Rail(36);
                using(Place(-7,0)) FlatCar(false);
                using(Place(6.5f,0)) FlatCar(true);
                Gantry();
            }
            using(Place(23,38,-31)) WaterTower(Teal,"07");
            using(Place(37,11,90))
            {
                House(22,10,2,Teal,true);
                using(Place(4,-7)) Stack(Brick);
                using(Place(-8,-7,16)) DrumRack();
            }
            using(Place(-38,-2,-90)) House(18,11,1,Oxide,true);
            using(Place(-28,-34,-56)) Substation();
            using(Place(32,-30,73)) Storeyard();
            using(Place(-13,-26,-78))
            {
                Sign("SCALE",0,3.4f,0,4,.84f,Coal,Straw);
                Box(Iron,0,1.64f,0,.28f,3.42f,.24f,true);
                Box(Pine,0,.52f,0,.6f,1.1f,.6f,true);
            }
        }

        void Rail(float length)
        {
            Box(Soot,0,.018f,0,length,.058f,4.6f);
            for(float x=-length/2+.6f;x<length/2;x+=1.16f)
                Box(Pine,x,.096f,0,.29f,.14f,3.42f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(Zinc,0,.207f,s*.93f,length,.17f,.145f);
                using(Place((length*.5f-.49f)*s,0,0))
                {
                    Box(Oxide,0,.67f,0,.34f,1.2f,3.26f,true);
                    Box(Safety,0,1.08f,0,.36f,.21f,3.31f);
                }
            }
        }

        void FlatCar(bool tanker,string service="POST")
        {
            Box(Iron,0,1.41f,0,12.72f,.42f,3.28f,true);
            Solid(0,.61f,0,11.31f,1.2f,2.29f);
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<2;i++)
                {
                    float x=s*(3.72f+i*1.4f);
                    Pipe(Tar,V(x,.81f,-1.16f),V(x,.81f,1.16f),.52f,12);
                    Pipe(Zinc,V(x,.81f,-1.2f),V(x,.81f,1.2f),.26f);
                }
                Box(Tar,4.43f*s,.94f,-1.32f,3.41f,.26f,.16f);
                Box(Safety,s*5.47f,1.4f,-1.65f,.53f,.34f,.08f);
            }
            if(tanker)
            {
                Pipe(Paper,V(-5.64f,3.36f,0),V(5.64f,3.36f,0),1.74f,16);
                Solid(0,3.36f,0,11.34f,3.41f,3.19f);
                Drum(Iron,0,5.28f,0,.71f,.59f);
                for(int s=-1;s<=1;s+=2)
                {
                    Pipe(Oxide,V(s*4.72f,3.36f,0),V(s*4.37f,3.36f,0),1.79f,16);
                    Ladder(s*3.6f,1.61f,-1.81f,3.72f);
                }
                Sign("87-01",0,3.4f,-1.79f,3.57f,1.04f,Paper,Oxide,false);
            }
            else
            {
                Box(Teal,0,3.18f,0,11.62f,3.26f,3.2f,true);
                Box(Tar,0,4.87f,0,12.13f,.37f,3.52f);
                Box(Red,0,2.04f,0,11.71f,.39f,3.28f);
                for(int n=-3;n<=3;n++)
                {
                    if(n==2) { using(Place(0,0,0,1.55f)) Door(n*1.52f,-1.69f,Pine); }
                    else WallWindow(n*1.52f,3.57f,-1.62f,1.11f,1.03f,n%2==0);
                }
                Sign(service,0,4.96f,-1.85f,service.Length*.75f,.89f,Oxide,Paper);
            }
        }

        void Gantry(string board="SWITCHYARD")
        {
            for(int x=-1;x<=1;x+=2)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    Beam(Amber,V(x*13,0,s*5),V(x*11,12,s*2),.99f,.8f,true);
                    Box(Slab,13*x,.56f,s*5,2,1.43f,2,true);
                    Beam(Oxide,V(x*12.61f,2,s*4.57f),V(x*11,11,-s*2.2f),.18f);
                }
                Box(Amber,x*11,11,0,1.47f,1.35f,6.05f);
                Box(Safety,0,11.92f,x*1.91f,33.42f,.66f,.67f);
                Box(Amber,0,14.23f,x*1.91f,33.42f,.45f,.59f);
                for(int i=0;i<15;i++)
                    Beam(Amber,V(i*2.21f-16.57f,i%2==0?12:14,x*1.91f),
                        V((i+1)*2.21f-16.57f,i%2==0?14:12,x*1.91f),.28f);
                Glow(Signal,16.43f*x,14.66f,-1.91f,.31f,.44f,.31f);
            }
            Box(Oxide,4.42f,13,0,3.48f,2.16f,5.18f);
            Box(Tar,4.42f,10.87f,-2.6f,2.65f,2.28f,2.48f);
            WallWindow(4.42f,11.06f,-3.87f,2.2f,1.33f,true);
            for(int s=-1;s<=1;s+=2)
                Box(Coal,s*.52f+4,8.9f,0,.104f,5.7f,.104f);
            Box(Safety,4,6.36f,0,1.8f,.96f,.84f);
            Beam(Iron,V(4,5.92f,0),V(4.14f,5.31f,0),.23f);
            Beam(Iron,V(4.14f,5.31f,0),V(3.45f,5.71f,0),.23f);
            Sign(board,-4.1f,13.13f,-2.38f,12.04f,1.84f);
        }

        void Ladder(float x,float floor,float z,float height)
        {
            for(int i=-1;i<=1;i+=2)
                Box(Zinc,x+i*.46f,floor+height*.5f,z,.092f,height,.11f);
            for(float y=.24f;y<height;y+=.48f)
                Box(Zinc,x,floor+y,z,1,.069f,.094f);
        }

        void WaterTower(Enamel paint,string label)
        {
            for(int i=0;i<4;i++)
            using(Place(0,0,90*i))
            {
                Box(Oxide,2.7f,5.91f,-2.7f,.63f,12.4f,.63f,true);
                Box(Slab,2.7f,.47f,-2.7f,1.2f,1.09f,1.21f,true);
                for(int k=0;k<2;k++)
                {
                    float y=k*6+.25f;
                    Box(Pine,0,y,-2.7f,5.4f,.27f,.27f);
                    Beam(Brick,V(-2.7f,y,-2.7f),V(2.7f,y+6,-2.7f),.17f);
                    Beam(Brick,V(2.7f,y,-2.7f),V(-2.7f,y+6,-2.7f),.17f);
                }
            }
            Drum(Iron,0,6.69f,0,.51f,13.7f);
            Solid(0,6,0,.9f,12,.9f);
            Drum(Tar,0,12.15f,0,5.4f,.49f,16);
            Drum(paint,0,15.49f,0,4.8f,6.48f,16);
            for(int i=0;i<3;i++) Drum(Paper,0,13.09f+i*2.64f,0,4.9f,.27f,16);
            Drum(Oxide,0,19.55f,0,5.08f,1.79f,16,.38f);
            for(int i=0;i<4;i++)
            using(Place(0,0,90*i)) Sign(label,0,15.54f,-4.93f,3.24f,3.52f,paint,Paper,false);
            Ladder(2.7f,0,-3.13f,12.2f);
            Glow(Signal,0,20.67f,0,.43f,.53f,.43f);
            using(Place(-2,6,-11)) Stack(Teal);
        }

        void Storeyard()
        {
            for(int i=0;i<3;i++)
            for(int j=0;j<2;j++)
            {
                using(Place((j-.5f)*6.66f,(i-1)*4.41f))
                    Container(i==0?Brick:i==1?Forest:Denim,"LD "+(i*2+j+20));
                if((i+j)%2==0)
                    using(Place((j-.5f)*6.66f,(i-1)*4.41f,0,2.66f)) Container(j==0?Teal:Oxide,"CARGO");
            }
            using(Place(-5,-9,36)) Tires(4);
            using(Place(3,-8.1f,20)) Stack(Sage);
        }

        void Substation()
        {
            for(int i=-1;i<=1;i++)
            {
                float x=i*7.5f;
                Box(Slab,x,.25f,0,6.21f,.75f,4.8f,true);
                Box(Forest,x,2.17f,0,5.62f,3.17f,3.96f,true);
                for(int n=0;n<11;n++) Box(Iron,x-2.3f+.46f*n,2.13f,-2.04f,.165f,2.54f,.49f);
                for(int n=-1;n<=1;n++)
                {
                    float dx=x+n*1.94f;
                    Drum(Tar,dx,4.7f,0,.23f,2.42f,6);
                    for(int j=0;j<5;j++) Drum(Glass,dx,4.23f+j*.28f,0,.44f,.135f);
                    Cable(V(dx,5.93f,0),V(x,9,4),1,.12f);
                }
                Box(Tar,x,4.6f,4,.49f,9.4f,.49f,true);
                if(i> -1) Cable(V(x-7.5f,9,4),V(x,9,4),1.33f,.12f);
            }
            Sign("6 KV",0,2.07f,-2.36f,2.42f,1.17f,Safety,Coal,false);
        }
    }
}
