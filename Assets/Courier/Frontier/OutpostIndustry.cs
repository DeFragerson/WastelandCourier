using UnityEngine;
using static Courier.Enamel;

namespace Courier
{
    internal sealed partial class Yard
    {
        void CrackingLine()
        {
            // Two heavy steam mains on a steel carrying frame high over the road.
            for(int s=-1;s<=1;s+=2)
            {
                float x=18.67f*s;
                Box(Slab,x,.74f,0,3,1.8f,3,true);
                Drum(Rust,x,4.57f,0,1.02f,8.14f,12);
                Solid(x,4.57f,0,1.87f,8.14f,1.87f);
                for(int j=0;j<3;j++) Drum(Plaster,x,3.91f+j*1.62f,0,1.06f,.28f,12);
                Pipe(Brick,V(x,7.3f,0),V(x-s*2.64f,10.3f,0),1.05f,12);
                Box(Oxide,16.72f*s,8.33f,0,4.81f,1.13f,2.8f);
                Beam(Oxide,V(x,4,0),V(11.9f*s,8.46f,0),.55f,.59f);
                Box(Rust,0,8.39f,s*.94f,34,.72f,.41f);
                Glow(Honey,6.4f*s,7.94f,0,2.11f,.22f,1.21f);
            }
            Pipe(Oxide,V(-16.69f,9.97f,0),V(16.69f,9.97f,0),1.12f,12);
            Pipe(Sand,V(-18.3f,8.45f,-1.28f),V(18.3f,8.45f,-1.28f),.32f);
            for(int i=-4;i<=4;i++)
                Pipe(Zinc,V(i*3.97f,9.97f,0),V(i*3.97f+.27f,9.97f,0),1.21f,12);
            using(Place(0,-1.11f,0,11)) Fence(32,Safety);
        }

        void TransferTank()
        {
            Pipe(Plaster,V(-4.66f,2.32f,0),V(4.66f,2.32f,0),1.89f,16);
            Solid(0,1.96f,0,9.37f,4.1f,3.59f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(Slab,3.11f*s,.54f,0,1.09f,1.43f,4.1f);
                Pipe(Oxide,V(3.15f*s,2.32f,0),V(4.23f*s,2.32f,0),1.98f,16);
                Pipe(Iron,V(4.7f*s,2.32f,0),V(5.35f*s,2.32f,0),.58f);
            }
            Drum(Tar,0,4.39f,0,.84f,.49f);
            Sign("DIESEL",0,2.31f,-1.97f,4.57f,1.21f,Red,Paper,false);
        }

        void PumpShed()
        {
            Box(Slab,0,.43f,0,13.47f,1.11f,7,true);
            for(int i=-1;i<=1;i++)
            {
                float x=4.39f*i;
                Drum(Slab,x,2,0,1.97f,2.96f,12);
                Drum(Teal,x,3.39f,0,2.06f,.81f,12);
                Drum(Plaster,x,4.39f,0,1.42f,1.31f,12);
                Solid(x,2.59f,0,3.49f,4.69f,3.46f);
                Pipe(Blue,V(x,2.19f,-1),V(x,2.19f,-3.24f),.69f);
                Drum(Teal,x,3.3f,-2.94f,.27f,2.47f);
                Drum(Amber,x,4.59f,-2.94f,.68f,.19f);
            }
            Pipe(Blue,V(-5.86f,2.19f,-3),V(5.86f,2.19f,-3),.63f);
            Box(Paper,0,.48f,-3.56f,13.39f,.27f,.19f);
            using(Place(0,-4)) Fence(13.16f,Teal);
        }

        void LockBridge()
        {
            // A suspended inspection walk, with its hoists over the two piers.
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*11.91f;
                Box(Slab,x,4.83f,0,3.26f,10.14f,3.8f,true);
                Box(Navy,x,6.74f,0,3.34f,4.52f,3.96f);
                Box(Plaster,x,1.86f,0,3.61f,1.87f,4.09f);
                Box(Iron,x,10,0,4.74f,1.14f,4.77f);
                Box(Safety,x,11.14f,0,2.14f,1.42f,3.24f);
                Glow(Signal,x,12.23f,0,.47f,.83f,.47f);
                Ladder(x,0,-2.13f,10.43f);
                Beam(Zinc,V(x,5.31f,0),V(s*7.17f,8.21f,0),.49f,.63f);
                Box(Navy,0,8.56f,s*1.7f,23.68f,1.06f,.42f);
                for(int j=-6;j<=6;j++) Box(Iron,j*1.61f,8.12f,s*1.69f,.26f,1.6f,.51f);
                using(Place(0,s*1.69f,0,9.03f)) Fence(22.11f,Safety);
                Glow(Ice,s*4.71f,7.57f,0,1.69f,.17f,.64f);
            }
            Box(Iron,0,7.94f,0,22.4f,.63f,3.32f);
        }

        void Cinder()
        {
            using(Place(0,9.67f)) CrackingLine();
            using(Place(-16,19,-74)) TransferTank();
            using(Place(-30,40,-12))
            {
                for(int i=-1;i<=1;i++)
                {
                    using(Place(i*9,0)) Chimney(i==0?39:26-i*4);
                    Pipe(Brick,V(i*9,3.9f,0),V(i*9,3.9f,-6.5f),1.2f,12);
                }
                Box(Brick,0,3.44f,-8,26,6.92f,7,true);
                for(int i=-4;i<=4;i++) WallWindow(i*2.8f,4.93f,-11.52f,2.03f,2.77f,i%3!=0);
                Box(Tar,0,6.95f,-8,26.76f,.29f,7.88f);
                Sign("CINDER",0,8.07f,-11.82f,11.38f,2.19f,Oxide,Paper);
                Door(5.6f,-11.65f,Iron);
                using(Place(-4,-13)) DrumRack();
            }
            using(Place(-37,6,-90)) House(21,8,2,Brick,false);
            using(Place(34,4,90)) TankFarm(Red,11);
            using(Place(29,39,10)) Storeyard();
            using(Place(-29,-35,-149)) TankFarm(Oxide,9);
            using(Place(33,-31,143)) House(17,9,2,Teal,true);
            using(Place(-12,-26,-123)) Flag(6,Oxide);
            using(Place(-14,-25,-120)) Stove();
        }

        void Chimney(float height)
        {
            life.smoke.Add(root.TransformPoint(At(V(0,height+.38f,0))),height*.049f);
            Drum(Slab,0,1.5f,0,3.15f,3.6f,14);
            Solid(0,height/2,0,4.31f,height,4.31f);
            Drum(Brick,0,height/2,0,2.3f,height,16,1.22f);
            for(int i=0;i<3;i++)
            {
                float h=height-3.1f-i*4.1f;
                float r=1.32f+(height-h)*1.08f/height;
                Drum(Plaster,0,h,0,r,2,16,r-.06f);
                Drum(Tar,0,h-1.13f,0,r+.07f,.16f,16);
            }
            Drum(Tar,0,height-.19f,0,1.46f,.85f,16);
            Drum(Coal,0,height+.27f,0,1.19f,.09f,16);
            for(int i=0;i<4;i++) using(Place(0,0,i*90))
            {
                Glow(Signal,0,height+.32f,-1.37f,.37f,.52f,.36f);
                float r=2.87f;
                Box(Iron,0,height*.57f,-2,4.21f,.24f,1.94f);
                using(Place(0,-r,0,height*.57f)) Fence(4.4f);
            }
        }

        void Fence(float length, Enamel color=Amber)
        {
            int n=Mathf.CeilToInt(length/2.2f);
            for(int i=0;i<=n;i++)
                Box(color,(i/(float)n-.5f)*length,.55f,0,.087f,1.14f,.087f);
            for(int i=1;i<=2;i++) Box(color,0,i*.54f,0,length,.087f,.087f);
        }

        void TankFarm(Enamel band,int height)
        {
            for(int i=-1;i<=1;i++)
            using(Place(i*10,0))
            {
                Drum(Tar,0,.5f,0,4.9f,1.24f,16);
                Drum(Plaster,0,height*.5f,0,4.46f,height,16);
                Drum(band,0,height*.62f,0,4.5f,2.08f,16);
                for(int j=1;j<4;j++) Drum(Zinc,0,j*height*.25f,0,4.55f,.19f,16);
                Drum(Iron,0,height+.46f,0,4.62f,1.09f,16,.82f);
                Solid(0,height*.5f,0,7.83f,height,7.83f);
                Sign("0"+(i+2),0,height*.62f,-4.55f,2.29f,1.56f,band,Paper,false);
                Ladder(2.28f,0,-4.03f,height+.43f);
                Pipe(Iron,V(0,2.2f,-3),V(0,2.2f,-6.5f),.53f);
                Drum(band,0,2.89f,-5.69f,.15f,1.16f);
                Drum(Red,0,3.55f,-5.69f,.56f,.112f);
            }
            Pipe(Brick,V(-11.2f,2.2f,-6.5f),V(11.2f,2.2f,-6.5f),.51f);
            for(int j=-2;j<=2;j++) Box(Slab,j*5,.83f,-6.5f,.91f,1.8f,1.35f);
            Solid(0,1.32f,-6.5f,22.4f,2.66f,1);
        }

        void KilnNine()
        {
            using(Place(-31,41,-4))
            {
                for(int i=-1;i<=0;i++)
                using(Place(i*9,0))
                {
                    for(int k=0;k<4;k++)
                    using(Place(0,0,90*k))
                        Box(Brick,2.89f,4,-2.89f,.68f,8,.68f,true);
                    Drum(Oxide,0,5.86f,0,.82f,4.13f,12,4);
                    Drum(Sand,0,14.4f,0,4,13.46f,12);
                    Drum(Teal,0,16.82f,0,4.14f,4.02f,12);
                    Drum(Soot,0,21.23f,0,4.4f,.38f,12);
                    Sign("09",0,16.81f,-4.19f,3.94f,3.33f,Teal,Paper,false);
                }
                Box(Iron,-4.5f,22,0,19,.38f,4);
                using(Place(-4.5f,-1.96f,0,22)) Fence(19);
                Ladder(-4.5f,0,-2.04f,22.75f);
                Box(Slab,8,4,1,10,8.34f,9,true);
                Box(Tar,8,8.17f,1,10.81f,.71f,9.61f);
                for(int i=0;i<3;i++) WallWindow(i*3+5,6,-3.51f,2.4f,1.75f,true);
                using(Tilt(V(6.3f,15.5f,.62f),0,0,-48))
                {
                    Box(Zinc,0,0,0,21,1.94f,3.15f);
                    Box(Brick,0,-1.05f,0,21,.57f,3.36f);
                    Box(Oxide,0,.97f,0,21,.28f,3.45f);
                    for(int i=-4;i<=4;i++) Box(Soot,i*2.12f,0,0,.2f,2.19f,3.32f);
                }
                Glow(Signal,-9,22.14f,-2.9f,.47f,.87f,.47f);
            }
            using(Place(27.5f,24,7)) Excavator();
            using(Place(30,38,7)) House(19,9,1,Oxide,true);
            using(Place(-31,-35,-152)) Storeyard();
            using(Place(-40,-7,-90)) House(19,10,1,Oxide,true);
            using(Place(34,1,90)) House(23,11,2,Brick,false);
            using(Place(32,-35,152)) Chimney(25);
            using(Place(24,-32,141)) Chimney(21);
            using(Place(41,-30,151)) Chimney(18);
            using(Place(-11,-27,-136)) Tires(4);
        }

        void Excavator()
        {
            for(int s=-1;s<=1;s+=2)
            {
                float z=s*1.85f;
                Box(Rubber,0,1,z,8.4f,1.92f,1.03f,true);
                for(int j=-3;j<=3;j++)
                    Pipe(Iron,V(j*1.1f,1,z),V(j*1.1f,1,z+s*.59f),.52f);
                for(int j=-5;j<=5;j++) Box(Tar,j*.81f,1,z,.23f,2.11f,1.13f);
            }
            Drum(Tar,0,2,0,2.23f,.88f);
            Box(Amber,1.46f,3.18f,0,7.96f,1.83f,4.86f,true);
            Box(Oxide,4.86f,3,0,1.47f,1.3f,5.09f);
            for(int i=0;i<8;i++) Box(Tar,.63f+i*.38f,3.28f,-2.46f,.22f,.99f,.18f);
            Box(Safety,-1.1f,5.46f,-1.45f,3.43f,3,2.36f);
            WallWindow(-1.1f,5.78f,-2.66f,2.91f,1.86f,true);
            Box(Tar,-1.1f,7,-1.45f,3.73f,.28f,2.9f);
            Box(Iron,2.97f,5.1f,1.19f,.39f,3.37f,.42f);
            Glow(Flame,-.1f,7.41f,-1.5f,.34f,.61f,.34f);
            Vector3 a=V(-1,3,.79f), b=V(-6,12,.79f), c=V(-11.6f,9.7f,.79f), d=V(-10.1f,1,.79f);
            Beam(Amber,a,b,1.4f,1.49f,true);
            Beam(Amber,b,c,1.34f,1.19f,true);
            Beam(Safety,c,d,1.16f,.94f,true);
            Pipe(Iron,V(-3,3,-.18f),V(-6,11,-.18f),.32f);
            Pipe(Zinc,V(-5.77f,12.88f,.79f),V(-11.86f,10.81f,.79f),.28f);
            Box(Iron,-9.91f,.77f,.79f,2.75f,1.57f,3.37f,true);
            for(int j=0;j<5;j++) Box(Zinc,-8.24f,.18f,j*.71f-.63f,1.38f,.35f,.35f);
        }

        void Siphon()
        {
            using(Place(-18,19,-83)) PumpShed();
            using(Place(-30,41,-8))
            {
                for(int i=-1;i<=1;i++)
                {
                    float x=i*9;
                    Box(Slab,x,4.37f,2,7.69f,9.04f,8,true);
                    float y=i==0?19:15;
                    Vector3[] bends={V(x,7,2),V(x,y-2,2),V(x,y,0),V(x,y,-5),
                        V(x,y-2,-7),V(x,4,-7),V(x,2,-9),V(x,2,-11)};
                    for(int j=1;j<bends.Length;j++)
                    {
                        var v=(bends[j]-bends[j-1]).normalized;
                        Pipe(i==0?Teal:Blue,bends[j-1]-v*.56f,bends[j]+v*.56f,1.65f,12);
                        Pipe(Oxide,bends[j]-v*.65f,bends[j]-v*.31f,1.87f,12);
                    }
                    Solid(x,y*.5f,-7,3.25f,y,3.24f);
                    Box(Iron,x,1.99f,-11,4.99f,4.13f,2.22f,true);
                    Ladder(x+2.36f,0,-12.2f,4.5f);
                    using(Place(x,-12.18f,0,2))
                        Motor("Distribution valve",Vector3.zero,Vector3.forward,6,m=>m.Wheel(1.51f));
                    Box(Brick,x,y*.5f,-2.6f,.47f,y,.42f,true);
                    Glow(Signal,x,y+1.92f,-2.5f,.62f,.71f,.61f);
                }
            }
            using(Place(32,-37,162)) TankFarm(Teal,8);
            using(Place(34,4,90)) House(26,9,2,Teal,false);
            using(Place(31,36,37)) WaterTower(Blue,"H2O");
            using(Place(-37,4,-90)) Substation();
            using(Place(-30,-35,-131)) House(19,12,1,Blue,true);
            using(Place(-13,-27,-109)) DrumRack();
        }

        void Wheel(float radius)
        {
            for(int i=0;i<12;i++)
            using(Tilt(Vector3.zero,0,0,i*30))
            {
                Box(Red,radius,0,0,.19f,radius*.56f,.22f);
                if(i%2==0) Box(Brick,radius*.5f,0,0,radius,.13f,.14f);
            }
            Pipe(Amber,V(0,0,-.24f),V(0,0,.21f),.33f);
        }

        void Floodgate()
        {
            using(Place(0,-26)) LockBridge();
            using(Place(14,18,90))
            {
                Box(Slab,0,.47f,0,12.1f,1.07f,4.11f,true);
                using(Place(0,-2,0,1)) Fence(12,Safety);
                for(int i=-1;i<=1;i++)
                {
                    Box(Navy,i*4,1.84f,0,2.48f,1.75f,3.26f);
                    using(Place(i*4,-1.63f,0,1.84f)) Wheel(.72f);
                }
            }
            using(Place(30,40,0))
            {
                Box(Slab,0,4.9f,3,36,10.21f,7.43f,true);
                for(int i=0;i<4;i++)
                {
                    float x=i*10-15;
                    Box(Plaster,x,6,-3,3,12.24f,12,true);
                    Box(Iron,x,12.57f,-3,3.8f,1.5f,12.48f);
                    Ladder(x,0,-9.21f,13.72f);
                    for(int j=0;j<8;j++)
                        Box(Red,x-.94f,j*.71f+1.35f,-9.03f,j%4==0?.94f:.51f,.104f,.09f);
                    if(i==3) continue;
                    x+=5;
                    Box(Teal,x,4,-3,7.25f,8.28f,2.19f,true);
                    for(int j=1;j<=5;j++) Box(Forest,x,j*1.47f,-4.14f,7.03f,.39f,.41f);
                    for(int j=-1;j<=1;j+=2)
                    {
                        Box(Iron,x+j*2.66f,8.4f,-3,.55f,9.31f,.62f);
                        Glow(Signal,x+j*2.66f,12.93f,-3,.6f,.47f,.71f);
                    }
                    Box(Slab,x,.21f,-8,7.3f,.66f,7,true);
                    Box(Glass,x,.59f,-8,6.71f,.052f,6.64f);
                    for(int j=0;j<7;j++)
                        Box(Mist,x+Mathf.Sin(j*9.1f)*1.5f,.625f,-5.4f-j*.88f,1.19f,.035f,.085f);
                    using(Place(x,-11.73f)) Fence(9);
                }
                Reveal("Spare gate",d=>d.chapter>=13,m=>
                {
                    for(int j=-1;j<=1;j+=2)
                        m.Cable(V(j*15,9.69f,-9.4f),V(j*5,11.19f,-9.4f),4,.153f);
                });
                Box(Amber,0,13.54f,-3,35,.51f,3.8f);
                using(Place(0,-4.85f,0,13.73f)) Fence(35,Paper);
                Box(Navy,-8,16,-3,12,4.72f,4.8f);
                for(int i=0;i<4;i++) WallWindow(-12.36f+i*2.88f,16.56f,-5.45f,2.46f,1.87f,true);
                Box(Tar,-8,18.56f,-3,13,.41f,6);
                Sign("LOCK 02",-8,19.73f,-5.68f,9.06f,2,Navy,Paper);
            }
            using(Place(-31,41,-3)) Substation();
            using(Place(-39,1,-90)) House(24,9,2,Navy,false);
            using(Place(-29,-37,-144)) WaterTower(Red,"02");
            using(Place(31,-35,141)) Storeyard();
            using(Place(34,3,90)) House(22,10,3,Teal,false);
        }
    }
}
