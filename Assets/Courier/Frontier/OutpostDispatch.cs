using UnityEngine;
using static Courier.Enamel;

namespace Courier
{
    internal sealed partial class Yard
    {
        // The people out on the line tell their stories at the window. Several
        // objects there, and across the yards, keep the consequences of a delivery.
        void Counter(int id)
        {
            Mug(.99f,Amber);
            if(id==1)
            {
                Mug(.51f,Teal);
                Mug(.75f,OldPink);
                Box(Pine,-1.96f,1.1f,.18f,.94f,.18f,.69f,true);
                Box(Pine,-1.96f,1.74f,.18f,.94f,.18f,.69f);
                for(int i=-1;i<=1;i+=2) Box(Boot,-1.96f+i*.42f,.81f,.19f,.09f,1.72f,.41f);
                using(Place(-1.96f,.18f,0,1.84f)) Receiver();
                Reveal("Fourth cup",d=>d.chapter<15 || d.quiet,m=>m.Mug(-1.96f,Paper,.18f),true);
            }
            if(id==2)
            {
                using(Place(-1.94f,.12f,8,1.23f))
                {
                    Box(Pine,0,-.61f,0,1.3f,1.31f,.85f,true);
                    Receiver();
                }
                Reveal("Matched clocks",d=>d.chapter>=10,m=>
                {
                    for(int i=-1;i<=1;i+=2)
                        using(m.Place(-.73f+i*.48f,.58f,0,2.61f)) m.ClockFace(.42f,i==1);
                });
            }
            if(id==3 || id==5)
            {
                Box(Pine,-1.99f,.54f,-.57f,.96f,1.14f,.74f,true);
                Box(Wheat,-1.99f,1.118f,-.57f,1.12f,.12f,.78f);
                for(int i=0;i<3;i++)
                {
                    float x=-2.34f+.33f*i;
                    Drum(id==3?Zinc:i==1?Mint:Ice,x,1.4f,-.58f,.127f,.43f,8,.11f);
                    Drum(Oiled,x,1.66f,-.58f,.075f,.12f,8);
                    Box(Paper,x,1.46f,-.68f,.19f,.08f,.055f);
                }
            }
            if(id==4)
            {
                Box(Teal,-1.89f,.71f,-.56f,.71f,1.48f,.79f,true);
                Box(Zinc,-1.89f,1.58f,-.56f,.87f,.48f,.88f);
                Box(Tar,-1.89f,1.6f,-1,.61f,.096f,.047f);
                Reveal("Dead letters",d=>d.chapter>=11,m=>
                {
                    m.Glow(Mint,0,3.04f,-1.42f,3.19f,.19f,.15f);
                    m.Glow(Mint,-1.89f,1.94f,-.54f,.26f,.3f,.26f);
                    m.life.Lamp(m.root,V(0,2.62f,-1),8,7,new Color(.13f,1,.48f));
                    for(int i=0;i<6;i++)
                        using(m.Tilt(V(-1.89f,1.49f-i*.24f,-1.18f),i%2==0?48:-48,0,0))
                            m.Box(Paper,0,0,0,.48f,.38f,.033f);
                });
            }
            if(id==6)
            {
                using(Place(-1.86f,.74f,0,2)) Aid(.93f);
                Box(Pine,-1.87f,1.19f,.61f,1.49f,.12f,.52f);
                Reveal("Get well soon",d=>d.chapter>=4,m=>
                {
                    for(int i=-1;i<=1;i++)
                    {
                        m.Drum(Mint,i*.48f-1.87f,1.41f,.61f,.14f,.32f,7);
                        m.Box(Leaf,i*.48f-1.87f,1.76f,.61f,.05f,.46f,.05f);
                        m.Drum(i==0?Flame:Honey,i*.48f-1.87f,1.94f,.61f,.128f,.18f,6,.18f);
                    }
                });
            }
            if(id==7 || id==9) using(Place(-1.95f,.59f,0,2.13f)) ClockFace(.58f);
            if(id==8)
            {
                using(Place(-1.37f,.6f,0,2.08f)) ClockFace(.56f,false);
                using(Place(-1.98f,-.47f,-7,1.22f))
                {
                    Box(Pine,0,-.63f,0,.91f,1.27f,.71f,true);
                    Box(Oiled,0,.11f,0,.95f,.23f,.72f);
                    Drum(Tar,0,.23f,0,.298f,.071f,12);
                    Pipe(Copper,V(.4f,.21f,.21f),V(.29f,.61f,.28f),.07f);
                    using(Tilt(V(.09f,.76f,.14f),-21,0,56)) Drum(Amber,0,0,0,.08f,.63f,10,.41f);
                }
            }
            if(id==9)
            {
                Box(Blue,-1.93f,.84f,-.42f,.81f,1.73f,.76f,true);
                Box(Tar,-1.93f,1.54f,-.83f,.6f,.08f,.065f);
                Box(Paper,-1.93f,1.42f,-.88f,.28f,.27f,.038f);
                Sign("FERRY",-1.93f,1.11f,-.81f,.69f,.22f,Navy,Paper,false);
                for(int i=0;i<4;i++) Box(Straw,.44f+i*.11f,1.192f,-.72f,.086f,.032f,.22f);
            }
        }

        void Mug(float x,Enamel paint,float z=-.6f)
        {
            Drum(paint,x,1.28f,z,.105f,.22f,8);
            Drum(Boot,x,1.394f,z,.091f,.01f,8);
            Box(paint,x,1.28f,z-.1f,.073f,.1f,.13f);
        }

        void Receiver()
        {
            Box(Boot,0,.28f,0,.82f,.51f,.34f);
            Box(Tar,-.19f,.27f,-.18f,.34f,.42f,.023f);
            Glow(Straw,.18f,.37f,-.18f,.29f,.11f,.035f);
            for(int i=0;i<2;i++) Pipe(Iron,V(.08f+i*.18f,.16f,-.19f),V(.08f+i*.18f,.16f,-.27f),.07f);
            Beam(Zinc,V(-.29f,.54f,0),V(-.5f,1.09f,0),.032f);
        }

        void ClockFace(float radius,bool hands=true)
        {
            Pipe(Tar,V(0,0,.16f),V(0,0,-.03f),radius,16);
            Pipe(Paper,V(0,0,-.04f),V(0,0,-.073f),radius*.86f,16);
            for(int i=0;i<12;i++)
                using(Tilt(Vector3.zero,0,0,30*i)) Box(Iron,0,radius*.73f,-.086f,.037f,.064f,.021f);
            if(!hands) return;
            using(Tilt(Vector3.zero,0,0,21.5f)) Box(Tar,0,radius*.25f,-.11f,.066f,radius*.55f,.022f);
            using(Tilt(Vector3.zero,0,0,-102)) Box(Claret,0,radius*.35f,-.126f,.046f,radius*.82f,.022f);
        }
    }
}
