using UnityEngine;
using static Courier.Enamel;

namespace Courier
{
    internal sealed partial class Yard
    {
        // The clearings end in broken precast panels and windbreaks. Leave both
        // ends of the street open and leave gaps in the outer walls for detours.
        void Dress(int id,Site site)
        {
            var rng=new System.Random(883+id*31);
            bool timber=id==6 || id==9;
            bool scorched=id==1 || id==3 || id==7;
            for(int side=-1;side<=1;side+=2)
            {
                for(int end=-1;end<=1;end+=2)
                {
                    float z=end*51.8f;
                    for(int i=0;i<7;i++)
                    {
                        float x=side*(16.1f+i*4.71f);
                        if(i>1 && rng.Next(7)<2) continue;
                        using(Place(x,z,end<0?180:0))
                            Screen(timber,i==0?1.21f:1.72f+(i%2)*.17f,rng.Next(10));
                    }
                    for(int i=0;i<3;i++)
                        using(Place(side*(15.2f+14.7f*i),z-end*(2+rng.Next(4)),rng.Next(360)))
                            Poplar(rng.Next(6,14),scorched && i!=0,i%2==0);
                    using(Place(side*12.7f,end*43,side*16)) Weedbed(2.8f,scorched);
                    if(id==0 || id==3) using(Place(side*9.87f,end*48.83f,side*end*6)) Barrier();
                }
                using(Place(48.51f*side,0,90*side))
                {
                    for(int i=-10;i<=10;i++)
                    {
                        if(Mathf.Abs(i)<2 || rng.Next(7)<3) continue;
                        using(Place(i*4.71f,0)) Screen(timber,1.84f,rng.Next(10));
                    }
                    for(int i=-2;i<=2;i++)
                        using(Place(i*18.1f,1.08f,rng.Next(180)))
                            Poplar(rng.Next(5,11),scorched,i%2==1);
                }
                // Dirty paint and grit where the concrete apron meets the road.
                for(int j=0;j<28;j++)
                {
                    float z=-47+j*3.32f+rng.Next(8)*.17f;
                    if(Mathf.Abs(z)<7) continue;
                    float x=side*(7.34f+rng.Next(13)*.14f);
                    using(Place(x,z,rng.Next(150))) Scuff(.38f+rng.Next(6)*.11f);
                }
                using(Place(8.5f*side,-23.5f,side*41)) Weedbed(.82f,scorched);
                using(Place(8.5f*side,23.5f,side*41)) Weedbed(.82f,scorched);
                for(int i=0;i<5;i++)
                {
                    float z=side*(31.57f+i*1.1f);
                    Box(i%2==0?Plaster:Soot,side*7.1f,.119f,z,.3f,.21f,1.09f);
                }
            }
            using(Place(14,-4,73))
            {
                Poplar(id%2==0?8:6,scorched,id%2==1);
                Weedbed(1.9f,scorched);
            }
            using(Place(-12.8f,-8.1f,-48))
            {
                Weedbed(1.52f,scorched);
                Poplar(8+id%3,id%2==1,true);
            }
            using(Place(14.8f,-22,71)) Weedbed(2.21f,false);
            using(Place(-11.4f,29,-66)) Weedbed(2.21f,scorched);
            using(Place(21,-23,144)) Poplar(8,false,false);
            using(Place(-19,-5.71f,-61)) Handcart();
            if(id!=4 && id!=7)
            {
                using(Place(-12.7f,-23.61f,-106)) Stack(id%2==1?Denim:Brick);
                using(Place(-12.3f,-24.82f,-118)) Tires(3);
            }
            if(site.fuel || PumpProject(id)) using(Place(9.1f,-4.2f,14)) PetrolBoard(site.Price);
            else using(Place(10.11f,-4.74f,55)) Bicycle();
        }

        // Paired local landmarks, facing the two approaches. A driver can spot
        // the district's trade on the left before the name on the right resolves.
        void Approach(int id)
        {
            float verge=id switch { 3=>13.4f, 7=>9.9f, 8=>12.9f, 9=>12.3f, _=>11.64f };
            float station=id switch { 2=>32, 3=>33, 4 or 5 or 9=>40, 6=>34, _=>37.64f };
            for(int i=0;i<2;i++)
            using(Place(0,0,180*i))
            using(Place(-verge,-station,-13))
            {
                switch(id)
                {
                    case 0:
                        Box(Iron,0,3.4f,0,.31f,7.12f,.31f,true);
                        Box(Slab,0,.47f,0,1,1.23f,1);
                        for(int s=-1;s<=1;s+=2)
                        {
                            using(Tilt(V(0,5.83f,0),0,0,32*s))
                            {
                                Box(Paper,0,0,0,4.74f,.53f,.24f);
                                for(int j=-1;j<=1;j+=2) Box(Red,j*1.86f,0,0,.53f,.54f,.26f);
                            }
                            Pipe(Tar,V(s*.7f,3.6f,-.51f),V(s*.7f,3.6f,.46f),.67f);
                            Pipe(Coal,V(s*.7f,3.6f,-.81f),V(s*.7f,3.6f,-.48f),.48f);
                            Glow(s==1?Signal:Honey,s*.7f,3.6f,-.84f,.57f,.57f,.11f);
                        }
                        for(int j=0;j<3;j++) Box(Paper,0,1.37f+.58f*j,0,.36f,.33f,.37f);
                        break;
                    case 1:
                        Drum(Tar,0,.54f,0,2.38f,1.31f,14);
                        Drum(Oxide,0,3.69f,0,2.24f,5.49f,14);
                        Drum(Paper,0,4.29f,0,2.29f,1.87f,14);
                        Drum(Iron,0,6.83f,0,2.41f,.91f,14,.52f);
                        Drum(Flame,0,7.44f,0,.29f,.52f,8,.25f,true);
                        for(int j=0;j<4;j++)
                            using(Place(0,0,j*90)) Sign("D-2",0,4.29f,-2.33f,2.91f,1.4f,Paper,Oxide,false);
                        Ladder(1.73f,0,-1.59f,7.08f);
                        Solid(0,3.18f,0,4.23f,6.52f,4.23f);
                        break;
                    case 2:
                        Box(Slab,0,.54f,0,2.43f,1.36f,2.21f,true);
                        Box(Blue,0,2.56f,0,.46f,4.62f,.48f,true);
                        using(Place(0,0,0,4.87f))
                        {
                            for(int j=0;j<16;j++)
                            using(Tilt(Vector3.zero,0,0,j*22.5f))
                            {
                                Box(Iron,2.31f,0,0,.29f,.97f,.33f);
                                Glow(Ice,2.31f,0,-.19f,.13f,.91f,.09f);
                                Box(Teal,1.34f,0,0,.17f,.58f,.21f);
                                if(j%4==0) Box(Navy,1.14f,0,0,2.26f,.22f,.21f);
                            }
                            Glow(Flame,0,0,-.33f,.58f,.58f,.38f);
                            Box(Iron,0,2,0,.17f,4.42f,.18f);
                        }
                        break;
                    case 3:
                        for(int s=-1;s<=1;s+=2)
                        {
                            Box(Oiled,s*1.89f,2.21f,0,.54f,4.88f,.68f,true);
                            Box(Slab,s*1.89f,.46f,0,1.15f,1.14f,1.7f);
                            Beam(Oxide,V(s*1.89f,1,0),V(-s*1.8f,4.4f,0),.26f);
                        }
                        Drum(Brick,0,3.27f,0,.81f,2.12f,8,2.82f);
                        Box(Safety,0,5.01f,0,5.43f,1.77f,4.29f);
                        for(int j=-2;j<=2;j++)
                        {
                            Drum(j%2==0?Iron:Soot,j,6.09f,0,1.15f,.95f+.49f*Mathf.Cos(9*j),5,.42f);
                            using(Tilt(V(j*1.02f,5.03f,0),0,0,-26))
                                Box(Coal,0,0,0,.45f,1.66f,4.33f);
                        }
                        Box(Iron,0,5.89f,0,5.61f,.23f,4.47f);
                        Glow(Flame,0,2.17f,0,1.39f,.24f,1.24f);
                        break;
                    case 4:
                        Stall(7);
                        using(Place(-2.12f,-2.19f,38)) Stack(Teal);
                        break;
                    case 5:
                        Box(Slab,0,.62f,0,4.51f,1.49f,2.64f,true);
                        Drum(Teal,0,3.46f,0,1.02f,5.53f,12);
                        Drum(Paper,0,4.57f,0,1.06f,.74f,12);
                        Pipe(Blue,V(0,6.64f,0),V(-1.19f,7.84f,0),1.04f,12);
                        Pipe(Teal,V(-.59f,7.7f,0),V(-3.61f,7.7f,0),1.07f,12);
                        Pipe(Oxide,V(-3.61f,7.7f,0),V(-3.3f,7.7f,0),1.29f,12);
                        Pipe(Blue,V(-3.6f,7.85f,0),V(-4.51f,6.61f,0),1.03f,12);
                        Drum(Teal,-4.49f,3.73f,0,1.04f,6.63f,12);
                        Drum(Slab,-4.49f,.56f,0,1.23f,1.36f,12);
                        Solid(-4.49f,3.37f,0,1.91f,6.85f,1.91f);
                        Pipe(Iron,V(0,3.17f,-1.42f),V(0,3.17f,0),1.33f,12);
                        using(Place(0,-1.61f,0,3.17f)) Wheel(2.29f);
                        Solid(0,3.2f,0,1.74f,6.58f,2.23f);
                        break;
                    case 6:
                        Box(Forest,0,3.59f,0,.41f,7.32f,.42f,true);
                        Box(Paper,0,4.96f,0,4.54f,4.54f,.43f);
                        Box(Teal,0,4.96f,0,4.21f,4.21f,.48f);
                        using(Place(0,-.33f,0,4.96f)) Aid(3.48f);
                        using(Place(0,.33f,180,4.96f)) Aid(3.48f);
                        Box(Slab,0,.42f,0,4.46f,.94f,1.51f,true);
                        for(int j=-3;j<=3;j++)
                        {
                            Drum(Teal,.53f*j,1.04f,0,.19f,.48f,8);
                            Glow(Honey,.53f*j,1.38f,0,.17f,.21f,.17f);
                        }
                        break;
                    case 7:
                        Box(Slab,0,3.76f,0,2.34f,7.88f,1.91f,true);
                        Box(Navy,0,4.43f,0,2.41f,5.94f,2.03f);
                        for(int j=0;j<9;j++) Box(Paper,-.62f,2.13f+.56f*j,0,j%2==0?.96f:.54f,.141f,2.09f);
                        Box(Safety,0,7.64f,0,2.83f,.47f,2.39f);
                        Glow(Ice,0,7.09f,0,2.43f,.29f,2.07f);
                        break;
                    case 8:
                        Drum(Tar,0,.43f,0,1.67f,1.03f,8);
                        for(int j=0;j<4;j++) Drum(j%2==0?Red:Paper,0,1.31f+j*.92f,0,.93f,.92f,8);
                        Solid(0,2.12f,0,1.79f,4.39f,1.79f);
                        Drum(Navy,0,4.62f,0,1.71f,.36f,12);
                        Drum(Mist,0,5.36f,0,1.52f,1.31f,10,2.41f);
                        Drum(Paper,0,6.71f,0,2.41f,1.41f,10,2.14f);
                        Drum(Snow,0,8.02f,0,2.14f,1.22f,10,.43f);
                        Glow(Signal,0,8.83f,0,.43f,.59f,.43f);
                        break;
                    case 9:
                        for(int j=-1;j<=1;j++)
                        {
                            float h=j==0?6.19f:3.89f+j*.42f;
                            Drum(Oiled,j*.74f,h*.47f,0,.38f,h);
                            Drum(Wheat,j*.74f,h*.92f,0,.41f,.41f);
                        }
                        Solid(0,1.86f,0,2.13f,3.81f,.77f);
                        for(int j=0;j<12;j++)
                            using(Tilt(V(0,2.93f,-.59f),0,0,j*30))
                                Box(j%3==0?Paper:Red,1.29f,0,0,.61f,.87f,.49f);
                        Drum(Teal,0,6.11f,0,.99f,.48f);
                        Drum(i==0?Signal:Mint,0,6.98f,0,.64f,1.29f,8,.64f,true);
                        Drum(Tar,0,7.89f,0,1.18f,.68f,8,.28f);
                        using(Place(1.27f,-1.37f)) Tires(2);
                        break;
                }
            }
        }

        // Keep the enamel letters consistent across the district. Each station
        // fits its board with the hardware it has on hand.
        void BoardTrim(int id)
        {
            switch(id)
            {
                case 1:
                    Box(Red,0,5.42f,0,6.45f,.41f,1.12f);
                    Glow(Honey,0,5.69f,0,6.57f,.116f,1.17f);
                    break;
                case 2:
                    Box(Iron,-1.94f,6.33f,0,.13f,2.64f,.14f);
                    for(int n=0;n<3;n++)
                        Box(Iron,-1.94f,5.77f+n*.56f,0,2.77f-n*.57f,.106f,.158f);
                    Glow(Signal,-1.94f,7.72f,0,.24f,.36f,.25f);
                    break;
                case 3:
                    Box(Safety,0,2.09f,0,6.3f,.57f,.35f);
                    for(int n=-4;n<=4;n++)
                        using(Tilt(V(n*.68f,2.09f,0),0,0,29)) Box(Tar,0,0,0,.32f,.53f,.39f);
                    break;
                case 4:
                    for(int n=-5;n<=5;n++)
                    {
                        var shade=n%2==0?Paper:Claret;
                        Box(shade,n*.61f,5.33f,0,.61f,.32f,1.89f);
                        Box(shade,n*.61f,5.04f,0,.61f,.31f,1.94f);
                    }
                    break;
                case 5:
                    for(int s=-1;s<=1;s+=2)
                    {
                        Drum(Teal,s*3.13f,2.6f,0,.28f,5.44f);
                        Drum(Zinc,s*3.13f,1.41f,0,.37f,.22f);
                    }
                    Pipe(Blue,V(-3.04f,5.34f,0),V(3.04f,5.34f,0),.26f);
                    break;
                case 6:
                    for(int s=-1;s<=1;s+=2)
                        using(Tilt(V(s*1.71f,5.82f,0),0,0,-s*19))
                            Box(Forest,0,0,0,3.73f,.28f,1.47f);
                    Box(Plaster,0,5.44f,0,4.48f,.47f,.37f);
                    Box(Plaster,0,5.84f,0,2.14f,.47f,.37f);
                    break;
                case 7:
                    Box(Slab,0,1,0,5.88f,2.36f,.57f,true);
                    Box(Navy,0,1.97f,0,6.24f,.44f,.62f);
                    for(int n=-3;n<=3;n++) Box(Iron,n*.83f,.91f,0,.19f,1.12f,.61f);
                    break;
                case 8:
                    for(int j=-5;j<=5;j++)
                    for(int k=0;k<2;k++)
                        Box((j+k)%2==0?Red:Paper,.56f*j,5.44f+k*.44f,0,.56f,.44f,.53f);
                    break;
                case 9:
                    for(int s=-1;s<=1;s+=2)
                    {
                        Drum(Oiled,3.19f*s,2.91f,0,.26f,6.16f);
                        Drum(Wheat,3.19f*s,5.69f,0,.31f,.47f);
                        Glow(s==1?Mint:Signal,3.19f*s,6.2f,0,.44f,.52f,.44f);
                        Box(Iron,3.19f*s,6.52f,0,.65f,.13f,.65f);
                    }
                    Cable(V(-3.19f,6,0),V(3.19f,6,0),.53f,.091f);
                    break;
            }
        }

        void PetrolBoard(int price)
        {
            Box(Tar,0,1.48f,0,.18f,3.15f,.24f,true);
            Box(Slab,0,.27f,0,.72f,.67f,.61f,true);
            Box(Zinc,0,4.55f,0,2.61f,.21f,.93f);
            if(price>0) PetrolFace(2,price);
        }

        void PetrolFace(int stage,int price)
        {
            var paint=stage==2?Red:stage==1?Safety:Rust;
            Box(paint,0,3.05f,0,2.39f,2.92f,.31f);
            for(int i=0;i<2;i++) using(Place(0,0,180*i))
            {
                if(stage==0) Boards(0,3.04f,-.2f,2.45f,2.65f);
                else
                {
                    Letter(stage==2?"FUEL":"WORKS",paint,stage==2?Paper:Coal,0,3.79f,-.162f,2.21f,.82f,true);
                    Letter(stage==2?price+" / L":"1 / 2",Coal,Straw,0,2.53f,-.164f,2.16f,.95f,true);
                }
            }
        }

        void Barrier()
        {
            Box(Slab,0,.21f,0,4.3f,.56f,.96f,true);
            Box(Plaster,0,.66f,0,4.16f,.91f,.52f,true);
            for(int i=-2;i<=2;i++)
                using(Tilt(V(.81f*i,.76f,0),0,0,-24))
                    Box(i==0?Red:Soot,0,0,0,.43f,.61f,.55f);
        }

        void Screen(bool timber,float height,int wear)
        {
            var post=timber?Oiled:Slab;
            Box(post,-2.28f,height*.52f,0,.27f,height*1.27f,.4f);
            if(timber)
            {
                for(int i=0;i<2;i++) Box(Pine,0,.4f+i*.76f,0,4.69f,.19f,.15f);
                for(int i=-4;i<=4;i++)
                {
                    if(i==wear-4) continue;
                    float h=height+.22f*Mathf.Sin(i*3.31f+wear);
                    using(Tilt(V(i*.481f,h*.5f,-.135f),0,0,i*.57f))
                        Box(i%3==2?Oiled:Pine,0,0,0,.43f,h,.14f);
                }
            }
            else
            {
                Box(Slab,0,height*.49f,0,4.68f,height,.23f);
                Box(Plaster,0,height-.069f,0,4.74f,.13f,.37f);
                for(int n=-1;n<=1;n++)
                    Box(n==0 && wear%3==0?Iron:Stain,n*1.37f,height*.57f,0,1.2f,height*.52f,.25f);
                if(wear>6)
                {
                    Beam(Oiled,V(-2.3f,height+.37f,0),V(2.31f,height+.21f,0),.055f);
                    Box(Rust,-.17f,.47f,-.14f,.62f,.22f,.034f);
                }
            }
            Solid(0,height*.5f,0,4.66f,height,.32f);
            if(wear<=2) using(Place(1,-.79f,wear*51)) Weedbed(1.18f,true);
        }

        void Crow()
        {
            Box(Coal,0,.24f,0,.23f,.21f,.41f);
            Box(Rubber,0,.38f,-.14f,.2f,.21f,.19f);
            Box(Soot,0,.35f,-.28f,.091f,.072f,.16f);
            using(Tilt(V(0,.23f,.27f),19,0,0)) Box(Coal,0,0,0,.14f,.09f,.25f);
            for(int j=-1;j<=1;j+=2) Box(Soot,j*.055f,.07f,0,.037f,.17f,.05f);
        }

        void Handcart()
        {
            Box(Pine,0,.8f,0,1.21f,.49f,1.88f,true);
            Box(Boot,0,1.09f,0,1.31f,.12f,1.95f);
            for(int s=-1;s<=1;s+=2)
            {
                Pipe(Tar,V(.5f*s,.43f,0),V(.84f*s,.43f,0),.44f,12);
                Pipe(Zinc,V(.78f*s,.43f,0),V(.86f*s,.43f,0),.29f);
                Beam(Oiled,V(.5f*s,.67f,-.6f),V(.5f*s,.34f,-2.14f),.093f);
                Box(Iron,.48f*s,.28f,-.7f,.09f,.61f,.093f);
            }
            Box(Dust,0,1.35f,.34f,.81f,.43f,.61f);
            Box(Wheat,0,1.42f,-.38f,.93f,.52f,.74f);
        }

        void Poplar(float h,bool bare,bool pale)
        {
            var bark=pale?Plaster:Boot;
            float radius=h*.024f;
            Drum(bark,0,h*.43f,0,radius,h*.9f,6,radius*.27f);
            Solid(0,h*.32f,0,radius*1.7f,h*.64f,radius*1.7f);
            for(int i=0;i<4;i++)
            using(Place(0,0,i*146))
            {
                float x=h*.13f, y=h*(.54f+i*.11f);
                Beam(bark,V(0,y-h*.22f,0),V(x,y,0),.11f);
                if(bare)
                {
                    Beam(bark,V(x,y,0),V(x*.93f,y+h*.105f,0),.065f);
                    continue;
                }
                var leaf=i==0?Ochre:i==2?Wheat:pale?Autumn:Rust;
                float w=h*(i==3?.096f:.152f);
                Drum(leaf,x,y,0,w*.29f,w,5,w);
                Drum(leaf,x,y+1.27f*w,0,w,1.54f*w,5,0);
            }
            if(pale) for(int i=0;i<4;i++)
                Drum(Iron,0,h*(i*.083f+.041f),0,radius*(1-i*.061f),.105f,6);
            Scuff(radius*4);
        }

        void Scuff(float size)
        {
            for(int i=0;i<4;i++)
            {
                using(Place(size*.34f*i,size*Mathf.Sin(i*8.1f)*.52f,29*i))
                    Box(i%3==0?Silt:Earth,0,.024f+.003f*i,0,size*(1-i*.13f),.024f,size*.41f);
            }
        }

        void Weedbed(float width,bool dry)
        {
            Scuff(width);
            for(int i=0;i<19;i++)
            {
                float x=Mathf.Sin(133*i+41.3f)*width;
                float z=Mathf.Cos(95.1f*i)*width*.68f;
                float h=.37f+Mathf.Abs(Mathf.Sin(i*115.5f+width))*(.13f+.23f*width);
                var a=At(V(x-.105f,0,z)); var b=At(V(x+.105f,0,z+.11f));
                var c=At(V(x+.13f,h,z+.19f*Mathf.Cos(i*4)));
                var uv=life.UV(i%3==1?Wheat:dry?Ochre:i%2==1?Sage:Pea);
                Tri(a,c,b,uv,false); Tri(a,b,c,uv,false);
            }
        }

        void Damp(float width,float top,float front,bool dark=false)
        {
            int n=Mathf.CeilToInt(width*.57f);
            for(int i=0;i<n;i++)
            {
                float x=width*((i+.5f)/n-.5f);
                float h=.37f+Mathf.Abs(Mathf.Sin(x*14+width+top))*.93f;
                Box(dark?Rust:Stain,x,top-.5f*h,front, .17f+h*.21f,h,.027f);
                Box(dark?Rust:Stain,x+.23f,top-.26f*h,front,.176f,.52f*h,.023f);
            }
        }
    }
}
