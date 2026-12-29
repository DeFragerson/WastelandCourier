using UnityEngine;
using static Courier.Enamel;

namespace Courier
{
    internal sealed partial class Yard
    {
        // Bellwater is all light and scenery. These parts intentionally have no
        // colliders, including the letter box, and leave the drowned road open.
        internal static GameObject Bellwater(OutpostLife shop,Transform parent)
        {
            var town=new Yard(shop,parent,"Bellwater",Basin.Nodes[37],Quaternion.identity);
            town.LastPost();
            town.DrownedStreet();
            town.WatchLights();
            town.Finish();
            town.root.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return town.root.gameObject;
        }

        const Enamel Inlet=(Enamel)0x1c333b, Kelp=(Enamel)0x315755, Slate=(Enamel)0x33495c,
            Salt=(Enamel)0x84a5a1, Brass=(Enamel)0xc49b59, Cold=(Enamel)0x88ffcf,
            Halo=(Enamel)0x50c6ae, Wake=(Enamel)0x397c74, Deep=(Enamel)0x19333a;

        void LastPost()
        {
            using(Place(-24,-3,-90))
            {
                Box(Inlet,0,3,0,26,9,12);
                Box(Kelp,0,3.98f,0,26.15f,5.31f,12.15f);
                Box(Salt,0,6.96f,0,26.31f,.48f,12.29f);
                for(int i=0;i<14;i++) Box(Inlet,0,1.1f+i*.41f,-6.1f,25.93f,.07f,.097f);
                for(int i=-4;i<=4;i++)
                {
                    float x=i*2.73f;
                    Box(Deep,x,1.03f,-7.41f,.37f,3.4f,2.73f);
                    Box(Kelp,x,2.85f,-8.47f,.33f,6.34f,.36f);
                    Box(Brass,x,4.09f,-8.47f,.51f,.26f,.51f);
                    for(int s=-1;s<=1;s+=2)
                        Beam(Salt,V(x,3.68f,-8.47f),V(x+s*1.21f,4.98f,-8.47f),.15f);
                    if(i==1) continue;
                    TideWindow(x,3.36f,-6.23f,1.86f,2.51f,i%2==0?Halo:Inlet);
                }
                Box(Pine,0,.75f,-7.27f,25,.33f,3.71f);
                Box(Slate,0,5.11f,-7.27f,25.54f,.41f,3.91f);
                Box(Brass,0,5.38f,-9.2f,25.71f,.17f,.18f);
                for(int i=-4;i<=3;i++)
                {
                    if(i==0 || i==1) continue;
                    float x=(i+.5f)*2.73f;
                    Box(Salt,x,1.99f,-8.53f,2.68f,.13f,.14f);
                    for(int s=-1;s<=1;s+=2) Beam(Salt,V(x+1.17f*s,.91f,-8.53f),V(x-1.17f*s,2,-8.53f),.11f);
                }
                Box(Brass,2.81f,2.36f,-6.26f,3.66f,3.39f,.29f);
                Box(Oiled,2.81f,2.36f,-6.48f,3.36f,3.16f,.23f);
                for(int i=0;i<2;i++) TideWindow(1.99f+i*1.67f,2.87f,-6.69f,1.23f,1.66f,Honey);
                Sign("LAST POST",2.96f,5.71f,-9.37f,13.07f,2.12f,Deep,Candle);
                using(Place(0,0,0,7.41f)) DrownedRoof(27,13,4.19f,Slate);
                for(int j=-2;j<=1;j++)
                    using(Place(j*5.5f,-3.74f,0,8.79f))
                    {
                        Box(Kelp,0,.54f,0,2.73f,2.34f,2.46f);
                        TideWindow(0,.72f,-1.37f,2,1.68f,j%2==0?Cold:Inlet);
                        using(Place(0,0,0,1.76f)) DrownedRoof(3.12f,2.93f,.88f,Inlet);
                    }
                life.Lamp(root,At(V(3,3.38f,-7.51f)),11,15,new Color(1,.63f,.25f));
            }

            using(Place(-23,10)) BellTower();
            using(Place(-21,14.83f,-165))
            {
                Box(Inlet,0,8.41f,.13f,12,2.76f,.32f);
                Box(Brass,0,9.71f,.17f,12.6f,.21f,.63f);
                Box(Brass,0,7.13f,.17f,12.6f,.23f,.63f);
                Sign("LAST POST",0,8.41f,-.086f,11.61f,2.18f,Deep,Candle);
                for(int s=-1;s<=1;s+=2)
                    Beam(Kelp,V(s*5.42f,8.29f,.31f),V(-2,10,2.8f),.21f);
            }

            using(Place(-8,0,-90))
            {
                Drum(Inlet,0,.09f,0,.62f,.31f,12,.48f);
                Drum((Enamel)0x139256,0,.66f,0,.45f,1.07f,12,.45f,true);
                for(int i=0;i<2;i++) Drum(Brass,0,.33f+i*.81f,0,.47f,.081f,12);
                Drum(Brass,0,1.29f,0,.57f,.25f,12,.41f);
                Drum(Brass,0,1.47f,0,.42f,.19f,12,.09f);
                Glow(Candle,0,1.61f,0,.19f,.19f,.19f);
                for(int i=0;i<4;i++) using(Place(0,0,i*90))
                {
                    Glow(Honey,0,.91f,-.47f,.61f,.23f,.071f);
                    Box(Coal,0,.914f,-.52f,.53f,.107f,.073f);
                    Glow(Honey,0,.61f,-.46f,.39f,.243f,.059f);
                    for(int s=-1;s<=1;s+=2)
                        Beam(Teal,V(s*.19f,.72f,-.501f),V(0,.595f,-.501f),.021f);
                }
                life.Lamp(root,At(V(0,1.88f,.13f)),8,7,new Color(1,.69f,.28f));
            }
            // A wind caught the letters at the instant everything stopped.
            for(int i=0;i<44;i++)
            {
                float a=i*.306f, r=5.34f+i*.16f;
                var p=V(-27+Mathf.Cos(a)*r,5.17f+i*.55f,10+Mathf.Sin(a)*r);
                using(Tilt(p,i*37,23*i,29*i))
                {
                    Box(i%4==0?Ice:Paper,0,0,0,.54f,.34f,.056f,false,i%5==0);
                    Box(Red,.17f,.069f,0,.12f,.089f,.067f);
                }
            }
            for(int s=-1;s<=1;s+=2)
            using(Place(-16.66f,s*18.5f,-90))
            {
                Drum(Deep,0,.13f,0,.28f,3.26f,8);
                Drum(Brass,0,1.63f,0,.37f,.28f,8);
                Glow(Honey,0,2.17f,0,.48f,.87f,.49f);
                Drum(Inlet,0,2.78f,0,.57f,.42f,8,.08f);
                Cable(V(0,1.73f,0),V(-5*s,1.97f,1.96f),.81f,.091f);
                Ripple(true,2.18f);
            }
        }

        void BellTower()
        {
            Box(Inlet,0,10.63f,0,8.18f,23,8.18f);
            Box(Slate,0,16.11f,0,8.49f,8.54f,8.49f);
            Box(Kelp,0,11.86f,0,9.21f,.49f,9.21f);
            Box(Brass,0,12.21f,0,8.99f,.19f,8.99f);
            Box(Kelp,0,20.61f,0,9.41f,.62f,9.41f);
            Box(Brass,0,20.96f,0,9.72f,.15f,9.72f);
            for(int i=0;i<4;i++) using(Place(0,0,i*90))
            {
                Box(Kelp,3.86f,10.62f,-3.86f,.91f,22.11f,.89f);
                Glow(Wake,3.86f,10.81f,-4.34f,.093f,20.16f,.13f);
                using(Place(0,-4.37f,0,16.38f)) TideClock(3.09f);
                for(int n=-1;n<=1;n++) TideWindow(n*1.52f,5.21f,-4.19f,.86f,8.12f,n==0?Halo:Wake);
            }
            Drum(Kelp,0,21.84f,0,6.45f,1.68f,8,3.24f);
            Drum(Brass,0,22.84f,0,3.61f,.51f,12);
            Drum(Cold,0,25.46f,0,2.59f,4.84f,12,2.59f,true);
            for(int i=0;i<8;i++) using(Place(0,0,45*i))
            {
                Box(Inlet,0,25.46f,-2.78f,.36f,5.07f,.36f);
                Beam(Kelp,V(0,26.27f,-2.78f),V(1.14f,27.78f,-2.28f),.18f);
                Beam(Kelp,V(0,26.27f,-2.78f),V(-1.14f,27.78f,-2.28f),.18f);
            }
            Drum(Inlet,0,27.92f,0,3.78f,.49f,12);
            Drum(Kelp,0,29.11f,0,4.03f,1.94f,12,2.24f);
            Drum(Slate,0,31.44f,0,2.24f,2.78f,12,.64f);
            Drum(Brass,0,34.53f,0,.64f,3.42f,12,.13f);
            Glow(Cold,0,36.59f,0,.41f,.87f,.41f);
            life.Lamp(root,At(V(2.91f,24.71f,2.92f)),22,42,new Color(.22f,1,.68f));
        }

        void TideClock(float r)
        {
            Pipe(Brass,V(0,0,.15f),V(0,0,-.14f),r,24);
            Pipe(Deep,V(0,0,-.14f),V(0,0,-.22f),r*.936f,24);
            for(int i=0;i<12;i++) using(Tilt(Vector3.zero,0,0,30*i))
                Glow(Halo,0,.79f*r,-.25f,r*.061f,r*(i%3==0?.27f:.17f),.056f);
            using(Tilt(Vector3.zero,0,0,21.5f)) Glow(Cold,0,.23f*r,-.31f,.105f*r,.62f*r,.091f);
            using(Tilt(Vector3.zero,0,0,-102)) Glow(Cold,0,.32f*r,-.36f,.061f*r,.93f*r,.091f);
            Glow(Candle,0,0,-.42f,.145f*r,.145f*r,.11f);
        }

        void DrownedStreet()
        {
            // The intact roofline on the west gives way to crooked chimneys
            // and half-submerged gables towards the old ferry crossing.
            using(Place(-15.5f,85,-161))
            {
                for(int i=-1;i<=1;i+=2)
                {
                    Box(Deep,i*5.51f,2.87f,0,.38f,7.12f,.39f);
                    Box(Brass,i*5.51f,5.87f,0,.45f,.54f,.47f);
                    Glow(Cold,i*5.51f,6.66f,0,.25f,.54f,.26f);
                }
                Sign("BELLWATER",0,4.36f,-.22f,13.79f,2.37f,Deep,Cold);
                Box(Kelp,0,5.74f,-.11f,14.63f,.34f,.78f);
                Glow(Wake,0,2.91f,-.22f,13.3f,.123f,.22f);
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int k=0;k<7;k++)
                {
                    float z=74.5f-k*24.3f;
                    if(k==3) continue;
                    float x=side*(10.77f+Mathf.Sin(k*8.4f+side)*.75f);
                    float h=6.04f+Mathf.Sin(k*.715f+side);
                    using(Place(x,z,90*side))
                    {
                        Box(Deep,0,h*.42f,0,.3f,1.32f*h,.3f);
                        Box(Salt,0,h-.07f,-.53f,.23f,.17f,2.61f);
                        Beam(Slate,V(0,h-1.23f,0),V(0,h-.12f,-1.22f),.146f);
                        for(int i=0;i<3;i++) Box(Brass,0,1.14f+i*.41f,0,.34f,.14f,.34f);
                        Box(Inlet,0,h-.26f,-1.53f,.71f,.25f,.71f);
                        Glow(Cold,0,h-.71f,-1.53f,.49f,.76f,.49f);
                        Box(Brass,0,h-1.15f,-1.53f,.59f,.12f,.59f);
                        if(k==2 || k==4) life.Lamp(root,At(V(0,h-1.37f,-1.53f)),13,10,new Color(.19f,1,.64f));
                    }
                    if(k!=2 && k!=6)
                    {
                        float x2=side*(10.77f+Mathf.Sin((k+1)*8.4f+side)*.75f);
                        Cable(V(x,h,z),V(x2,6.04f+Mathf.Sin((k+1)*.715f+side),z-24.3f),2.73f,.07f);
                    }
                }
                for(int n=0;n<7;n++)
                {
                    float x=side*(59+Mathf.Sin(n*41.7f)*10);
                    float z=79-26*n+side*2;
                    using(Tilt(V(x,-2.7f-(n%3),z),n-2,side*(63+11*(n%5)),n%2==0?-6:9))
                        Cottage(n+5,14+n%3*3,10,n%2==1?4.8f:7.3f);
                }
                for(int k=0;k<15;k++)
                {
                    float z=-84+12.09f*k;
                    float x=side*(79+9*Mathf.Sin(k*7.51f));
                    using(Place(x,z,k*37)) Deadwood(6+k%5);
                    if(k%3==1) using(Place(37*side,z,k*91)) Deadwood(5+k%4);
                }
            }
            using(Place(-27,61,-101)) Cottage(1,22,11,5.7f);
            using(Tilt(V(-26,-1.7f,33),1,-79,-7)) Cottage(2,17,10,4.1f);
            using(Tilt(V(-27,-1.2f,-37),-4,-81,13)) Cottage(3,18,9,6.1f);
            using(Tilt(V(-29,-4.47f,-72),-8,-79,-17)) Cottage(4,22,13,6.5f);
            using(Tilt(V(26,-2.84f,73),4,84,6)) Cottage(6,21,11,6.7f);
            using(Tilt(V(23,-1.27f,42),5,83,-11)) Cottage(7,17,9,5.4f);
            using(Place(27,-6,90)) FerryHall();
            using(Tilt(V(31,-2.76f,-62),6,153,-8)) SunkenBelfry();
            using(Place(25,22,48)) EmptySkiff();
            using(Place(-19,-54,-132)) EmptySkiff();
            using(Place(45,63,107)) EmptySkiff();
            using(Place(-43,-13,-61)) EmptySkiff();
        }

        void Cottage(int seed,float width,float depth,float height)
        {
            var color=seed%2==0?Salt:Kelp;
            Box(Inlet,0,height*.5f-2,0,width,height+4,depth);
            Box(color,0,height*.5f,0,width+.18f,height,depth+.18f);
            Box(Deep,0,height-.28f,0,width+.54f,.43f,depth+.66f);
            int windows=Mathf.FloorToInt(width/3.37f);
            for(int i=0;i<windows;i++)
            {
                float x=width*((i+.5f)/windows-.5f);
                var lamp=(i+seed)%4==0?Cold:(i+seed)%3==1?Wake:Deep;
                TideWindow(x,height-2.03f,-depth*.5f-.13f,1.78f,2.13f,lamp);
                if(i%2==seed%2)
                    Box(Inlet,x+1.29f,height-2.03f,-depth*.5f-.14f,.53f,2.31f,.19f);
                if(i==1 && height>5)
                    using(Place(x,-depth*.5f-.52f,0,1.35f))
                    {
                        Box(Deep,0,0,0,2.82f,.26f,1.37f);
                        for(int n=-2;n<=2;n++) Box(Kelp,n*.6f,.57f,-.54f,.11f,1.06f,.11f);
                        Box(Kelp,0,1.09f,-.54f,2.66f,.16f,.17f);
                    }
            }
            for(int s=-1;s<=1;s+=2)
            {
                using(Place(width*.51f*s,0,-90*s))
                    TideWindow(0,height-2.11f,0,2.42f,2.3f,s==1?Wake:Deep);
                Box(Slate,width*.48f*s,height*.53f,-depth*.5f-.16f,.23f,height,.26f);
            }
            using(Place(0,0,0,height)) DrownedRoof(width+1.28f,depth+1.11f,depth*.37f,seed%3==1?Slate:Deep);
            Box(Kelp,width*.3f,height+depth*.36f,.44f,1.09f,4.47f,1.17f);
            Box(Deep,width*.3f,height+depth*.36f+2.3f,.44f,1.36f,.42f,1.51f);
            if(seed%3==1)
            {
                Box(Inlet,-width*.22f,height+depth*.35f+1.96f,.18f,.16f,5.23f,.17f);
                for(int i=0;i<3;i++)
                    Box(Slate,-width*.22f,height+depth*.35f+2.92f+i*.59f,.18f,4.7f-i,.089f,.12f);
            }
        }

        void TideWindow(float x,float y,float z,float width,float height,Enamel lamp)
        {
            Box(Deep,x,y,z,width+.29f,height+.31f,.21f);
            Box(lamp,x,y,z-.12f,width,height,.06f,false,lamp!=Deep && lamp!=Inlet);
            Box(Inlet,x,y,z-.17f,.102f,height,.094f);
            Box(Inlet,x,y+.14f*height,z-.17f,width,.123f,.092f);
            Box(Salt,x,y-.5f*height-.12f,z-.16f,width+.46f,.18f,.33f);
        }

        void DrownedRoof(float w,float d,float rise,Enamel paint)
        {
            float a=Mathf.Atan2(rise,d*.5f)*Mathf.Rad2Deg;
            float length=V(0,rise,d*.5f).magnitude;
            for(int s=-1;s<=1;s+=2)
            {
                using(Tilt(V(0,rise*.5f,d*.25f*s),a*s,0,0))
                {
                    Box(paint,0,0,0,w,.26f,length+.36f);
                    for(float x=1-w*.5f;x<w*.5f;x+=2.47f)
                        Box(Kelp,x,.127f,0,.091f,.086f,length);
                    Box(Deep,0,0,s*length*.5f,w+.29f,.41f,.24f);
                }
                var p=At(V(s*w*.498f,0,0)); var step=orientation*V(0,0,s*d*.5f);
                Tri(p-step,p+orientation*V(0,rise,0),p+step,life.UV(Kelp),false);
            }
            Box(Salt,0,rise+.08f,0,w+.16f,.18f,.41f);
        }

        void Deadwood(float h)
        {
            using(Tilt(Vector3.zero,0,0,8))
            {
                Drum(Slate,0,h*.39f,0,.26f,h*1.39f,6,.071f);
                for(int i=0;i<4;i++) using(Place(0,0,137*i))
                {
                    float y=(.22f+i*.154f)*h;
                    Beam(Slate,V(0,y,0),V(1.44f,y+.14f*h,0),.15f);
                    Beam(Slate,V(1.44f,y+.14f*h,0),V(2.91f,y+.43f*h,.76f),.087f);
                    Beam(Slate,V(1.44f,y+.14f*h,0),V(1.13f,y+.39f*h,-.7f),.075f);
                }
            }
        }

        void FerryHall()
        {
            Box(Deep,0,.02f,0,25,1.37f,13);
            for(int i=-5;i<=5;i++) Box(Slate,i*2.23f,.61f,-6.69f,.38f,2.41f,1.12f);
            Box(Kelp,0,2.71f,1.73f,21,4.91f,7.17f);
            for(int i=-3;i<=3;i++)
            {
                TideWindow(i*2.79f,3.03f,-1.91f,2.08f,2.03f,i==0?Cold:Inlet);
                Box(Inlet,i*3.35f,3,-5.73f,.34f,5.28f,.38f);
            }
            Box(Inlet,0,5.17f,0,24,.39f,13.92f);
            using(Place(0,0,0,5.46f)) DrownedRoof(25,14,3.52f,Kelp);
            Sign("FERRY",0,5.18f,-7.17f,7.22f,1.61f,Inlet,Cold);
            using(Place(0,-5.78f,0,8.21f)) TideClock(2.16f);
            // Four tickets. Four coats still hanging under the departure board.
            Sign("LAST BOAT",4.96f,3.74f,-5.91f,5.03f,.98f,Deep,Mist);
            for(int i=0;i<4;i++)
            {
                float x=i*1.14f+3.23f;
                Box(i%2==0?Salt:Teal,x,2.34f,-5.81f,.57f,1.31f,.38f);
                Drum(Mist,x,3.07f,-5.81f,.29f,.31f,8,.116f);
                for(int s=-1;s<=1;s+=2)
                    Beam(Kelp,V(x+.29f*s,2.94f,-5.81f),V(x+.47f*s,2.13f,-5.93f),.18f);
            }
            for(int i=0;i<3;i++) Box(Oiled,-5.4f,.93f+i*.24f,-5,4.43f,.19f,.72f);
            life.Lamp(root,At(V(2.9f,4.12f,-4.63f)),14,9,new Color(.15f,.75f,.66f));
        }

        void SunkenBelfry()
        {
            Cottage(3,28,13,8);
            Box(Salt,-6,10,0,7.5f,17,8.56f);
            for(int i=0;i<4;i++) using(Place(-6,0,i*90))
                Box(Kelp,2.86f,20.81f,-2.86f,1.27f,6.19f,1.31f);
            Drum(Inlet,-6,18.59f,0,5.91f,.76f,8);
            Drum(Brass,-6,21.91f,0,2.08f,3.49f,12,.86f);
            Drum(Brass,-6,20.26f,0,2.37f,.58f,12);
            Drum(Cold,-6,19.63f,0,.58f,.91f,8,.49f,true);
            Drum(Inlet,-6,24.03f,0,6.01f,.69f,8);
            Drum(Kelp,-6,25.93f,0,5.77f,3.18f,8,3.33f);
            Drum(Slate,-6,30.32f,0,3.34f,5.65f,8,.33f);
            Drum(Brass,-6,34.82f,0,.29f,3.54f,8,.077f);
            for(int i=-1;i<=1;i++)
                TideWindow(-6+i*2,14.66f,-4.36f,1.21f,4.16f,i==0?Cold:Inlet);
        }

        void EmptySkiff()
        {
            Box(Deep,0,.13f,0,5.71f,.45f,1.66f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(Kelp,0,.51f,s*.86f,5.71f,.67f,.17f);
                Box(Brass,0,.81f,s*.86f,5.72f,.14f,.17f);
                Beam(Kelp,V(-2.85f,.54f,s*.86f),V(-4.3f,.68f,0),.18f,.77f);
                Box(Pine,s*1.42f,.61f,0,.52f,.16f,1.62f);
                Beam(Pine,V(s*1.41f,.62f,0),V(s*2.94f,.19f,s*3.13f),.15f);
            }
            Box(Kelp,2.79f,.51f,0,.21f,.69f,1.74f);
            Box(Deep,2.19f,1.34f,.41f,.13f,1.86f,.11f);
            Glow(Cold,2.19f,2.53f,.41f,.34f,.51f,.32f);
        }

        void WatchLights()
        {
            // Watch 17 heard twenty-three voices. Two of them were still alive.
            for(int i=0;i<23;i++)
            {
                bool warm=i==0 || i==22;
                int side=i%2==0?-1:1;
                float drift=Mathf.Sin(i*17.12f);
                float x=side*(11.73f+3.78f*drift*drift);
                float z=87-i*7.74f;
                if(Mathf.Abs(z)<21) x=side*(i%2==1?17.44f:31.89f);
                using(Place(x,z,180+Mathf.Sin(i*4.31f)*14))
                {
                    Box(Deep,0,.096f,0,1.19f,.21f,1.21f);
                    for(int j=0;j<4;j++) using(Place(0,0,j*90))
                    {
                        Box(Brass,.29f,.84f,-.29f,.058f,1.24f,.058f);
                        if(j%2!=0) continue;
                        // Raised folds at each end give these their paper hulls.
                        using(Tilt(V(0,.24f,-.59f),16,0,0)) Box(Salt,0,0,0,1.23f,.36f,.094f);
                        var a=At(V(-.61f,.078f,-.54f));
                        var b=At(V(-.61f,.42f,-.62f));
                        var bow=At(V(-1.31f,.65f,0));
                        var c=At(V(-.61f,.42f,.62f));
                        var d=At(V(-.61f,.078f,.54f));
                        Tri(a,bow,b,life.UV(Mist),false);
                        Tri(bow,d,c,life.UV(Salt),false);
                        Tri(b,bow,c,life.UV(Slate),false);
                    }
                    Glow(warm?Candle:Cold,0,.91f,0,.55f,1.12f,.55f);
                    Drum(Deep,0,1.57f,0,.53f,.39f,4,.12f);
                    Glow(warm?Flame:Halo,0,1.85f,0,.12f,.21f,.12f);
                    Ripple(warm,1);
                }
            }
        }

        void Ripple(bool warm,float size)
        {
            for(int i=0;i<8;i++)
            {
                float x=.21f*Mathf.Sin(i*1.9f)*size;
                float w=(1.34f-.13f*i)*size;
                var color=warm?i%2==0?Wheat:Brass:i%3==0?Halo:Wake;
                Glow(color,x,.071f+i*.001f,-.81f-i*.42f,w,.025f,.077f+.027f*(i%3));
            }
        }
    }
}
