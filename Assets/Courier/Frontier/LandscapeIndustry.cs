using UnityEngine;
using static UnityEngine.Mathf;

namespace Courier
{
    public static partial class Landscape
    {
        sealed partial class Wilds
        {
            Vector3 origin,right,back,vertical;
            void Plot(Vector2 center,float radius,Vector3 away)
            {
                Clear(center,radius);
                origin=Place(center);
                right=Vector3.Cross(Up,away).normalized;
                back=Vector3.Cross(right,Up);
                vertical=Up;
            }

            Vector3 At(float x,float y,float z) => origin+right*x+vertical*y+back*z;
            void Box(int tint,float x,float y,float z,float w,float h,float d,bool hard=false) =>
                Beam(At(x-w*.5f,y,z),At(x+w*.5f,y,z),tint,d,h,hard,true,vertical);

            float GroundAt(float x,float z)
            {
                var p=At(x,0,z);
                return grid.Height(p.x,p.z);
            }

            void Drum(Vector3 a,Vector3 b,float bottom,float top,int tint,bool hard=false,bool cap=true)
            {
                int first=points.Count;
                var axis=(b-a).normalized;
                var x=Abs(axis.y)>.998f?right:vertical;
                var z=Vector3.Cross(x,axis);
                var prior=z;
                for(int i=1;i<=10;i++)
                {
                    var edge=i==10?z:x*Sin(i*PI*.2f)+z*Cos(i*PI*.2f);
                    Quad(a+prior*bottom,a+edge*bottom,b+edge*top,b+prior*top,tint);
                    if(cap) Tri(b,b+prior*top,b+edge*top,tint);
                    prior=edge;
                }
                if(hard) Seal(first);
            }

            void Chimney(float x,float height)
            {
                Vector3 P(float t) => At(x,height*t,0);
                Drum(P(-.12f),P(.58f),3.8f,2.42f,Oxide,true,false);
                for(int i=0;i<6;i++)
                {
                    float t=.58f+.07f*i;
                    Drum(P(t),P(t+.07f),2.42f-i*.12f,2.30f-i*.12f,i%2==0?Chalk:Oxide,false,false);
                }
                Drum(P(1),P(1)+Up*.8f,1.82f,1.84f,Tar);
                for(int i=2;i<10;i++)
                {
                    float t=i*.1f,r=3.72f-t*2;
                    Drum(P(t),P(t)+Up*.29f,r,r,Iron,false,false);
                }
                Box(Iron,x,3,0,8,12,8,true);
            }

            void Cooler()
            {
                // Open trestle feet below a curved concrete cooling shell.
                for(int i=0;i<12;i++)
                {
                    var a=origin+Ring(i*PI/6)*15-Up*5;
                    Beam(a,origin+Ring((i+.5f)*PI/6)*13.4f+Up*7,Zinc,1.1f,1.1f,true);
                    Beam(a,origin+Ring((i-.5f)*PI/6)*13.4f+Up*7,Slate,1.1f,1.1f,true);
                }
                float radius=14;
                for(int i=0;i<8;i++)
                {
                    float t=(i+1)*.125f, next=8.8f+10.6f*(t-.7f)*(t-.7f);
                    Drum(At(0,6+i*5,0),At(0,11+i*5,0),radius,next,i==6?Oxide:i%3==0?Lime:Zinc,false,false);
                    radius=next;
                }
                Drum(At(0,46,0),At(0,47,0),10.3f,10.3f,Iron);
            }

            void Reservoir()
            {
                for(int i=-1;i<=1;i++)
                {
                    float h=10+i*2.5f;
                    var p=At(i*11,0,0);
                    Drum(p-Up*4,p+Up*h,4.82f,4.82f,i==0?Oxide:Zinc,true,false);
                    Drum(p+Up*h,p+Up*(h+1.5f),4.95f,1.1f,Iron);
                    Drum(p+Up*3,p+Up*4,4.88f,4.88f,i==0?Zinc:Oxide,false,false);
                    Drum(p,p-back*7,.52f,.52f,Oxide,true);
                }
                Box(Iron,0,1,-7,27,.98f,.97f,true);
                for(int s=-1;s<=1;s+=2) Box(Timber,12*s,-1.4f,-7,.72f,5,.72f,true);
            }

            void Skyline(int x,int z,float yaw,int type)
            {
                var q=new Vector2(x,z);
                if(!Open(q,20,1)) return;
                Plot(q,20,Ring(yaw));
                if(type==0)
                {
                    Chimney(-8,Rand(52,63)); Chimney(7,Rand(32,49));
                    Box(Slate,-1,2,6,27,13,8,true);
                    for(int i=-3;i<=3;i++) Box(Tar,i*3.6f,5,10.03f,2.9f,2,.1f);
                }
                else if(type==1) Cooler();
                else Reservoir();
                Flush(type==0?"Kiln stack":type==1?"Cooling shell":"Settling tanks");
            }

            // The transmission line still traces the way from the flooded
            // pump fields north through the old industrial corridor.
            void Pylons()
            {
                Line last=default;
                int prior=-10;
                for(int i=0;i<=19;i++)
                {
                    var p=new Vector2(785+i*11,-1150+i*128);
                    if(!Open(p,8,7)) continue;
                    Plot(p,8,new Vector3(11,0,128));
                    for(int j=0;j<4;j++)
                    {
                        float x=j%2==0?1:-1, z=j<2?1:-1;
                        Beam(At(x*4.7f,-6,z*4.7f),At(x*.5f,30,z*.5f),Iron,.52f,.52f,true);
                        for(int k=0;k<4;k++)
                        {
                            float w=4-k*.88f;
                            var a=At(x*w,k*7,z*w);
                            var b=At(-x*(w-.88f),k*7+7,z*(w-.88f));
                            var c=At(x*(w-.88f),k*7+7,-z*(w-.88f));
                            Beam(a,b,Iron,.18f,.18f);
                            Beam(a,c,Zinc,.18f,.18f);
                        }
                    }
                    Box(Oxide,0,22,0,20,.7f,.95f);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Beam(At(0,29,0),At(9*s,22,0),Iron,.31f,.31f);
                        Box(Chalk,8*s,21,0,.45f,2,.45f);
                    }
                    var line=new Line(At(0,20,0),right*8);
                    if(i-prior<=2 && Abs(last.end.y-line.end.y)<20) Span(last,line);
                    last=line; prior=i;
                    Flush("Transmission line");
                }
            }

            void Shelter()
            {
                origin.y=Max(origin.y,Max(Max(GroundAt(-3,-1.6f),GroundAt(3,-1.6f)),
                    Max(GroundAt(-3,1.6f),GroundAt(3,1.6f)))-.27f);
                Box(Slate,0,-.94f,0,6.6f,2.18f,3.6f,true);
                Box(Zinc,0,1.61f,1.26f,6,3,.27f,true);
                Box(TileBlue,0,1.68f,1.1f,5.7f,.93f,.06f);
                Box(Chalk,0,3.1f,0,6.45f,.35f,3.54f,true);
                Box(TileBlue,0,3.11f,-1.79f,6.42f,.23f,.08f);
                Box(Zinc,-2.82f,1.5f,0,.36f,3,2.6f,true);
                Box(Iron,2.8f,1.5f,-1.26f,.16f,3,.16f,true);
                Box(Timber,-.62f,.68f,.62f,3.82f,.16f,.63f,true);
                for(int i=-1;i<=1;i++) Box(Iron,-.62f+1.43f*i,.38f,.62f,.1f,.46f,.46f);
                Box(Chalk,1.91f,1.65f,.99f,.51f,.82f,.12f);
                Box(Scarlet,1.91f,1.94f,.92f,.45f,.08f,.025f);
                for(int i=0;i<5;i++) Box(Bark,1.91f,1.79f-i*.1f,.92f,Rand(.16f,.41f),.04f,.025f);
            }

            void Wreck()
            {
                // Settle all four tyres on the local plane, including roll.
                const float x0=1.56f,z0=1;
                float a=GroundAt(-x0,-z0), b=GroundAt(x0,-z0), c=GroundAt(x0,z0), d=GroundAt(-x0,z0);
                origin.y=(a+b+c+d)*.25f;
                right.y=(b+c-a-d)/(4*x0);
                back.y=(c+d-a-b)/(4*z0);
                right=right.normalized;
                vertical=Vector3.Cross(back,right).normalized;
                back=Vector3.Cross(right,vertical);
                int paint=Rand()<.59f?Oxide:TileBlue;
                bool van=Rand()<.46f;
                Box(Iron,0,.56f,0,4.64f,.63f,1.9f,true);
                Box(paint,0,.92f,0,4.85f,.48f,2.01f,true);
                if(van) Box(Rand()<.51f?Lime:Oxide,-.58f,1.52f,0,3.46f,1.46f,1.95f,true);
                else Box(Tar,-.31f,1.34f,0,2.72f,.65f,1.85f,true);
                Box(Iron,-.32f,van?2.26f:1.71f,0,van?3.52f:2.83f,.13f,1.97f);
                for(int i=-1;i<=1;i+=2)
                {
                    if(!van)
                    {
                        Box(paint,-.45f,1.39f,.94f*i,.16f,.58f,.07f);
                        Beam(At(1.57f,1.11f,.93f*i),At(1.07f,1.68f,.93f*i),Iron,.1f,.16f);
                    }
                    else Box(Tar,.51f,1.63f,i*.985f,.88f,.7f,.04f);
                    for(int j=-1;j<=1;j+=2)
                    {
                        float x=i*1.56f;
                        Drum(At(x,.31f,j*.84f),At(x,.31f,j*1.084f),.43f,.43f,Tar);
                        Drum(At(x,.31f,j*1.08f),At(x,.31f,j*1.11f),.24f,.24f,Iron);
                    }
                }
                Box(Tar,2.44f,.86f,0,.05f,.35f,1.32f);
                Beam(At(1.18f,1.1f,0),At(2.14f,1.46f,0),Oxide,1.86f,.12f);
            }

            void Tenement()
            {
                float high=Max(Max(GroundAt(6,3),GroundAt(6,-3)),Max(GroundAt(-6,3),GroundAt(-6,-3)));
                origin.y=Max(origin.y,high-.4f);
                Box(Slate,0,-1.88f,0,13.1f,4.1f,6.6f,true);
                int count=(int)Rand(2,5);
                for(int i=0;i<4;i++)
                {
                    float x=-4.5f+3*i;
                    int stories=i==0?1:i==3?count-1:count;
                    for(int j=0;j<stories;j++)
                    {
                        float y=j*3;
                        int color=j==0?Iron:Rand()<.19f?Slate+2:Zinc;
                        Box(color,x,y+1.5f,2.87f,3,3,.26f,j==0);
                        Box(color,x-1.38f,y+1.5f,0,.24f,3,6,j==0);
                        if(i!=0 || j!=0) Box(color,x,y+.55f,-2.82f,2.93f,1.1f,.26f,j==0);
                        Box(color,x+.93f,y+1.88f,-2.82f,.78f,1.72f,.29f,j==0);
                        Box(Slate,x,y+2.87f,0,3,.31f,6.54f,j==0);
                    }
                    for(int k=0;k<3;k++) Beam(At(x-1+k*.7f,stories*3,2),At(x-.7f+k*.7f,stories*3+Rand(.56f,1.89f),2.14f),Iron,.055f,.055f);
                }
            }

            public void Industry()
            {
                state=33641;
                Skyline(-82,225,.32f,0); Skyline(185,-209,-.74f,2);
                Skyline(-1260,-343,-1.8f,0); Skyline(-1063,157,0,1);
                Skyline(633,1249,1.9f,1); Skyline(1101,1166,2.2f,1);
                Skyline(788,-119,.85f,0); Skyline(-171,-1278,-.32f,0);
                Skyline(1052,-535,1.2f,2); Skyline(1335,-1213,-.2f,2);
                Skyline(1248,-150,.36f,1); Skyline(-51,-550,.75f,2);
                Pylons();
                foreach(var road in Basin.Roads)
                if(road.code!="F0")
                for(float d=Rand(122,374);d<road.Length-86;d+=Rand(391,643))
                {
                    float kind=Rand(), side=Rand()<.5f?-1:1;
                    bool block=kind<.22f, shelter=kind>.64f && road.kind!=2;
                    float radius=block?9:5;
                    float offset=block?Rand(28,45):Rand(12,19);
                    var q=Verge(road,d,side*(road.width*.5f+offset));
                    if(!Open(q,radius,5)) continue;
                    var delta=q-road.At(d);
                    var normal=new Vector3(delta.x,0,delta.y).normalized;
                    if(!block && !shelter) normal+=Ring(Rand(0,2*PI))*.68f;
                    Plot(q,radius,normal);
                    if(block) Tenement();
                    else if(shelter) Shelter();
                    else Wreck();
                    Flush(block?"Evacuated flats":shelter?"Last bus":"Stripped shell");
                }
            }
        }
    }
}
