using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Courier.Enamel;

namespace Courier
{
    // The marks on the water continue at the same height when the road
    // passes beneath. The crews have never noticed the tide going out.
    internal sealed class NightFleet
    {
        readonly GameObject group;
        readonly (Transform hull,Transform gear,Transform spray)[] boats=
            new (Transform,Transform,Transform)[3];
        internal Vector2 lookout { get; }
        internal Vector3 subject { get; private set; }

        internal static NightFleet Build(OutpostLife shop,Transform world) => new(shop,world);

        NightFleet(OutpostLife shop,Transform world)
        {
            // South of Reed Port, before the first call and drift locations.
            lookout=Basin.Roads[31].At(20);
            group=new GameObject("The returning fleet");
            group.SetActive(false);
            group.transform.SetParent(world,false);
            var at=new Vector3(lookout.x,Landscape.Height(lookout.x,lookout.y),lookout.y);
            group.transform.SetLocalPositionAndRotation(at,Quaternion.Euler(0,180,0));
            for(int i=0;i<boats.Length;i++) boats[i]=Yard.FishingBoat(shop,group.transform,i);
        }

        internal void Show(float seconds)
        {
            if(seconds<0)
            {
                if(group.activeSelf) group.SetActive(false);
                subject=Vector3.zero;
                return;
            }
            // A closed tidal current. All wind, pitch and heave frequencies
            // are harmonics, so even the rigging meets itself at the seam.
            float t=seconds%72*(2*PI/72);
            for(int i=0;i<boats.Length;i++)
            {
                var (boat,gear,spray)=boats[i];
                float phase=i*2.14f;
                float swell=Sin(t*8+phase), gust=Cos(t*13+phase);
                float x=(i==0?0:i==1?-19.6f:19.4f)+7.4f*Sin(t+.13f*i)+.81f*Sin(t*2+phase);
                float z=(i==0?48:i==1?56:51)+5.4f*Cos(t+.73f*i)+1.18f*Cos(t*3+phase);
                float y=(i==0?12.8f:i==1?15.1f:11.24f)+.54f*swell+.22f*gust;
                float yaw=(i==0?6:i==1?-11:16)+9*Sin(t*2+phase);
                boat.SetLocalPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(
                    4.4f*Sin(11*t+phase),yaw,2.8f*Cos(8*t+phase)+1.4f*gust));
                gear.localRotation=i switch
                {
                    0=>Quaternion.Euler(6*gust,9*Sin(t*6),6*swell),
                    1=>Quaternion.Euler(0,7+9*Sin(t*5+phase)+3*gust,0),
                    _=>Quaternion.Euler(0,10*Sin(t*8+phase),7*Cos(t*8+phase))
                };
                spray.localScale=new Vector3(1+.12f*gust,1+.16f*swell,1+.12f*Sin(9*t+phase));
                spray.localRotation=Quaternion.Euler(0,4*Sin(t*7+phase),3*gust);
            }
            subject=boats[0].hull.TransformPoint(new Vector3(-.83f,2.02f,0));
            if(!group.activeSelf) group.SetActive(true);
        }
    }

    internal sealed partial class Yard
    {
        internal static (Transform,Transform,Transform) FishingBoat(OutpostLife shop,Transform parent,int id)
        {
            string name=id==0?"The treader":id==1?"Cold wind":"First light";
            float length=id==0?14:id==1?10.4f:9.7f;
            float beam=id==0?2.1f:id==1?1.55f:1.46f;
            var y=new Yard(shop,parent,name,Vector3.zero,Quaternion.identity);
            y.Planks(length,beam,id==0?Teal:id==1?Brick:Denim);
            Transform gear=id switch { 0=>y.Trawler(), 1=>y.Lugger(), _=>y.Launch() };
            var spray=y.Joint("Suspended wake",V(-.42f*length,-.93f,0),w=>w.SeaFoam(beam,id));
            y.Finish();
            void NoShadow(Transform t) => t.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            NoShadow(y.root);
            NoShadow(gear);
            NoShadow(spray);
            return (y.root,gear,spray);
        }

        // Seven stations along the keel. A flared sheer, submerged chine and
        // a lifting forefoot leave a recognisable hull even seen from below.
        void Planks(float length,float beam,Enamel paint)
        {
            (float x,float width,float rise)[] shape={
                (-.50f,.68f,.39f),(-.41f,.89f,.17f),(-.21f,1,.03f),
                (.15f,1,0),(.34f,.86f,.13f),(.46f,.48f,.47f),(.54f,.021f,.97f)
            };
            Vector3 P(int i,int side,float height,float flare)
            {
                var (x,w,r)=shape[i];
                float y=height*beam+r*(1-Min(0,height)*.6f);
                return V(x*length+height*r*1.28f,y,side*w*beam*flare);
            }
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Enamel ink,bool lit)
                => Quad(At(a),At(b),At(c),At(d),new Rect(life.UV(ink),Vector2.zero),lit);
            for(int i=0;i<shape.Length-1;i++)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    int a=s<0?i:i+1, b=s<0?i+1:i;
                    void Band(float low,float high,float below,float above,Enamel color,bool lit=false)
                        => Face(P(a,s,low,below),P(a,s,high,above),P(b,s,high,above),P(b,s,low,below),color,lit);
                    Band(-.94f,-.58f,0,.68f,Inlet);
                    Band(-.58f,-.52f,.68f,.76f,Wake,true);
                    Band(-.52f,-.22f,.76f,.91f,paint);
                    Band(-.22f,-.14f,.91f,.96f,Kelp,true);
                    Band(-.14f,.17f,.96f,1,paint);
                    Band(.17f,.226f,1,1.025f,Brass,true);
                    Beam(Deep,P(a,s,.23f,1.03f),P(b,s,.23f,1.03f),.112f);
                }
                Face(P(i,-1,.178f,1),P(i,1,.178f,1),P(i+1,1,.178f,1),P(i+1,-1,.178f,1),Pine,false);
                Beam(Coal,P(i,1,-.94f,0),P(i+1,1,-.94f,0),.19f,.22f);
            }
            for(int e=0;e<shape.Length;e+=shape.Length-1)
            {
                int s=e==0?1:-1;
                Tri(At(P(e,s,-.94f,0)),At(P(e,s,-.58f,.68f)),At(P(e,-s,-.58f,.68f)),life.UV(Inlet),false);
                Face(P(e,s,-.58f,.68f),P(e,s,-.22f,.91f),P(e,-s,-.22f,.91f),P(e,-s,-.58f,.68f),paint,false);
                Face(P(e,s,-.22f,.91f),P(e,s,.21f,1),P(e,-s,.21f,1),P(e,-s,-.22f,.91f),paint,false);
                Beam(Inlet,P(e,1,-.94f,0),P(e,1,.21f,0),.21f,.21f);
            }
            for(int s=-1;s<=1;s+=2)
                for(int i=0;i<3;i++)
                {
                    float x=(i-1)*length*.154f;
                    Beam(Pine,V(x,.47f,s*beam),V(x-.28f,-.39f,s*(beam+.1f)),.065f);
                    Drum(Soot,x-.28f,-.47f,s*(beam+.1f),.16f,.61f,8,.18f);
                    Drum(i==1?Honey:Mint,x-.28f,-.42f,s*(beam+.1f),.173f,.12f,8,.18f,true);
                }
        }

        void OilLamp(Vector3 p,float size=1,bool cool=false)
        {
            using(Place(p.x,p.z,0,p.y))
            {
                Drum(Tar,0,-.37f*size,0,.32f*size,.14f*size,8);
                Drum(cool?Cold:Candle,0,0,0,.265f*size,.67f*size,8,.224f*size,true);
                Drum(Copper,0,.42f*size,0,.37f*size,.21f*size,8,.15f*size);
                Glow(cool?Kelp:Amber,0,.307f*size,0,.52f*size,.086f*size,.51f*size);
                for(int s=-1;s<=1;s+=2)
                    Box(Deep,s*.24f*size,0,0,.046f*size,.77f*size,.049f*size);
            }
        }

        // Lanterns hung at equal lengths along a slack halyard.
        void Halyard(Vector3 a,Vector3 b,float sag,int count)
        {
            Cable(a,b,sag,.062f);
            for(int i=1;i<=count;i++)
            {
                float t=i/(float)(count+1);
                var p=Vector3.Lerp(a,b,t)-Vector3.up*(4*sag*t*(1-t));
                Beam(Tar,p,p-Vector3.up*.34f,.047f);
                OilLamp(p-Vector3.up*.48f,.54f,i%3==0);
            }
        }

        // The net boat carries the old post route number on both sides.
        Transform Trawler()
        {
            Box(Teal,-.83f,1.62f,0,4.36f,2.75f,3.23f);
            Box(Salt,-.83f,2.97f,0,4.6f,.2f,3.39f);
            Box(Deep,-.83f,3.23f,0,4.92f,.37f,3.76f);
            for(int s=-1;s<=1;s+=2)
            {
                using(Place(-.83f,s*1.64f,s<0?0:180))
                {
                    for(int j=-1;j<=1;j++) TideWindow(j*1.33f,2.12f,0,1.05f,1.18f,j==1?Straw:Honey);
                    Glow(Brass,0,3.18f,-.26f,4.97f,.076f,.11f);
                    Letter("R-9",Deep,Straw,0,.86f,-.04f,1.47f,.57f,true);
                }
                using(Place(-.83f+s*2.2f,0,-s*90))
                    TideWindow(0,2.12f,0,2.43f,1.2f,Candle);
                Beam(Tar,V(-5.96f,.67f,1.5f*s),V(-5.96f,1.48f,1.5f*s),.096f);
                Beam(Tar,V(-5.96f,1.46f,1.5f*s),V(-3,1.46f,1.5f*s),.093f);
                Beam(Oiled,V(2.93f,.36f,s*1.1f),V(4.24f,5.24f,-2.64f),.23f);
                Beam(Zinc,V(3.82f,.36f,s*1.15f),V(4.24f,5.24f,-2.64f),.127f);
            }

            Drum(Oxide,-4.17f,2.27f,0,.61f,3.93f,10,.54f);
            Drum(Plaster,-4.17f,3.56f,0,.58f,.32f);
            Drum(Tar,-4.17f,4.32f,0,.74f,.39f);
            Box(Pine,1.86f,4.18f,0,.26f,7.84f,.25f);
            Box(Oiled,1.86f,6.49f,0,3.41f,.21f,.25f);
            Beam(Tar,V(-6.28f,.49f,0),V(-6.28f,4.38f,0),.16f);
            Halyard(V(-6.28f,4.38f,0),V(1.86f,7.62f,0),.77f,6);
            Cable(V(1.86f,7.62f,0),V(7.37f,1.35f,0),.28f,.085f);
            Cable(V(1.86f,7.62f,0),V(4.24f,5.24f,-2.64f),.15f,.108f);
            OilLamp(V(1.86f,8.59f,0),1.31f);
            OilLamp(V(-6.28f,4.71f,0),.85f,true);
            Box(Brass,4.24f,5.24f,-2.64f,.44f,.63f,.47f);
            using(Place(2.22f,-1.15f,-24,.39f)) Traveller(2);
            using(Place(-5.28f,-.88f,-22,.56f)) Traveller(3);
            LightAt(2.4f,2.25f,-2.47f,9,8);
            return Joint("The seine",V(4.24f,5.1f,-2.64f),net=>net.Seine());
        }

        void Seine()
        {
            Beam(Iron,V(-2.24f,-1.42f,0),V(2.24f,-1.42f,0),.13f);
            for(int s=-1;s<=1;s+=2)
            {
                Beam(Sand,V(0,0,0),V(2.18f*s,-1.42f,0),.084f);
                OilLamp(V(2.18f*s,-1.81f,0),.86f);
            }
            // Offset knots form a tapering diamond mesh. A few cold fish
            // hang in it, with their tails still pointing up the estuary.
            Vector3 Knot(int i,int row)
            {
                float u=i/8f, t=row/9f;
                float f=1-.49f*t*t;
                return V((u-.5f)*3.79f*f-.62f*t*t,
                    -1.48f-5.21f*t-.44f*t*(1-4*(u-.5f)*(u-.5f)),
                    -.35f*Sin(PI*u)*Sin(PI*t));
            }
            void Thread(Enamel color,Vector3 a,Vector3 b,float width)
            {
                using(new Frame(this,(a+b)*.5f,Quaternion.LookRotation(b-a,Vector3.forward)))
                    Glow(color,0,0,0,width,width,(b-a).magnitude);
            }
            for(int j=0;j<9;j++)
                for(int i=0;i<8;i++)
                {
                    var a=Knot(i,j);
                    var b=Knot(i+1,j+1);
                    if((i+j)%2==0) Thread(Mint,a,b,.061f);
                    else Thread(Wake,Knot(i+1,j),Knot(i,j+1),.066f);
                    if(j==0 && i%2==0) Glow(Straw,a.x,a.y,a.z,.15f,.28f,.15f);
                    if(j==8) Thread(Cold,Knot(i,j+1),b,.087f);
                    if(i==0 || i==7) Thread(Brass,Knot(i==0?0:8,j),Knot(i==0?0:8,j+1),.08f);
                }
            for(int i=0;i<4;i++)
                using(Tilt(Knot(3+i%3,5+i),0,0,18-i*9))
                {
                    Glow(i==1?Straw:Cold,0,0,-.14f,.49f,.18f,.13f);
                    for(int s=-1;s<=1;s+=2)
                        using(Tilt(V(-.31f,s*.071f,-.14f),0,0,-s*38))
                            Glow(Mint,0,0,0,.23f,.095f,.1f);
                }
        }

        Transform Lugger()
        {
            Beam(Pine,V(.58f,.28f,0),V(.58f,9.5f,0),.18f);
            Beam(Oiled,V(3.4f,.46f,0),V(6.54f,1.45f,0),.17f);
            Cable(V(-5.11f,.7f,.42f),V(.58f,9.17f,0),.17f,.078f);
            Cable(V(.58f,9.17f,0),V(6.45f,1.42f,0),.14f,.074f);
            OilLamp(V(.58f,9.91f,0),1.06f,true);
            OilLamp(V(6.53f,1.02f,0));
            for(int s=-1;s<=1;s+=2)
            {
                Box(Oiled,-3.32f,.66f,s*.78f,1.77f,.64f,.86f);
                Box(Pine,-3.32f,1.02f,s*.78f,1.89f,.16f,.91f);
            }
            using(Place(-2.94f,-.81f,-21,1.09f)) Traveller(3);
            Beam(Tar,V(-4.69f,.67f,-.83f),V(-4.69f,3.19f,-.83f),.097f);
            OilLamp(V(-4.69f,3.55f,-.83f),1.14f);
            Halyard(V(-4.69f,2.26f,-.83f),V(.58f,2.33f,-1.58f),1.13f,4);
            LightAt(-2.29f,2.38f,-1.81f,7,9);
            return Joint("The patched lugsail",V(.58f,0,0),rig=>
            {
                rig.Beam(Pine,V(-5.18f,1.57f,0),V(.16f,1.31f,0),.12f);
                rig.Canvas(-1);
                rig.Canvas(1);
                for(int j=0;j<5;j++)
                    using(rig.Tilt(V(-.24f-j*.48f,9.13f-.19f*Sin(j*1.69f),0),0,j%2==0?19:-14,0))
                        rig.Glow(j<3?Brick:Brass,0,0,0,.55f,.5f-.063f*j,.066f);
            });
        }

        void Canvas(int side)
        {
            // A curved belly of stitched panels with holes along the leech.
            Vector3 Cloth(int col,int row)
            {
                float u=col*.25f, t=row/7f;
                float width=(side<0?5.06f:5.47f)*(1-.98f*t);
                float y=(side<0?1.46f:1.23f)+t*(side<0?7.17f:6.17f);
                return At(V(side*(.14f+width*u),y+.21f*u*(1-t),
                    -.68f*Sin(u*PI)*Sin((.16f+.74f*t)*PI)));
            }
            for(int j=0;j<7;j++)
                for(int i=0;i<4;i++)
                {
                    if(i==3 && (side<0 && j==3 || side>0 && j==1)) continue;
                    var a=Cloth(i,j); var b=Cloth(i,j+1);
                    var c=Cloth(i+1,j+1); var d=Cloth(i+1,j);
                    var tone=side>0?i%2==0?Salt:Sage:i%2==0?Brick:Copper;
                    if(j==0 || j==5) tone=side>0?Kelp:Brass;
                    if(i==1 && j==2 || i==2 && j==4) tone=side>0?Slate:Rust;
                    var tex=new Rect(life.UV(tone),Vector2.zero);
                    Quad(a,b,c,d,tex,true);
                    Quad(d,c,b,a,tex,true);
                }
        }

        Transform Launch()
        {
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=-1;j<=1;j++)
                    Box(Pine,j*2.42f-.49f,1.32f,1.19f*s,.13f,2.31f,.14f);
                using(Tilt(V(-.47f,2.65f,.73f*s),s*17,0,0))
                {
                    Box(Teal,0,0,0,6.36f,.23f,1.73f);
                    Glow(Brass,0,0,s*.85f,6.48f,.18f,.13f);
                }
                Halyard(V(-3.28f,2.54f,1.35f*s),V(2.35f,2.54f,1.35f*s),.2f,5);
            }
            Box(Oiled,-.61f,.64f,.94f,4.82f,.36f,.62f);
            for(int i=-1;i<=1;i++)
                using(Place(1.26f*i-.51f,.42f,-14*i,.71f))
                {
                    Traveller(3);
                    if(i!=0) Drum(i<0?Oxide:Wheat,-.19f,1.63f,-.1f,.26f,.23f,7,.19f);
                }
            using(Place(-3.61f,-.12f,-29,.43f)) Traveller(1);
            Beam(Oiled,V(3.64f,.62f,0),V(3.59f,4.12f,0),.16f);
            Beam(Oiled,V(2.96f,3.86f,0),V(4.71f,3.86f,0),.14f);
            OilLamp(V(4.62f,3.22f,0),1.49f);
            Cable(V(-4.76f,.69f,-.21f),V(-3.52f,2.49f,-1.41f),.3f);
            Cable(V(2.52f,2.44f,0),V(3.59f,4.12f,0),.33f);
            LightAt(.18f,1.39f,-1.08f,6,6);
            return Joint("Sculling oars",V(-2.37f,.52f,0),oars=>
            {
                for(int s=-1;s<=1;s+=2)
                {
                    oars.Beam(Pine,V(-.52f,.59f,.46f*s),V(1.84f,-.93f,3.22f*s),.116f);
                    oars.Beam(Salt,V(1.84f,-.93f,3.22f*s),V(2.62f,-1.41f,4.12f*s),.37f,.124f);
                }
            });
        }

        // Long breaks in the wake, then droplets hanging beneath it.
        void SeaFoam(float beam,int seed)
        {
            for(int s=-1;s<=1;s+=2)
                for(int i=0;i<7;i++)
                {
                    float x=-i*.84f, y=-.084f*i-.025f*i*i;
                    float z=s*(beam*.71f+.021f*i*i+.11f*Sin(i*1.9f));
                    using(Tilt(V(x,y,z),0,8*s,6+3*i))
                    {
                        Glow(i<2?Halo:Wake,0,0,0,1.14f-.084f*i,.092f,.19f);
                        Glow(i<2?Mint:Kelp,.28f,-.18f,-.42f*s,.78f-.054f*i,.069f,.124f);
                    }
                }
            for(int i=0;i<28;i++)
            {
                float u=.5f+.5f*Sin(i*7.58f+seed*1.61f+Sin(i*.96f)*4.53f);
                float d=.68f+4.58f*u*u;
                float z=Cos(i*14.87f+seed)*beam;
                float x=1.18f*Sin(i*4.18f+seed)+2.06f-i*.2f-d*.34f;
                using(Tilt(V(x,-d,z),0,0,-7-u*15))
                    Glow(i%4==0?Halo:Wake,0,0,0,.084f,.45f-.23f*u,.091f);
            }
        }
    }
}
