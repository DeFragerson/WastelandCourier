using UnityEngine;
using static Courier.Enamel;

namespace Courier
{
    public static class Outposts
    {
        public static OutpostLife Build(Transform root)
        {
            var group=new GameObject("Basin service line").transform;
            group.SetParent(root,false);
            var life=group.gameObject.AddComponent<OutpostLife>();
            life.Init();
            for(int i=0;i<Basin.Sites.Length;i++)
            {
                var site=Basin.Sites[i];
                var yard=new Yard(life,group,site.name,site.Center,Quaternion.identity);
                yard.Settlement(site,i);
                yard.Finish();
            }
            for(int i=0;i<Basin.Finds.Length;i++)
            {
                var find=Basin.Finds[i];
                var p=find.pos;
                var (road,index,t,_)=Basin.Nearest(p);
                var direction=p-Vector2.Lerp(road.points[index-1],road.points[index],t);
                var facing=Quaternion.Euler(0,Mathf.Atan2(direction.x,direction.y)*Mathf.Rad2Deg,0);
                var yard=new Yard(life,group,find.name,new Vector3(p.x,Landscape.Height(p.x,p.y),p.y),facing);
                yard.Landmark(find,i);
                yard.Finish();
            }
            life.Finish();
            return life;
        }
    }

    internal sealed partial class Yard
    {
        // Shared service frontage, authored per-site landmarks behind it. Leave
        // the central road and west loading pull-off clear for turning traffic.
        internal void Settlement(Site site,int id)
        {
            Enamel color=id switch
            {
                0=>Teal, 1=>Oxide, 2=>Blue, 3=>Brick, 4=>Claret, 5=>Teal,
                6=>Forest, 7=>Navy, 8=>Red, _=>Denim
            };
            using(Place(11,4,90)) Dispatch(site,id,color);
            if(site.fuel || PumpProject(id)) using(Place(11,18,90)) FillingStation(id);
            if(site.garage || id==PublicWorks.Port) using(Place(-20,18,-90)) Workshop(id);
            if(id==4)
            {
                using(Place(16,-13,90))
                {
                    Rail(14.28f);
                    FlatCar(false,"BUNKS");
                    for(int k=0;k<5;k++)
                        Box(Pine,3.04f,.18f+k*.29f,-3.71f+.42f*k,1.76f,.41f,.51f,true);
                }
            }
            else
            {
                using(Place(16,-13,90))
                {
                    House(12,7,id==0 || id==8?2:1,color,id==2 || id==6 || id==9);
                    Sign("BUNKS",-1.5f,3.24f,-4.16f,3.51f,.79f,Forest,Straw);
                }
            }
            using(Place(12,-21,80)) Stack(color);
            using(Place(-18,-14,id==4?-90:-102+id%5*6)) Shelter(id,color);
            float station=id switch { 1 or 5 or 9=>34, 2 or 6 or 7=>40, _=>38 };
            float setback=id==6 || id==9?11.4f:10.78f;
            using(Place(-setback,station,-9)) Destination(site,color,id);
            using(Place(setback,-station,171)) Destination(site,color,id);
            Avenue(id);
            Approach(id);
            Works(id);
            Dress(id,site);
            if(PumpProject(id) || id==PublicWorks.Port) Restoration(site,id,setback,station);
        }

        void Destination(Site site,Enamel color,int id)
        {
            for(int s=-1;s<=1;s+=2)
            {
                if(id==7)
                {
                    Box(Iron,1.95f*s,3.64f,0,.26f,2.92f,.23f,true);
                    continue;
                }
                Box(Iron,1.95f*s,2.45f,0,.26f,5.3f,.23f,true);
                Box(Slab,1.95f*s,.3f,0,.55f,.7f,.55f,true);
                Box(Safety,1.95f*s,.96f,0,.27f,.31f,.25f);
            }
            Box(Tar,0,3.7f,0,6.2f,2.8f,.28f);
            Box(color,0,3.7f,-.16f,6.07f,2.68f,.08f);
            Letter(site.name,color,Paper,0,4.22f,-.21f,5.86f,1.15f,true);
            Glow(Paper,0,3.54f,-.218f,5.95f,.05f,.04f);
            if(!PumpProject(id) && id!=PublicWorks.Port) Services(site.fuel,site.garage);
            using(Place(0,0,180))
            {
                Letter(site.name,color,Paper,0,4.19f,-.16f,5.89f,1.25f,true);
                Letter("SLOW  20",Coal,Straw,0,2.99f,-.16f,3.9f,.71f,true);
            }
            Box(Iron,0,5.18f,0,6.4f,.19f,.69f);
            BoardTrim(id);
        }

        void Services(bool fuel,bool garage)
        {
            string service=fuel && garage ? "FUEL   REPAIR" : fuel ? "FUEL" : garage ? "REPAIR" : "POST";
            Letter(service,Coal,Straw,0,2.97f,-.21f,service.Length*.41f,.81f,true);
        }

        // The timber power line survives in four towns. Elsewhere the street
        // follows the works, quays, or old airstrip, each with its own lighting.
        void Avenue(int id)
        {
            if(id==0 || id==2 || id==4 || id==9)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    if(id==2 && side<0) continue;
                    float x=8.3f*side;
                    for(int i=0;i<4;i++)
                    {
                        float z=i==0?-53:i==3?50:-47+i*29;
                        float start=i==1?-53:i==2?-18:11;
                        Box(id==9?Oiled:Pine,x,3.95f,z,.29f,8.25f,.29f,true);
                        Box(Tar,x,.94f,z,.35f,2,.35f);
                        Box(Paper,x,1.53f,z,.36f,.28f,.36f);
                        if(id==0 || id==2)
                        {
                            Box(Zinc,x,7.4f,z,2,.14f,.15f);
                            for(int j=-1;j<=1;j+=2)
                            {
                                float dx=x+j*.81f;
                                Drum(Glass,dx,7.61f,z,.086f,.32f,6);
                                if(i>0) Cable(V(dx,7.77f,start),V(dx,7.77f,z),1.7f);
                            }
                        }
                        else if(i>0)
                        {
                            Cable(V(x,7.77f,start),V(x,7.77f,z),1.7f,.065f);
                            if(id==9)
                                for(int n=0;n<9;n++)
                                {
                                    float t=(n+1)*.1f;
                                    using(Tilt(V(x,7.77f-6.8f*t*(1-t),start+t*(z-start)),4,-69,12))
                                    {
                                        var shade=n%3==1?Red:n%3==2?Denim:Paper;
                                        Box(shade,0,-.57f,0,.74f,1.13f,.064f);
                                        Box(n%3==0?Blue:Paper,0,-.71f,0,.79f,.21f,.072f);
                                    }
                                }
                        }
                        if((side<0)==(i%2==0) || id==2)
                        {
                            float px=x-2.1f*side;
                            Beam(Iron,V(x,5.97f,z),V(px,6.56f,z),.135f);
                            Box(Tar,px,6.44f,z,1.22f,.26f,.61f);
                            Glow(id==2?Ice:Candle,px,6.29f,z,1.04f,.08f,.47f);
                            LightAt(px,5.96f,z,17,19);
                        }
                    }
                }
                for(int i=0;i<3;i++)
                {
                    float t=.46f+.186f*i;
                    float y=7.77f-6.8f*t*(1-t);
                    using(Place(id==0 || id==2?9.11f:8.3f,11+39*t,78+i*18,y)) Crow();
                }
                if(id==0 || id==4) Festoon(11,id==4);
                if(id==4) Festoon(-18,true);
                return;
            }

            for(int side=-1;side<=1;side+=2)
            for(int end=-1;end<=1;end+=2)
            {
                using(Place(side*8.27f,end*23.5f,side*90))
                {
                    bool high=id==3 || id==7;
                    float h=high?7.61f:id==6?3.58f:id==8?1.37f:4.6f;
                    var paint=id==3?Amber:id==6?Forest:id==1?Oxide:id==5?Teal:id==8?Red:Slab;
                    Box(paint,0,h*.49f,0,.25f,h+.43f,.25f,true);
                    Box(Soot,0,.27f,0,.54f,.68f,.54f);
                    Box(Paper,0,.84f,0,.27f,.29f,.27f);
                    if(high)
                    {
                        Box(Iron,0,h,0,2.63f,1.21f,.44f);
                        for(int j=-1;j<=1;j++) Glow(id==3?Honey:Ice,j*.81f,h,-.24f,.62f,.85f,.14f);
                        using(Place(.81f,-.1f,side*55,h+.61f)) Crow();
                    }
                    else
                    {
                        Box(Iron,0,h-.28f,0,.7f,.19f,.7f);
                        Glow(id==6?Candle:id==1?Honey:Ice,0,h+.16f,0,.51f,.83f,.51f);
                        Drum(paint,0,h+.86f,0,.71f,.6f,6,.1f);
                    }
                    var tint=id==5 || id==7 || id==8 ? new Color(.47f,.8f,1) : new Color(1,.65f,.33f);
                    life.Lamp(root,At(V(0,h-.45f,-.8f)),high?22:14,high?26:10,tint);
                }
            }
        }

        void Festoon(float z,bool market)
        {
            Cable(V(-8.3f,7.72f,z),V(8.3f,7.72f,z),.7f);
            for(int n=0;n<13;n++)
            {
                float u=.12f+.064f*n;
                float y=7.72f-2.8f*u*(1-u);
                using(Tilt(V(-8.3f+16.6f*u,y,z),12,0,n%2==1?7:-4))
                {
                    if(!market) Box(n%3==0?Oxide:n%3==1?Paper:Amber,0,-.29f,0,.38f,.59f,.04f);
                    else
                    {
                        Box(Iron,0,-.24f,0,.054f,.52f,.054f);
                        Drum(n%3==0?Flame:n%3==1?Straw:Mint,0,-.62f,0,.27f,.47f,6,.23f,true);
                        Drum(Claret,0,-.91f,0,.21f,.13f,6);
                    }
                }
            }
        }

        void WallWindow(float x,float y,float z,float w,float h,bool on)
        {
            Box(Tar,x,y,z,w+.16f,h+.18f,.09f);
            Box(on?Honey:Glass,x,y,z-.05f,w,h,.04f,false,on);
            Box(Pine,x,y,z-.09f,.075f,h,.05f);
            Box(Pine,x,y+h*.17f,z-.09f,w,.075f,.05f);
            Box(Plaster,x,y-h*.5f-.08f,z-.08f,w+.28f,.14f,.27f);
        }

        void Door(float x,float z,Enamel color)
        {
            Box(Tar,x,1.23f,z,1.46f,2.61f,.18f);
            Box(color,x,1.19f,z-.09f,1.27f,2.38f,.06f);
            Box(Glass,x,1.79f,z-.14f,.87f,.75f,.055f);
            Box(Straw,x+.47f,1.08f,z-.18f,.17f,.07f,.12f);
            Box(Slab,x,.09f,z-.39f,1.72f,.22f,.75f,true);
        }

        void Dispatch(Site site,int id,Enamel color)
        {
            // The service clerk stands behind the little writing ledge at (11, 4).
            Box(Slab,0,-.05f,3,10,.17f,9);
            Box(Soot,0,1.65f,3.82f,7.2f,3.5f,5.5f,true);
            Box(color,0,1.8f,3.79f,7.34f,2.72f,5.64f);
            for(int n=0;n<8;n++)
            {
                Box(n%2==0?Pine:Iron,0,.65f+.34f*n,.935f,7.26f,.046f,.08f);
                Box(Iron,-3.68f,.65f+.34f*n,3.81f,.08f,.04f,5.63f);
            }
            Box(Paper,0,3.04f,3.79f,7.52f,.34f,5.8f);
            Box(Tar,0,3.38f,3.81f,7.94f,.24f,6.24f,true);
            WallWindow(-.85f,1.99f,.86f,3.16f,1.35f,true);
            using(Place(3.68f,3.5f,-90,0)) WallWindow(0,1.97f,0,2.5f,1.24f,id%3!=0);
            Door(2.25f,.83f,Oiled);
            Box(Oiled,-.1f,.55f,-.6f,2.85f,1.08f,.63f,true);
            Box(Wheat,-.1f,1.117f,-.6f,3,.115f,.72f);
            Letter(site.keeper,Oiled,Straw,-.1f,.74f,-.923f,1.31f,.38f);
            for(int n=0;n<3;n++)
            {
                using(Place(-1+n*.045f,-.66f,n*16))
                    Box(n==1?Dust:Paper,0,1.19f+n*.026f,0,.34f,.024f,.24f);
            }
            Counter(id);
            for(int side=-1;side<=1;side+=2)
            {
                Box(Pine,2.86f*side,1.55f,-1.32f,.2f,3.23f,.2f,true);
                Beam(Pine,V(2.86f*side,2.26f,-1.32f),V(2.86f*side,3.19f,-.49f),.15f);
            }
            Box(Iron,0,3.23f,-.34f,6.54f,.18f,3.13f);
            Glow(Candle,0,3.09f,-.65f,2.18f,.09f,.2f);
            LightAt(0,2.8f,-.75f,9,4);
            Sign("Dispatch",0,3.67f,-1.81f,5.5f,.93f,color,Paper);
            using(Place(3.16f,-.38f,-90))
                Sign((id+1).ToString("00"),0,3.84f,0,2.22f,1.42f,Coal,Amber);
            using(Place(0,0,0,.05f)) Person(id,color,true);
            using(Place(-3.4f,-.47f,-6)) Stack(Brick);
            Box(Teal,3.89f,.72f,-.2f,.72f,1.47f,.66f,true);
            Box(Tar,3.89f,1.21f,-.54f,.57f,.11f,.04f);
            Sign("POST",3.89f,.87f,-.54f,.57f,.24f);
            Box(Sand,3.89f,1.5f,-.2f,.85f,.11f,.76f);
            for(int i=-1;i<=1;i+=2)
            {
                Box(Straw,2.2f*i,.04f,-3.39f,.13f,.04f,2.86f);
                Box(Straw,2.2f*i,.04f,-1.96f,1.15f,.04f,.13f);
            }
        }

        void FillingStation(int id)
        {
            Box(Slab,0,-.06f,5.1f,13,.18f,17);
            Box(Plaster,0,.1f,0,6.8f,.25f,1.72f,true);
            for(int i=-1;i<=1;i+=2)
            {
                Solid(3*i,2.41f,0,.39f,4.85f,.39f);
                Solid(i*1.44f,.95f,0,.89f,.83f,.66f);
                Solid(i*1.44f,1.77f,0,1.03f,.89f,.72f);
                Box(Tar,i*1.44f,.42f,0,.98f,.43f,.72f);
                Box(Amber,3.88f*i,.5f,0,.3f,1.1f,.3f,true);
                Box(Rubber,3.88f*i,.61f,0,.33f,.21f,.33f);
                Box(Iron,.2f+i*2,.35f,8.3f,.48f,.76f,2.81f,true);
            }
            Box(Iron,0,4.65f,.74f,10.2f,.37f,7.91f,true);
            Solid(.2f,1.32f,8.3f,7.24f,2.39f,2.2f);
            if(!PumpProject(id)) PumpFinish(2,id);
        }

        void PumpFinish(int stage,int id)
        {
            bool open=stage==2;
            var paint=open?Oxide:stage==1?Safety:Rust;
            var trim=open?Paper:stage==1?Iron:Soot;
            for(int i=-1;i<=1;i+=2)
            {
                Box(paint,3*i,2.41f,0,.39f,4.85f,.39f);
                Box(trim,3*i,1.02f,0,.46f,.22f,.46f);
                Box(trim,3*i,1.5f,0,.46f,.22f,.46f);
                using(Place(i*1.44f,0))
                {
                    Box(open?Red:paint,0,.95f,0,.89f,.83f,.66f);
                    Box(trim,0,1.77f,0,1.03f,.89f,.72f);
                    Box(open?Red:paint,0,2.24f,0,1.11f,.11f,.79f);
                    if(!open)
                    {
                        if(stage==0) Boards(0,1.41f,-.423f,1.27f,1.62f);
                        else
                        {
                            Box(Tar,0,1.82f,-.37f,.83f,.54f,.06f);
                            Cable(V(.22f,2,-.41f),V(-.38f,1.49f,-.4f),.42f,.066f);
                        }
                        continue;
                    }
                    Letter("D-2",Coal,Straw,0,1.89f,-.37f,.86f,.4f,true);
                    Box(Iron,0,1.51f,-.39f,.46f,.115f,.13f);
                    Cable(V(.55f,1.88f,0),V(.92f,1.49f,-.19f),1.18f,.085f);
                    Beam(Oiled,V(.91f,1.39f,-.18f),V(.63f,1.87f,-.2f),.14f);
                    Drum(Straw,0,2.39f,0,.17f,.26f,10,.17f,true);
                }
                Glow(Candle,i*2.44f,4.4f,-.66f,2.46f,.16f,.86f);
                using(Place(i*5.23f,.77f,-90*i))
                    Letter("FUEL",Oxide,Paper,0,4.87f,0,3.65f,.76f,true);
            }
            Box(paint,0,4.91f,.74f,10.39f,.93f,8.2f);
            Box(trim,0,5.42f,.74f,10.53f,.13f,8.33f);
            if(open)
            {
                Letter("DIESEL",Oxide,Paper,0,4.9f,-3.38f,4.92f,.82f,true);
                Sign("4L FOR 3",0,3.34f,-1.32f,4.3f,.82f,Teal,Paper);
                LightAt(0,4,-.9f,14,11);
            }
            else PumpRefit(stage);
            using(Place(.2f,8.3f))
            {
                Pipe(open?Paper:stage==1?Zinc:Rust,V(-3.6f,1.48f,0),V(3.6f,1.48f,0),1.27f,16);
                for(int i=-1;i<=1;i+=2)
                    Pipe(paint,V(i*2,1.48f,0),V(i*2+.25f,1.48f,0),1.31f,16);
                Drum(Tar,0,2.82f,0,.56f,.24f);
                if(open) Letter("DIESEL",Paper,Red,0,1.48f,-1.3f,2.2f,.56f);
                if(stage!=0 && PumpProject(id)) NewTank(id);
            }
            if(open && id==PublicWorks.ArrayHill)
                for(int i=-4;i<=4;i++) Glow(Honey,i*1.13f,4.37f,-3.16f,.38f,.24f,.34f);
        }

        void Workshop(int id)
        {
            // A real open service bay. Lift and tool wall are set behind the apron.
            Box(Slab,0,-.12f,2,18,.31f,21);
            Box(Brick,4.5f,3,5.5f,8.8f,6.25f,11,true);
            Box(Plaster,-4,3,11,10,6.2f,.49f,true);
            Box(Brick,-8.66f,3,5.5f,.66f,6.2f,11,true);
            Box(Iron,0,6.1f,5.5f,18.9f,.63f,12.16f,true);
            using(Place(-9,5.5f,90))
            {
                Damp(10.6f,5.78f,-.024f,true);
                Box(Plaster,0,1.21f,-.04f,10.83f,.43f,.19f);
                Box(Tar,0,.36f,-.046f,10.83f,.53f,.21f);
                WallWindow(-2.1f,3.74f,-.083f,4.62f,2.12f,false);
                Sign((id+1).ToString("00"),3.19f,3.75f,-.126f,3.07f,2.71f,Brick,Paper,false);
                using(Place(-2.3f,-1.34f,-4)) DrumRack();
                using(Place(2.35f,-1.48f,-14)) Stack(Pea);
                using(Place(.3f,-1.54f)) Weedbed(.96f,true);
            }
            Box(Glass,0,5.9f,-.68f,18.4f,.81f,.05f);
            Box(Iron,-4.11f,5.1f,.23f,8.43f,.96f,.61f,true);
            for(int i=0;i<5;i++) Box(Zinc,-4.11f,4.7f+.17f*i,-.11f,8.31f,.08f,.13f);
            Door(1.7f,-.08f,Teal);
            Box(Tar,-4.21f,.61f,10,6,1.14f,1,true);
            Box(Pine,-4.21f,1.22f,10,6.1f,.19f,1.13f);
            for(int i=-1;i<=1;i+=2)
            {
                Solid(-4.17f+2.63f*i,1.55f,6,.54f,3.12f,.93f);
                Box(Tar,-4.17f+2.63f*i,1.55f,5.51f,.23f,2.42f,.1f);
            }
            using(Place(-10.08f,2)) Tires(5);
            using(Place(-7.57f,-1.2f)) Tires(3);
            using(Place(6.78f,-1.4f)) Stack(Forest);
            using(Place(.19f,-2.96f,71)) DrumRack();
            if(id!=PublicWorks.Port)
            {
                GarageFinish(2);
                using(Place(.37f,-1.28f,-27)) Person(12,Navy,false);
            }
        }

        void GarageFinish(int stage)
        {
            bool open=stage==2;
            var paint=open?Safety:stage==1?Zinc:Rust;
            WallWindow(5.67f,2,-.03f,4.2f,1.7f,open);
            for(int i=-1;i<=1;i+=2)
            {
                Box(paint,-4.17f+2.63f*i,1.55f,6,.54f,3.12f,.93f);
                Box(paint,-4.17f+1.77f*i,.28f,6,1.4f,.24f,.32f);
                if(open) Box(Wheat,-4.17f+2.12f*i,.04f,.29f,.15f,.03f,13.75f);
            }
            if(!open) return;
            Sign("GARAGE",0,6.16f,-.79f,9.5f,1.42f,Oxide,Paper);
            Glow(Candle,-4.1f,5.61f,4.3f,3.21f,.21f,.62f);
            LightAt(-4.1f,4.35f,4.4f,13,17);
            for(int i=0;i<7;i++)
                Box(i%2==0?Red:Safety,-6.84f+.57f*i,1.56f,9.7f,.39f,.5f,.34f);
        }
    }
}
