using UnityEngine;
using static Courier.Enamel;

namespace Courier
{
    internal sealed partial class Yard
    {
        internal void Landmark(Landmark find,int id)
        {
            switch(find.kind)
            {
                case 0: Wreck(id); break;
                case 1:
                    using(Place(1.66f,4.8f,id*6)) Watchtower(id==6?Pine:Oxide,id==1?"03":id==6?"08":"17");
                    using(Place(-3,3,16)) DrumRack();
                    using(Place(-4,1,23)) Bicycle();
                    using(Place(-2.96f,2.96f,16,1.09f))
                    {
                        Box(Paper,0,0,0,.46f,.067f,.27f);
                        Box(Oiled,0,.041f,0,.061f,.042f,.27f);
                        if(id==6)
                            for(int n=0;n<3;n++)
                                using(Place(.7f*(n-1),n%2*.21f,n*123,n==1?.091f:0)) Crow();
                        else
                            using(Place(.69f,0,0,.23f)) ClockFace(.24f);
                    }
                    break;
                case 2:
                    using(Place(0,5.6f,id==5?-5:4)) ShelterDoor(find.name,id);
                    using(Place(-4,.41f,18)) Tires(3);
                    break;
                case 3:
                    using(Place(.6f,5.83f,id==2?8:-4)) Chapel(id==2);
                    for(int n=0;n<4;n++)
                        using(Place(-4.54f,1.75f+n*1.43f,6-n*5)) Memorial(n==1);
                    break;
                case 4:
                    using(Place(2.34f,4.43f,24)) Tent(id==7?Wheat:Pea);
                    using(Place(-3.37f,4.16f,-22)) Tent(id==10?Oxide:Sage);
                    using(Place(-2,.73f)) Stove();
                    using(Place(3,-1,62)) Bicycle();
                    using(Place(-3.1f,-1.1f,-12)) Stack(Sand);
                    using(Place(4,1,20)) Flag(5,id==14?Paper:Red);
                    if(id==7)
                        for(int n=0;n<3;n++)
                        using(Place(-3.27f+n*.33f,.21f,102+n*14))
                        {
                            Box(Boot,0,.24f,0,.22f,.47f,.24f);
                            Box(Rubber,0,.093f,-.09f,.22f,.17f,.42f);
                            Box(Zinc,0,.16f,-.28f,.22f,.087f,.11f);
                        }
                    if(id==10) using(Place(-3.79f,.84f,-22))
                    {
                        Box(Pine,0,1.16f,0,.13f,2.46f,.14f,true);
                        Box(Pine,0,1.98f,0,1.12f,.11f,.14f);
                        Box(Amber,0,1.43f,-.16f,.58f,1.23f,.23f);
                        for(int s=-1;s<=1;s+=2)
                            Beam(Amber,V(s*.28f,1.97f,-.16f),V(s*.45f,1.18f,-.16f),.21f);
                        Letter("NELL",Boot,Straw,0,1.71f,-.281f,.46f,.16f);
                    }
                    break;
                case 5:
                    using(Place(-.83f,4.72f,-12)) FieldVan(id==3?Blue:id==11?Oxide:Teal,find.name);
                    using(Place(3.4f,3.7f)) Anemometer(id==11?9:5);
                    using(Place(-4.06f,.93f,35)) Stack(Sage);
                    Box(Tar,3.21f,1.13f,.41f,1.77f,.28f,.63f);
                    Box(Iron,3.21f,.55f,.41f,.13f,1.13f,.18f,true);
                    for(int i=0;i<3;i++) Drum(i==2?Ice:Honey,i*.37f+2.8f,1.54f,.41f,.12f,.54f,7);
                    if(id==11)
                    {
                        Drum(Iron,-2.91f,1.1f,1.18f,.095f,2.21f);
                        Drum(Zinc,-2.91f,2.31f,1.18f,.17f,.42f,10,.6f);
                        Drum(Glass,-2.91f,2.53f,1.18f,.54f,.038f);
                    }
                    if(id==17)
                    {
                        Box(Paper,3.21f,1.13f,.073f,.78f,.46f,.04f);
                        for(int n=0;n<6;n++) Box(Coal,2.92f+.11f*n,1.11f,.033f,.073f,.26f+.044f*(n%3),.048f);
                        Glow(Honey,3.24f,1.19f,.003f,.041f,.053f,.02f);
                    }
                    break;
            }
            using(Place(-5.46f,1.46f,32*id)) Weedbed(1.72f,id%2==0);
            using(Place(5.03f,-.83f,44*id)) Weedbed(id==3?2.08f:1.44f,id%3==1);
            using(Place(-1.96f,-1.83f,119)) Scuff(.64f);
            using(Place(2.43f,1.04f,161)) Scuff(.86f);
            // Every approach leaves the same clear space around the amber latch.
            Box(Coal,0,.05f,0,1.62f,.34f,.98f,true);
            Box(Amber,0,.5f,0,1.52f,.71f,.91f,true);
            Box(Coal,0,.865f,0,1.37f,.036f,.79f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(Tar,.54f*s,.62f,0,.125f,.84f,1.03f);
                using(Place(0,-.462f*s,s==-1?180:0))
                    Letter("CACHE",Boot,Candle,0,.51f,0,.88f,.292f);
            }
            Reveal("Sealed",data=>!data.Found(id),m=>
            {
                m.Box(Safety,0,.925f,0,1.65f,.17f,1.01f);
                m.Box(Iron,0,1.056f,0,.48f,.13f,.096f);
                m.Glow(Flame,0,1.21f,0,.32f,.19f,.14f);
                for(int s=-1;s<=1;s+=2) m.Glow(Straw,.54f*s,.77f,-.533f,.166f,.094f,.05f);
                m.LightAt(0,1.46f,-.6f,5,3);
            },true);
            Reveal("Salvaged",data=>data.Found(id),m=>
            {
                using(m.Tilt(V(0,.88f,.46f),106,0,0))
                {
                    m.Box(Safety,0,0,-.5f,1.65f,.17f,1.01f);
                    m.Box(Tar,0,-.084f,-.5f,1.41f,.08f,.83f);
                }
            });
        }

        void Wreck(int id)
        {
            switch(id)
            {
                case 0:
                    using(Tilt(V(0,.81f,4.57f),-74,-7,-4)) FieldVan(Teal,"POST 14",true);
                    using(Place(-4.19f,1,-18)) Stack(Denim);
                    for(int i=0;i<11;i++)
                        using(Place(3.37f*Mathf.Sin(i*3.31f),1.45f+.81f*Mathf.Cos(i*.88f),i*79))
                            Box(i%5==0?Peach:Paper,0,.03f,0,.47f,.038f,.33f);
                    break;
                case 4:
                    using(Place(0,4.49f,-7))
                    {
                        Rail(15);
                        using(Tilt(V(0,-.08f,0),12,0,3))
                        {
                            FlatCar(false);
                            Box(Brick,0,3.38f,0,11.91f,3.63f,3.79f);
                            for(int i=-5;i<=5;i++)
                            {
                                Box(Oiled,i,3.38f,0,.16f,3.71f,3.89f);
                                Drum(Coal,i,5.12f,0,1.73f,1.54f+.51f*Mathf.Cos(i*9),6,.23f);
                            }
                            Sign("COAL",0,3.01f,-2,3.84f,1.36f,Tar,Paper,false);
                        }
                    }
                    break;
                default:
                    using(Tilt(V(0,-.37f,4.31f),4,id==9?12:-13,-7))
                    {
                        var paint=id==9?Oxide:Amber;
                        Axles(1.49f,.46f,.91f);
                        Box(paint,0,1.08f,0,4.79f,.76f,1.92f,true);
                        Box(Glass,.33f,1.86f,0,2.58f,.85f,1.72f,true);
                        using(Tilt(V(-1.12f,1.82f,0),0,0,36)) Box(Glass,0,0,0,.47f,1.09f,1.73f);
                        Box(paint,.2f,2.3f,0,2.91f,.19f,1.87f);
                        Box(Soot,.12f,1.85f,0,.17f,.91f,1.84f);
                        Box(Zinc,0,.81f,0,5.02f,.21f,1.96f);
                        using(Tilt(V(-1.92f,1.92f,0),0,0,-49)) Box(Brick,0,0,0,1.56f,.13f,1.91f);
                        for(int j=0;j<3;j++) Box(Brick,j-.3f,1.12f,-.97f,.47f,.21f,.045f);
                    }
                    using(Place(-2.9f,1.39f,3)) Tires(2);
                    if(id==9)
                    {
                        Box(Iron,4.25f,2.36f,1,.27f,5.13f,.27f,true);
                        for(int i=-1;i<=1;i+=2)
                            using(Tilt(V(4.25f,4.31f,1),0,0,i*31)) Box(Red,0,0,0,3.6f,.4f,.14f);
                        Glow(Signal,4.25f,3.04f,.84f,.59f,.58f,.21f);
                    }
                    else using(Place(3.7f,.96f,-29)) DrumRack();
                    break;
            }
        }

        void Axles(float wheelbase,float radius,float track)
        {
            for(int i=-1;i<=1;i+=2)
            for(int s=-1;s<=1;s+=2)
            {
                var p=V(i*wheelbase,radius,s*track);
                Pipe(Rubber,p-Vector3.forward*.21f,p+Vector3.forward*.21f,radius,12);
                Pipe(Iron,p,p+Vector3.forward*(s*.24f),radius*.61f,10);
                Pipe(Zinc,p,p+Vector3.forward*(s*.27f),radius*.27f,8);
            }
        }

        void FieldVan(Enamel paint,string code,bool wreck=false,bool medic=false)
        {
            Axles(1.91f,.54f,1.08f);
            Box(Tar,0,.61f,0,5.94f,.46f,1.94f,true);
            Box(Plaster,0,1.65f,0,5.78f,1.85f,2.16f,true);
            Box(paint,0,1.49f,0,5.89f,.82f,2.26f);
            Box(Paper,0,2.66f,0,5.93f,.21f,2.39f);
            Box(Glass,-2.94f,2.16f,0,.12f,.74f,1.97f);
            Box(Iron,-2.99f,2.16f,0,.06f,.86f,.085f);
            Box(Tar,-2.94f,1.35f,0,.14f,.46f,1.17f);
            Box(Zinc,-2.99f,.84f,0,.24f,.24f,2.3f);
            for(int s=-1;s<=1;s+=2)
            {
                using(Place(0,0,s==1?180:0))
                {
                    Letter(code,paint,Paper,-s*.89f,1.51f,-1.139f,3.42f,.65f);
                    WallWindow(s*2.09f,2.17f,-1.12f,1.11f,.63f,false);
                    Box(Iron,s*1.92f,1.61f,-1.16f,.33f,.084f,.09f);
                    Box(Glass,s*2.71f,1.98f,-1.29f,.19f,.39f,.23f);
                    Box(Iron,s*2.72f,1.79f,-1.2f,.07f,.085f,.24f);
                }
                Pipe(wreck?Zinc:Paper,V(-2.96f,1.32f,s*.83f),V(-3.05f,1.32f,s*.83f),.19f);
                Box(Red,2.96f,1.32f,s*.86f,.08f,.36f,.21f);
            }
            if(wreck) return;
            if(medic)
            {
                for(int i=-1;i<=1;i+=2) Glow(Ice,-2.12f,2.94f,i*.63f,.47f,.36f,.66f);
                Box(Pine,.68f,2.99f,0,2.67f,.57f,1.96f);
                return;
            }
            Box(Tar,.67f,2.99f,0,2.23f,.45f,1.99f);
            using(Place(.71f,0,21,3.23f)) Dish(1.34f,false);
            Box(Iron,-1.62f,4.5f,.74f,.083f,3.7f,.084f);
            Glow(Signal,-1.62f,6.38f,.74f,.17f,.27f,.17f);
            Ladder(2.39f,.36f,-1.27f,2.87f);
        }

        void Watchtower(Enamel color,string number)
        {
            for(int i=0;i<4;i++)
            using(Place(0,0,90*i))
            {
                Beam(color,V(-2.29f,0,-2.29f),V(-1.55f,7,-1.55f),.4f,.41f,true);
                Box(Slab,-2.29f,.21f,-2.29f,1.12f,.94f,1.12f,true);
                Beam(Pine,V(-2.29f,0,-2.29f),V(1.59f,7,-1.59f),.19f);
                Beam(Pine,V(2.29f,0,-2.29f),V(-1.59f,7,-1.59f),.19f);
                WallWindow(0,8.84f,-1.65f,2.61f,1.13f,i%2==0);
                using(Place(0,-2.72f,0,7)) Fence(5.42f,color);
            }
            Box(Soot,0,6.81f,0,5.7f,.53f,5.7f,true);
            Box(color,0,8.43f,0,3.25f,2.97f,3.25f,true);
            Box(Tar,0,10.18f,0,4.78f,.46f,4.78f,true);
            Ladder(1.94f,0,-2.94f,7.96f);
            Sign(number,-.67f,6.92f,-2.97f,2.9f,1.42f,Coal,Paper,false);
            using(Place(1.28f,1,0,10.41f)) Flag(4,Red);
            LightAt(0,6.31f,-2.43f);
        }

        void ShelterDoor(string name,int id)
        {
            Box(Slab,0,2.05f,0,11.43f,4.76f,6.58f,true);
            Box(Tar,0,4.69f,0,11.81f,.58f,6.97f);
            Box(Iron,0,1.65f,-3.37f,4.31f,3.74f,.42f);
            Box(Coal,0,1.61f,-3.64f,.13f,3.43f,.09f);
            for(int i=-1;i<=1;i+=2)
            {
                Box(Soot,i*4.08f,2.41f,-3.34f,2.38f,.56f,.24f);
                Box(Coal,i*4.08f,2.41f,-3.48f,2.07f,.31f,.08f);
                Box(id==8?Soot:Safety,i*1.99f,1.7f,-3.61f,.26f,3.38f,.13f);
                using(Place(i*4,-4.53f)) Fence(2.8f);
            }
            Sign(name,0,4.04f,-3.63f,5.61f,.91f,Tar,Paper);
            using(Place(-.76f,-3.82f,0,1.61f)) Wheel(.52f);
            if(id==8)
                using(Tilt(V(3.98f,2.21f,-3.62f),11,0,4))
                    Box(Ice,0,-.48f,0,1.04f,1.39f,.036f);
            if(id==5)
            {
                Box(Paper,3.98f,1.61f,-3.35f,1.51f,1.12f,.082f);
                for(int i=0;i<6;i++) Box(Iron,3.98f,1.21f+i*.147f,-3.42f,1.23f,.055f,.08f);
                Box(Dust,3.54f,.17f,-4.09f,.91f,.31f,.58f);
            }
            Box(Tar,-3.18f,5.25f,0,2.2f,.78f,2.16f);
            Drum(Tar,-3.18f,6.54f,0,.42f,2.13f);
            Drum(Oxide,-3.18f,7.54f,0,.79f,.53f,8,.31f);
            Glow(Signal,0,3.37f,-3.81f,.33f,.17f,.13f);
            if(id==13)
                using(Place(2.94f,0,16,5)) Flag(6,Blue);
        }

        void Memorial(bool angled)
        {
            using(Tilt(V(0,.13f,0),0,0,angled?21:0))
            {
                Box(Pine,0,.79f,0,.17f,1.87f,.14f,true);
                Box(Pine,0,1.13f,0,1.13f,.17f,.15f);
                Box(Sand,0,.55f,-.089f,.49f,.33f,.1f);
            }
            Box(Slab,0,.092f,-.41f,.89f,.28f,1.29f,true);
            Glow(Honey,.12f,.36f,-.54f,.13f,.21f,.12f);
        }

        void Chapel(bool intact)
        {
            House(5.8f,5.6f,1,Brick,true,false);
            Box(Plaster,.96f,5.13f,-.83f,2.66f,1.84f,2.56f);
            for(int i=0;i<4;i++) using(Place(.96f,-.83f,90*i))
                Box(Plaster,1.06f,7.06f,-1.06f,.46f,2.92f,.46f);
            Drum(Oiled,.96f,7.06f,-.83f,.72f,1.23f,12,.31f);
            Drum(Amber,.96f,6.41f,-.83f,.81f,.16f,12);
            Drum(Tar,.96f,8.35f,-.83f,2,.34f,8);
            if(intact)
            {
                Drum(Teal,.96f,8.94f,-.83f,1.33f,1.18f,12,1.79f);
                Drum(Teal,.96f,9.94f,-.83f,1.79f,.84f,12,1.36f);
                Drum(Forest,.96f,11.12f,-.83f,1.36f,1.56f,12,.16f);
                Box(Amber,.96f,12.71f,-.83f,.16f,2.28f,.17f);
                Box(Amber,.96f,13,-.83f,1.42f,.17f,.19f);
                for(int j=0;j<6;j++)
                {
                    float x=.28f+j*.39f;
                    float y=1.29f+.16f*Mathf.Sin(j*7);
                    var metal=j%2==0?Amber:Zinc;
                    Box(metal,x,y,-2.93f,.059f,.4f,.085f);
                    Box(metal,x,y+.19f,-2.93f,.19f,.117f,.085f);
                    Box(metal,x+.072f,y-.15f,-2.93f,.12f,.066f,.08f);
                }
            }
            else using(Tilt(V(.96f,8.53f,-.83f),8,0,-17))
            {
                Drum(Brick,0,.98f,0,1.83f,2.03f,8,.26f);
                Box(Amber,0,2.56f,0,.16f,1.68f,.17f);
                Box(Amber,0,2.72f,0,1.13f,.17f,.19f);
            }
            if(!intact)
            {
                Beam(Oiled,V(.96f,6.36f,-.83f),V(1.61f,5.76f,-3.82f),.085f);
                Box(Oiled,1.61f,2.9f,-3.82f,.086f,5.86f,.089f);
                Box(Zinc,1.71f,.69f,-3.82f,.078f,.41f,.079f);
                Box(Zinc,1.71f,.54f,-3.82f,.17f,.22f,.095f);
            }
            LightAt(.81f,6.46f,-1,8,4);
        }

        void Tent(Enamel cloth)
        {
            for(int side=-1;side<=1;side+=2)
            {
                using(Tilt(V(side*.86f,1.12f,0),0,0,-side*51))
                    Box(cloth,0,0,0,2.93f,.128f,4.39f,true);
                for(int j=-1;j<=1;j+=2)
                    Beam(Pine,V(side*1.73f,0,j*2),V(0,2.18f,2*j),.093f);
                Box(Pea,side*.91f,.6f,-2, .69f,1.31f,.096f);
            }
            Box(Tar,0,.026f,0,3.25f,.1f,4.17f);
            Box(Sand,.08f,.19f,.64f,.97f,.28f,2.19f);
            Box(Wheat,.08f,.41f,1.41f,.94f,.29f,.51f);
            Glow(Honey,.79f,.27f,-1.2f,.24f,.43f,.23f);
            var a=At(V(-1.71f,0,2));
            var b=At(V(0,2.18f,2));
            var c=At(V(1.71f,0,2));
            Tri(a,b,c,life.UV(cloth),false);
            Tri(c,b,a,life.UV(cloth),false);
        }
    }
}
