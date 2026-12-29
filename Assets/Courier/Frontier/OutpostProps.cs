using UnityEngine;
using static Courier.Enamel;

namespace Courier
{
    internal sealed partial class Yard
    {
        void Person(int id,Enamel coat,bool clerk)
        {
            var face=id%4==2?Copper:id%4==1?Skin:Peach;
            var scarf=id%3==1?Denim:id%3==0?Claret:Wheat;
            bool glasses=id==0 || id==6 || id==8;
            bool mask=id==3 || id==5 || id==12;
            Solid(0,.89f,0,.54f,1.78f,.44f);
            for(int s=-1;s<=1;s+=2)
            {
                float step=s==1?.08f:-.04f;
                Beam(Tar,V(.105f*s,.8f,0),V(.146f*s,.17f,step),.17f,.18f);
                Box(Boot,.146f*s,.12f,step-.035f,.18f,.22f,.31f);
                Box(Rubber,.146f*s,.035f,step-.04f,.2f,.07f,.33f);
                var elbow=V(.347f*s,1.116f,.014f);
                Beam(coat,V(.224f*s,1.39f,0),elbow,.186f,.18f);
                var hand=clerk?V(.17f*s,1.23f,-.345f):V(.259f*s,.82f,-.15f);
                Beam(coat,elbow,hand,.144f,.162f);
                Box(clerk?face:Oiled,hand.x,hand.y,hand.z,.13f,.119f,.164f);
                Box(Boot,.21f*s,.99f,-.14f,.14f,.14f,.085f);
            }
            Box(coat,0,1.12f,0,.48f,.63f,.337f);
            Box(coat,0,.78f,0,.54f,.26f,.38f);
            Box(Tar,0,.942f,0,.54f,.084f,.39f);
            Box(Zinc,0,.942f,-.198f,.106f,.065f,.027f);
            Box(scarf,0,1.453f,0,.39f,.149f,.376f);
            Box(scarf,.102f,1.31f,-.174f,.122f,.25f,.062f);
            Box(Paper,-.122f,1.292f,-.172f,.123f,.069f,.024f);
            if(id==6) Box(Mint,0,1.11f,-.175f,.04f,.32f,.018f);
            var head=Joint("Keeper",V(0,1.646f,0),h=>
            {
                var hat=id==0?Teal:id==3?Safety:id==6?Mist:coat;
                var hair=id%3==0?Oiled:Coal;
                h.Box(hair,0,.053f,.04f,.333f,.345f,.26f);
                h.Box(face,0,0,-.05f,.298f,.31f,.281f);
                h.Box(hair,-.031f,.114f,-.18f,.234f,.067f,.041f);
                h.Box(face,0,-.04f,-.205f,.052f,.083f,.07f);
                h.Box(Brick,0,-.103f,-.193f,.085f,.018f,.014f);
                for(int s=-1;s<=1;s+=2)
                {
                    h.Box(hair,s*.145f,.028f,-.117f,.045f,.17f,.123f);
                    if(id==0 || id==1 || id==9) h.Box(hair,s*.16f,-.077f,.005f,.065f,.313f,.18f);
                    if(glasses)
                    {
                        h.Box(Coal,s*.075f,.018f,-.21f,.127f,.091f,.048f);
                        h.Box(Ice,s*.075f,.018f,-.234f,.099f,.065f,.012f);
                    }
                    h.Box(Coal,s*.07f,.018f,-.244f,.034f,.036f,.022f);
                    h.Box(hair,s*.071f,.08f,-.196f,.093f,.023f,.023f);
                }
                if(mask)
                {
                    h.Box(Forest,0,-.092f,-.208f,.238f,.145f,.114f);
                    h.Pipe(Rubber,V(.04f,-.086f,-.248f),V(.124f,-.129f,-.294f),.062f);
                }
                h.Drum(hat,0,.18f,0,.233f,.144f,8,.16f);
                h.Box(hat,0,.128f,-.139f,.387f,.044f,.313f);
                h.Box(Straw,0,.179f,-.204f,.096f,.07f,.02f);
                if(id==0) h.Beam(Wheat,V(-.18f,.08f,0),V(-.25f,.28f,.053f),.024f);
            });
            life.Watch(head);
        }

        void House(float width,float depth,int floors,Enamel paint,bool sloped,bool utilities=true)
        {
            float height=3.04f*floors+.42f;
            float front=-depth*.5f;
            Box(Slab,0,.17f,0,width+.37f,.62f,depth+.37f,true);
            Box(Plaster,0,height*.5f,0,width,height,depth,true);
            Box(paint,0,.93f,0,width+.11f,1,depth+.1f);
            Damp(width,height,front-.007f);
            using(Place(0,0,180)) Damp(width,height,front-.007f);
            Box(Tar,width*.46f,height*.51f,front-.18f,.163f,height,.16f);
            Box(Slab,-width*.47f,1.59f,front-.18f,.51f,.72f,.37f);
            Box(Iron,-width*.47f,2.68f,front-.094f,.084f,1.84f,.09f);
            Box(Safety,-width*.47f,1.59f,front-.381f,.18f,.16f,.046f);
            for(int f=0;f<floors;f++)
            {
                float y=f*3.04f+2;
                int count=Mathf.FloorToInt(width/2.78f);
                for(int j=0;j<count;j++)
                {
                    float x=width*((j+.5f)/count-.5f);
                    if(f==0 && j==1)
                    {
                        Door(x,front-.08f,paint);
                        using(Tilt(V(x,2.85f,front-.61f),-9,0,0))
                            Box(paint,0,0,0,2.33f,.15f,1.44f);
                        Glow(Honey,x,2.66f,front-.41f,.42f,.156f,.26f);
                    }
                    else WallWindow(x,y,front,1.71f,1.4f,(j+f)%3==0);
                }
                if(f>0) Box(Slab,0,y-1.68f,0,width+.35f,.15f,depth+.42f);
                for(int s=-1;s<=1;s+=2)
                    using(Place(s*width*.5f,0,-90*s))
                    {
                        WallWindow(0,y,0,1.63f,1.26f,f%2==1);
                        Damp(depth,3.04f*f+3.44f,-.01f);
                        Box(Pine,-depth*.31f,y-.67f,-.083f,.86f,1.47f,.18f);
                        for(int j=0;j<3;j++)
                            Box(Oiled,-depth*.31f,y-1.11f+j*.46f,-.18f,.95f,.16f,.11f);
                    }
            }
            Box(Tar,0,height+.09f,0,width+.8f,.28f,depth+.78f,true);
            if(sloped)
            {
                float rise=depth*.23f;
                float angle=Mathf.Atan2(2*rise,depth)*Mathf.Rad2Deg;
                for(int side=-1;side<=1;side+=2)
                {
                    using(Tilt(V(0,height+.19f+rise*.5f,side*depth*.25f),side*angle,0,0))
                        Box(paint,0,0,0,width+.86f,.21f,depth*.58f+.47f);
                    var c=At(V(side*width*.5f,height,0));
                    var dz=orientation*V(0,0,side*depth*.5f);
                    Tri(c-dz,c+Vector3.up*(rise+.2f),c+dz,life.UV(Pine),false);
                }
            }
            if(!utilities) return;
            float top=height+(sloped?depth*.23f:0);
            Box(Brick,width*.34f,top+.44f,.64f,.75f,2.4f,.83f);
            Box(Tar,width*.34f,top+1.67f,.64f,.99f,.21f,1.09f);
            if(paint!=Iron && (sloped || floors>1))
                life.smoke.Add(root.TransformPoint(At(V(width*.34f,top+1.79f,.64f))),.54f);
            Pipe(Iron,V(-width*.3f,top-.55f,-.44f),V(-width*.3f,top+3.14f,-.44f),.057f);
            for(int k=0;k<3;k++)
                Box(Iron,-width*.3f,top+2.22f+k*.33f,-.44f,2.4f-k*.45f,.06f,.085f);
        }

        void WashLine()
        {
            for(int side=-1;side<=1;side+=2)
                Box(Pine,side*4.1f,1.5f,0,.187f,3.3f,.187f,true);
            Cable(V(-4.1f,2.93f,0),V(4.1f,2.93f,0),.55f);
            for(int i=-3;i<=3;i++)
            {
                float t=(i+4.1f)/8.2f;
                float h=i%2==0?1.2f:.76f;
                using(Tilt(V(i,2.91f-2.2f*t*(1-t),0),i*7,0,0))
                    Box(i%3==0?Mint:i%2==0?Dust:Paper,0,-h*.5f,0,.78f,h,.045f);
            }
        }

        void Shelter(int id,Enamel color)
        {
            Box(Slab,0,.03f,0,10,.19f,6,true);
            Box(Brick,0,1.52f,2.68f,9.52f,3.3f,.4f,true);
            for(int s=-1;s<=1;s+=2)
            {
                Box(Slab,4.52f*s,1.61f,0,.37f,3.2f,6,true);
                Box(Pine,2.61f*s,.57f,1.86f,3.1f,.16f,.68f,true);
                for(int k=-1;k<=1;k+=2) Box(Iron,2.61f*s+k,.32f,1.86f,.13f,.58f,.46f);
            }
            Box(color,0,3.21f,-.28f,10.24f,.38f,6.79f,true);
            Sign(id==4?"MARKET":id==6?"TRIAGE":"BUS",0,3.61f,-3.72f,id==4||id==6?5.5f:3.1f,1.03f);
            Sign("06-30  17-45",0,1.91f,2.32f,4.87f,.59f,Coal,Paper,false);
            Box(Paper,0,1.17f,2.42f,1.12f,.67f,.12f);
            using(Place(-1.5f,-.66f,21,.13f)) Person(14+id,Pea,false);
            using(Place(.15f,-.69f,7,.13f)) Stove();
            using(Place(2.24f,-1.42f,-9,.13f)) Stack(color);
        }

        void Stove()
        {
            life.smoke.Add(root.TransformPoint(At(V(0,1.39f,0))),.23f);
            Drum(Rubber,0,.53f,0,.38f,1.07f);
            Solid(0,.53f,0,.65f,1.12f,.65f);
            Drum(Oxide,0,1.052f,0,.41f,.091f);
            for(int i=0;i<4;i++)
                using(Place(0,0,90*i))
                    Drum(i%2==0?Flame:Straw,.15f,1.2f,0,.135f,.48f+.11f*(i%3),5,0,true);
            LightAt(0,1.56f,0,6,3.4f);
        }

        void Bicycle()
        {
            for(int s=-1;s<=1;s+=2)
            {
                var center=V(.61f*s,.36f,0);
                for(int j=0;j<12;j++)
                {
                    Vector3 Rim(int i) => center+Quaternion.AngleAxis(i*30,Vector3.forward)*V(.35f,0,0);
                    Beam(Rubber,Rim(j),Rim(j+1),.054f);
                    if(j%2==0) Beam(Zinc,center,Rim(j),.024f);
                }
                Beam(Teal,center,V(s*.13f,.9f,0),.078f);
                Beam(Teal,center,V(.03f,.32f,0),.068f);
            }
            Beam(Iron,V(-.61f,.36f,0),V(-.46f,1.13f,0),.071f);
            Box(Rubber,-.46f,1.13f,0,.09f,.09f,.59f);
            Box(Oiled,.19f,.97f,0,.36f,.095f,.18f);
            Solid(0,.5f,0,1.75f,1,.24f);
        }

        void DrumRack()
        {
            for(int i=-1;i<=1;i++)
            {
                Drum(i==0?Denim:Oxide,i*.76f,.53f,0,.361f,1.05f);
                for(int j=0;j<2;j++) Drum(Tar,i*.76f,.34f+j*.42f,0,.378f,.06f);
            }
            Solid(0,.52f,0,2.19f,1.05f,.7f);
        }

        void Tires(int count)
        {
            for(int n=0;n<count;n++)
            {
                Drum(Rubber,0,.15f+n*.31f,0,.47f,.3f,12);
                Drum(Coal,0,.245f+n*.31f,0,.49f,.038f,12);
            }
            Drum(Tar,0,count*.31f-.01f,0,.28f,.018f,12);
            Solid(0,count*.155f,0,.87f,count*.31f,.87f);
        }

        void Stack(Enamel color)
        {
            for(int n=0;n<3;n++)
            {
                float x=n==1?.46f:-.46f;
                float y=n==2?1.15f:.38f;
                Box(n==2?color:Pine,x,y,0,.89f,.75f,.89f,true);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(Wheat,x+.32f*s,y,0,.095f,.78f,.93f);
                    Box(Wheat,x,y+.31f*s,-.463f,.92f,.095f,.08f);
                }
            }
        }

        void Container(Enamel color,string code)
        {
            Box(color,0,1.26f,0,6.33f,2.59f,2.57f,true);
            for(int i=0;i<16;i++)
                Box(color,-2.85f+i*.38f,1.29f,-1.31f,.14f,2.25f,.11f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(Iron,0,1.27f+s*1.23f,0,6.5f,.16f,2.79f);
                Box(Tar,s*3.11f,1.27f,0,.19f,2.61f,2.73f);
            }
            Letter(code,color,Paper,.76f,1.42f,-1.377f,3.34f,.81f);
        }

        void Flag(float height,Enamel color)
        {
            Box(Iron,0,height*.5f,0,.11f,height,.11f,true);
            using(Tilt(V(0,height-.1f,0),6,0,0))
            {
                Box(color,.98f,-.58f,0,1.94f,1.14f,.05f);
                Box(Paper,.98f,-.29f,0,1.96f,.1f,.059f);
            }
        }
    }
}
