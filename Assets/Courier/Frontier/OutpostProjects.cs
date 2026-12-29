using UnityEngine;
using static Courier.Enamel;

namespace Courier
{
    internal sealed partial class Yard
    {
        static bool PumpProject(int id) => id is PublicWorks.Kiln or PublicWorks.ArrayHill;

        // Positions, hard surfaces and collision stay in the settlement mesh.
        // Each phase adds one shared-material batch, signs included.
        void Restoration(Site site,int id,float setback,float station)
        {
            var phases=new GameObject[3];
            for(int stage=0;stage<phases.Length;stage++)
                phases[stage]=Joint($"Works {stage}",Vector3.zero,yard=>
                {
                    bool pump=PumpProject(id);
                    bool fuel=site.fuel || pump && stage==2;
                    bool shop=site.garage || id==PublicWorks.Port && stage==2;
                    using(yard.Place(-setback,station,-9)) yard.Services(fuel,shop);
                    using(yard.Place(setback,-station,171)) yard.Services(fuel,shop);
                    if(pump)
                    {
                        using(yard.Place(11,18,90)) yard.PumpFinish(stage,id);
                        using(yard.Place(9.1f,-4.2f,14)) yard.PetrolFace(stage,3);
                    }
                    else using(yard.Place(-20,18,-90))
                    {
                        yard.GarageFinish(stage);
                        yard.NetLoft(stage);
                    }
                }).gameObject;
            life.RegisterWorks(id,phases);
        }

        void Boards(float x,float y,float z,float w,float h)
        {
            for(int i=-1;i<=1;i+=2)
            {
                float front=z-.055f*i;
                Beam(i==-1?Pine:Sand,V(x-.5f*w,y-.5f*h*i,front),V(x+.5f*w,y+.5f*h*i,front),
                    .105f,.16f+.04f*w);
                for(int s=-1;s<=1;s+=2)
                    Box(Coal,x+.41f*w*s,y+.41f*h*i*s,front-.056f,.058f,.058f,.021f);
            }
        }

        // The balcony hangs from the loft. At pumps it sits on the canopy,
        // clear of the traffic lane below and both service nozzles.
        void Cradle(bool suspended)
        {
            Box(Pine,0,-.1f,0,4.21f,.21f,1.25f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(Zinc,1.88f*s,1.19f,-.52f,.1f,2.41f,.1f);
                if(suspended)
                {
                    Box(Oiled,1.88f*s,2.34f,.91f,.21f,.17f,3.2f);
                    Box(Iron,1.88f*s,2.24f,1.88f,.34f,.32f,.81f);
                }
                Beam(Iron,V(1.88f*s,-.11f,.57f),V(1.88f*s,2.25f,-.53f),.12f);
                Box(Coal,1.88f*s,2.51f,-.51f,.42f,.2f,.42f);
                Drum(Flame,1.88f*s,2.79f,-.51f,.18f,.37f,8,.14f,true);
            }
            Box(Safety,0,1.02f,-.54f,3.83f,.11f,.12f);
            Box(Safety,0,.41f,-.54f,3.83f,.11f,.12f);
            for(int j=-3;j<=3;j++) using(Tilt(V(.54f*j,.41f,-.54f),0,0,-26))
                Box(Tar,0,0,0,.22f,.16f,.13f);
            Box(Brick,.89f,.25f,0,1.07f,.5f,.52f);
            Box(Iron,.89f,.53f,0,1.12f,.11f,.56f);
            using(Place(-.52f,.1f,-28)) Traveller(1);
        }

        void PumpRefit(int stage)
        {
            bool work=stage==1;
            string text=work?"WORKS":"CLOSED";
            for(int i=-1;i<=1;i+=2)
            {
                using(Place(i*5.23f,.77f,-90*i))
                    Letter(text,work?Safety:Rust,work?Coal:Plaster,0,4.87f,0,3.65f,.76f,work);
            }
            if(work)
            {
                Sign("WORKS",0,4.9f,-3.44f,4.75f,.81f,Coal,Straw);
                using(Place(2.91f,-3.05f,0,5.68f)) Cradle(false);
                Cable(V(-3,4.44f,-.3f),V(3,4.44f,-.3f),.84f,.05f);
                Glow(Honey,0,3.54f,-.3f,.41f,.22f,.31f);
            }
            else
            {
                Letter("CLOSED",Tar,Plaster,0,4.9f,-3.38f,4.92f,.82f);
                Cable(V(-3,4.44f,-.42f),V(-2.2f,4.44f,-3.08f),1.6f,.057f);
                for(int i=0;i<5;i++)
                {
                    float x=(i%2==0?1:-1)*(3+i*.39f);
                    Box(Oiled,x,4.99f,-3.38f,.19f,.49f+i*.06f,.06f);
                }
            }
        }

        void NewTank(int id)
        {
            if(id==PublicWorks.Kiln)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    Pipe(Iron,V(3.17f*s,1.48f,0),V(3.33f*s,1.48f,0),1.4f,16);
                    Drum(Brick,s*1.28f,2.93f,0,.22f,.78f);
                    Drum(Safety,s*1.28f,3.37f,0,.31f,.16f);
                }
                Pipe(Rust,V(-1.28f,3.17f,0),V(1.28f,3.17f,0),.125f);
            }
            else
            {
                // Heated riser at Northstar, routed over the old tank saddles.
                for(int s=-1;s<=1;s+=2)
                {
                    float x=2.87f*s;
                    Pipe(Oxide,V(x,2.37f,0),V(x,3.71f,0),.19f);
                    Drum(Paper,x,3.3f,0,.27f,.19f);
                }
                Pipe(Oxide,V(-3.08f,3.61f,0),V(3.08f,3.61f,0),.24f);
                for(int i=-2;i<=2;i++)
                    Pipe(Iron,V(i-.26f,3.61f,0),V(i+.25f,3.61f,0),.29f);
            }
        }

        void NetLoft(int stage)
        {
            if(stage==0)
            {
                Sign("NET LOFT",0,6.16f,-.79f,9.5f,1.42f,Teal,Plaster,false);
                Boards(5.67f,2,-.24f,4.67f,1.98f);
                Boards(1.7f,1.32f,-.37f,1.53f,1.97f);
                // A seine strung across the back wall of the empty bay.
                for(int i=-7;i<=7;i++)
                {
                    float x=-4.21f+i*.46f, y=4.3f+.022f*i*i;
                    Beam(Pine,V(x,y,10.55f),V(x,1.5f,10.55f),.045f);
                    if(i%2==0) Drum(Amber,x,y,10.55f,.15f,.34f);
                }
                for(int j=0;j<7;j++) Cable(V(-7.48f,5.38f-j*.42f,10.55f),V(-.95f,5.38f-j*.42f,10.55f),1.08f);
                return;
            }

            // Switchyard's hoist and the old ferry engine on the bench.
            Box(Oxide,-2.35f,5.53f,7.59f,.52f,.51f,5.97f);
            Box(Safety,-2.35f,5.14f,9.95f,.91f,.54f,.84f);
            Box(Teal,-2.35f,1.75f,9.95f,1.77f,.86f,.83f);
            for(int s=-1;s<=1;s+=2)
            {
                Pipe(Iron,V(-2.35f+s*.28f,5,9.95f),V(-2.35f+s*.63f,2.14f,9.95f),.048f);
                Pipe(Soot,V(-2.35f+s*.26f,1.82f,9.28f),V(-2.35f+s*.26f,1.82f,9.63f),.21f);
            }
            for(int i=-1;i<=1;i++) Drum(Zinc,-2.35f+i*.42f,2.22f,9.87f,.17f,.36f);
            if(stage==1)
            {
                Sign("REFIT",-1.86f,6.16f,-.79f,8.7f,1.42f,Coal,Straw);
                using(Place(5.87f,-1.6f,0,4.21f)) Cradle(true);
                Ladder(2.96f,.25f,-.14f,6.68f);
                Glow(Honey,-2.35f,4.93f,9.47f,.48f,.23f,.27f);
                return;
            }

            using(Place(.37f,-1.28f,-27)) Traveller(1);
            for(int i=0;i<2;i++)
            {
                float x=-6.67f+i*.57f;
                Drum(i==0?Blue:Red,x,2.04f,10.23f,.23f,1.41f);
                Drum(Zinc,x,2.81f,10.23f,.24f,.21f,8,.092f);
                Drum(Iron,x,3.05f,10.23f,.079f,.34f);
            }
            for(int i=0;i<10;i++)
                using(Place(1.72f+(i%2==0?.084f:-.084f),-.41f-.29f*i,i%2==0?12:-9,i<2?.211f:.046f))
                {
                    Box(Soot,0,0,0,.097f,.01f,.128f);
                    Box(Soot,0,0,-.115f,.082f,.01f,.051f);
                }
        }
    }
}
