using UnityEngine;
using static Courier.Enamel;

namespace Courier
{
    internal sealed partial class Yard
    {
        // Each encounter is one static prop. Switching the root toggles the
        // character, signal, equipment and rear collision volumes together.
        internal static GameObject Call(OutpostLife shop,Transform root,int kind,Vector3 pos,Quaternion facing)
        {
            var label=kind switch { 0=>"DIESEL", 1=>"TOOLS", 2=>"RADIO", _=>"POST" };
            var scene=new Yard(shop,root,"Call "+label,pos,facing);
            using(scene.Place(2.1f,-.73f)) scene.RoadSignal(label,kind%2==0);
            using(scene.Place(-1.08f,-.37f,kind==3?-21:-12)) scene.Traveller(kind);
            switch(kind)
            {
                case 0: scene.Breakdown(); break;
                case 1: scene.ToolBench(); break;
                case 2: scene.ListeningPost(); break;
                case 3: scene.SaddleBags(); break;
            }
            scene.Finish();
            return scene.root.gameObject;
        }

        void RoadSignal(string label,bool orange)
        {
            Box(Iron,0,1.86f,0,.11f,4.11f,.12f);
            Drum(Tar,0,.22f,0,.33f,.52f,8,.24f);
            for(int j=0;j<2;j++) Box(Paper,0,.69f+j*.36f,0,.135f,.17f,.14f);
            Box(Iron,0,2.36f,0,2.08f,.12f,.12f);
            Box(Iron,0,2.36f,-.43f,.13f,.14f,.91f);
            for(int s=-1;s<=1;s+=2)
                using(Place(-s,-.11f,s*67)) Sign(label,0,2.37f,0,1.55f,.57f,Coal,Straw);
            Sign(label,0,2.37f,-.9f,1.35f,.57f,Coal,Paper);
            using(Tilt(V(-.51f,3.33f,0),6,-18,4))
            {
                Box(orange?Enamel.Flare:Paper,0,0,0,1.08f,.81f,.057f);
                Box(orange?Paper:Red,-.26f,0,0,.18f,.82f,.065f);
                using(Tilt(V(-.48f,0,0),0,35,9))
                {
                    Box(orange?Oxide:Plaster,-.38f,0,0,.81f,.79f,.057f);
                    Glow(Straw,-.66f,0,0,.16f,.8f,.066f);
                }
            }
            Drum(Rubber,0,3.86f,0,.23f,.19f,8);
            Drum(Flame,0,4.13f,0,.185f,.36f,8,.14f,true);
            Glow(Candle,0,4.36f,0,.13f,.11f,.14f);
        }

        void Traveller(int job)
        {
            bool sitting=job==3;
            var coat=job switch { 0=>Amber, 1=>Denim, 2=>Sage, _=>Teal };
            var face=job==1?Copper:job==2?Skin:Peach;
            var hat=job==0?Tar:job==2?Pea:coat;
            if(sitting)
            {
                Box(Pine,0,.27f,.18f,.74f,.55f,.74f);
                Box(Sand,0,.53f,.18f,.8f,.09f,.76f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                var knee=V(s*.17f,.53f,sitting?-.36f:-.08f);
                var foot=V(s*.2f,.17f,sitting?-.42f:s*.13f);
                Beam(Navy,V(s*.12f,sitting?.63f:.84f,0),knee,.19f,.2f);
                Beam(Tar,knee,foot,.17f,.19f);
                Box(Boot,foot.x,.12f,foot.z-.04f,.19f,.22f,.32f);
                Box(Coal,foot.x,.032f,foot.z-.055f,.2f,.068f,.34f);
            }

            using(Tilt(V(0,sitting?.6f:.77f,0),sitting?-18:0,0,sitting?9:0))
            {
                Box(coat,0,.35f,0,.53f,.73f,.39f);
                Box(Boot,0,.15f,0,.56f,.09f,.43f);
                Box(Zinc,0,.15f,-.226f,.111f,.066f,.032f);
                Box(job==0?Navy:Claret,0,.69f,-.03f,.41f,.16f,.39f);
                if(sitting) Beam(Oiled,V(.24f,.71f,-.19f),V(-.25f,.07f,-.24f),.11f);
                else for(int s=-1;s<=1;s+=2)
                    Box(job==2?Pea:Paper,s*.17f,.45f,-.204f,.072f,.39f,.024f);
                Box(Oiled,0,.9f,-.016f,.33f,.37f,.31f);
                Box(face,0,.884f,-.082f,.31f,.32f,.28f);
                Box(face,0,.857f,-.24f,.065f,.073f,.066f);
                Box(Brick,0,.788f,-.225f,.1f,.019f,.02f);
                Drum(hat,0,1.067f,-.05f,.25f,.18f,8,.16f);
                Box(hat,0,1.014f,-.174f,.39f,.044f,.34f);
                for(int s=-1;s<=1;s+=2)
                {
                    if(job==2) Box(Tar,s*.181f,.92f,-.047f,.122f,.21f,.21f);
                    Box(Coal,s*.073f,.914f,-.229f,sitting?.064f:.039f,sitting?.018f:.046f,.027f);
                    var elbow=V(s*.363f,.343f,-.047f);
                    var hand=V(s*.33f,.037f,-.135f);
                    if(s==1)
                    {
                        elbow=job==0?V(.51f,.87f,0):V(.39f,.41f,-.23f);
                        hand=job switch
                        {
                            0=>V(.57f,1.19f,-.14f), 1=>V(.12f,.42f,-.35f),
                            2=>V(.235f,.918f,-.079f), _=>V(.13f,.94f,-.34f)
                        };
                    }
                    else if(sitting) hand=V(-.19f,.23f,-.32f);
                    Beam(coat,V(s*.23f,.592f,0),elbow,.185f,.2f);
                    Beam(coat,elbow,hand,.161f,.16f);
                    Box(job==1?Boot:face,hand.x,hand.y,hand.z,.14f,.14f,.16f);
                }
                if(job==0)
                {
                    Box(Boot,.57f,1.29f,-.14f,.084f,.5f,.081f);
                    Glow(Signal,.57f,1.61f,-.14f,.12f,.24f,.13f);
                    Drum(Honey,.57f,1.81f,-.14f,.11f,.37f,5,0,true);
                    Box(Red,-.41f,-.37f,-.12f,.45f,.62f,.28f);
                    Box(Tar,-.38f,-.043f,-.12f,.31f,.124f,.14f);
                    Box(Zinc,-.58f,-.044f,-.12f,.12f,.12f,.2f);
                    for(int s=-1;s<=1;s+=2)
                        Beam(Brick,V(-.58f,-.37f+s*.22f,-.27f),V(-.24f,-.37f-s*.22f,-.27f),.049f);
                }
                else if(job==1) using(Place(.14f,-.41f,0,.37f)) Spanner();
                else if(job==2)
                {
                    Box(Forest,0,.42f,.29f,.51f,.72f,.29f);
                    Beam(Tar,V(.13f,.54f,.36f),V(.26f,1.78f,.53f),.037f);
                }
                else using(Place(-.17f,-.42f,0,.22f)) Letters();
            }
        }

        void Breakdown()
        {
            using(Tilt(V(0,-.086f,1.8f),0,0,-3))
            {
                Axles(1.83f,.51f,.85f);
                Box(Coal,0,.67f,0,5.68f,.41f,1.83f);
                Box(Forest,-1.31f,1.58f,0,1.56f,1.83f,1.94f);
                Box(Glass,-2.106f,2,0,.08f,.73f,1.64f);
                Box(Pine,-1.31f,2.54f,0,1.82f,.16f,2.08f);
                Box(Pea,-2.51f,1.02f,0,.93f,.71f,1.81f);
                Box(Tar,-2.54f,1.41f,0,.76f,.24f,1.42f);
                for(int i=-2;i<=2;i++) Box(Iron,-2.67f,1.58f,i*.23f,.37f,.14f,.16f);
                using(Tilt(V(-2.5f,1.94f,0),0,0,-55)) Box(Pea,0,0,0,1.21f,.12f,1.86f);
                Box(Soot,-3.03f,.67f,0,.21f,.28f,2.02f);
                Box(Boot,1.22f,1.07f,0,3.25f,.23f,2);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(Glass,-1.31f,2,s*.99f,1.16f,.78f,.09f);
                    Box(Zinc,-1.01f,1.43f,s*1.004f,.22f,.068f,.086f);
                    for(int j=0;j<3;j++)
                    {
                        Box(j==1?Brick:Pine,1.22f,1.31f+j*.24f,s*.96f,3.31f,.21f,.12f);
                        Box(Iron,-.26f+j*1.48f,1.49f,s*1.03f,.14f,.98f,.07f);
                    }
                    Pipe(s==1?Paper:Coal,V(-2.95f,1.1f,s*.69f),V(-3.09f,1.1f,s*.69f),.174f);
                }
                Box(Oiled,.4f,1.71f,0,1.26f,1.16f,1.31f);
                Box(Sand,1.88f,1.67f,.04f,1.49f,1.07f,1.63f);
                Box(Plaster,1.88f,2.24f,.04f,1.22f,.18f,1.29f);
            }
            Solid(0,.81f,1.8f,5.81f,1.75f,1.53f);
            Solid(-1.31f,2.09f,1.8f,1.56f,1.03f,1.51f);
            using(Place(-2.49f,-.54f,21))
            {
                Box(Red,0,.27f,0,.79f,.55f,.43f);
                Box(Boot,0,.61f,0,.24f,.1f,.15f);
            }
        }

        void Spanner()
        {
            Box(Zinc,0,.11f,0,.072f,.57f,.097f);
            for(int s=-1;s<=1;s+=2)
                Beam(Zinc,V(0,.35f,0),V(.12f*s,.49f,0),.077f);
        }

        void ToolBench()
        {
            using(Place(-2.27f,1.49f,11)) Handcart();
            using(Place(.91f,1.46f,-12))
            {
                Box(Pine,0,.92f,0,2.83f,.16f,.94f);
                Box(Teal,0,1.55f,.48f,2.77f,1.4f,.17f);
                for(int s=-1;s<=1;s+=2) Box(Tar,s*1.24f,.46f,0,.14f,.96f,.82f);
                for(int n=-2;n<=2;n++) using(Place(n*.43f,.32f,0,1.37f)) Spanner();
                Box(Red,-.72f,1.19f,0,1.09f,.41f,.49f);
                for(int j=-1;j<=1;j++) Box(Iron,-.72f,1.19f+j*.12f,-.26f,.88f,.037f,.06f);
                Box(Zinc,.82f,1.19f,0,.52f,.46f,.41f);
                Glow(Honey,0,2.24f,.29f,1.24f,.095f,.09f);
            }
            Solid(1,.61f,1.72f,2.78f,1.24f,.82f);
            using(Place(2.86f,.77f)) Tires(4);
        }

        void ListeningPost()
        {
            using(Place(-2.21f,1.31f))
            {
                Box(Tar,0,.061f,0,2.52f,.12f,2.98f);
                for(int s=-1;s<=1;s+=2)
                {
                    using(Tilt(V(.63f*s,.96f,0),0,0,-55*s))
                        Box(s==1?Pea:Sage,0,0,0,2.21f,.12f,3.02f);
                    Beam(Oiled,V(1.24f*s,0,-1.47f),V(0,1.88f,-1.47f),.081f);
                }
                Box(Sand,0,.25f,.26f,.81f,.29f,2.19f);
                Glow(Candle,-.41f,.43f,-1.16f,.23f,.51f,.21f);
            }
            Solid(-2.21f,.48f,1.62f,1.52f,1.03f,2.33f);
            Box(Iron,2.43f,2.62f,2.21f,.14f,5.36f,.14f);
            for(int i=0;i<4;i++)
            {
                Box(i%2==0?Paper:Red,2.43f,3.38f+i*.49f,2.21f,2.1f-.39f*i,.091f,.1f);
                Box(Tar,2.43f,3.38f+i*.49f,2.21f,.12f,.11f,1.11f);
            }
            Glow(Signal,2.43f,5.37f,2.21f,.17f,.29f,.16f);
            Cable(V(2.43f,3.4f,2.21f),V(-2.21f,1.91f,1.29f),.94f);
            Box(Pine,.76f,1.14f,1.31f,2.41f,.14f,1.23f);
            for(int s=-1;s<=1;s+=2) Box(Iron,.76f+s, .57f,1.31f,.16f,1.21f,1.16f);
            Solid(.76f,.6f,1.5f,2.27f,1.22f,.85f);
            using(Place(.29f,1.31f,0,1.2f)) Receiver();
            using(Place(1.27f,1.61f,-13,1.2f)) Receiver();
            Box(Paper,1.23f,1.22f,.98f,.74f,.031f,.41f);
            Box(Red,1.27f,1.25f,1.02f,.046f,.031f,.28f);
        }

        void Letters()
        {
            for(int i=0;i<5;i++)
                using(Place(0,0,i%2==0?9:-4))
                    Box(i==3?Sand:Paper,0,i*.042f,0,.44f,.039f,.31f);
            Box(Claret,0,.082f,0,.063f,.23f,.37f);
            Box(Red,.141f,.192f,.077f,.091f,.021f,.091f);
        }

        void SaddleBags()
        {
            using(Place(1.33f,1.48f,-15))
            {
                Bicycle();
                Box(Iron,.62f,.81f,0,.67f,.11f,.56f);
                Box(Teal,.62f,1.11f,0,.62f,.57f,.7f);
                Letter("POST",Teal,Paper,.62f,1.14f,-.36f,.52f,.24f);
                using(Place(.63f,0,0,1.43f)) Letters();
                Box(Pine,-.68f,.98f,0,.45f,.28f,.59f);
                using(Place(-.68f,0,0,1.16f)) Letters();
            }
            using(Place(-2.45f,.33f,12))
            {
                Box(Boot,0,.26f,0,1.16f,.58f,.93f);
                Box(Oiled,0,.79f,.42f,1.23f,.54f,.11f);
                for(int i=-1;i<=1;i+=2)
                    using(Place(.27f*i,0,0,.57f)) Letters();
            }
            for(int i=0;i<5;i++)
                using(Place(-2.42f+.71f*Mathf.Sin(i*5),-.52f-.21f*i,i*54))
                {
                    Box(Paper,0,.041f,0,.42f,.038f,.26f);
                    Box(Red,.14f,.066f,.054f,.06f,.02f,.06f);
                }
            Box(Plaster,2.66f,.9f,2.17f,.69f,1.98f,.68f);
            Box(Red,2.66f,1.76f,2.17f,.74f,.21f,.72f);
            Sign("07",2.66f,1.23f,1.81f,.52f,.46f,Teal,Paper,false);
        }
    }
}
