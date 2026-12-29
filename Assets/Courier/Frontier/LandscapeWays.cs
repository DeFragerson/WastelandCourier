using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Courier
{
    public static partial class Landscape
    {
        sealed partial class Wilds
        {
            void Beam(Vector3 a,Vector3 b,int tint,float width,float depth,bool hard=false,bool caps=true,Vector3 normal=default)
            {
                int first=points.Count;
                var axis=(b-a).normalized;
                var x=Abs(axis.y)>.998f?Vector3.right:Vector3.Cross(normal==default?Up:normal,axis).normalized;
                var z=Vector3.Cross(x,axis)*(depth*.5f);
                x*=width*.5f;
                var m=z-x; var n=z+x;
                Quad(a+m,a+n,b+n,b+m,tint);
                Quad(a+n,a-m,b-m,b+n,tint);
                Quad(a-m,a-n,b-n,b-m,tint);
                Quad(a-n,a+m,b+m,b-n,tint);
                if(caps)
                {
                    Quad(b+m,b+n,b-m,b-n,tint);
                    Quad(a+m,a-n,a-m,a+n,tint);
                }
                if(hard) Seal(first);
            }

            static Vector2 Verge(Road road,float d,float side)
            {
                var axis=(road.At(d+2)-road.At(d-2)).normalized;
                return road.At(d)+new Vector2(axis.y,-axis.x)*side;
            }

            void Cable(Vector3 a,Vector3 b)
            {
                int steps=Clamp(CeilToInt((b-a).magnitude/12),3,12);
                float sag=Min((b-a).magnitude*.029f,2.7f);
                var p=a;
                for(int i=1;i<=steps;i++)
                {
                    float t=(float)i/steps;
                    var q=Vector3.LerpUnclamped(a,b,t)-Up*(t*(1-t)*4*sag);
                    Beam(p,q,Tar,.046f,.046f,false,false);
                    p=q;
                }
            }

            readonly struct Line
            {
                public readonly Vector3 end,cross;
                public Line(Vector3 end,Vector3 cross) => (this.end,this.cross)=(end,cross);
            }

            void Span(Line a,Line b)
            {
                var arm=Vector3.Dot(a.cross,b.cross)>0?b.cross:-b.cross;
                Cable(a.end+a.cross,b.end+arm);
                Cable(a.end-a.cross,b.end-arm);
            }

            // Old telegraph circuits follow the paved roads. Match their ends
            // by route number and junction, even if a road changes orientation.
            readonly Dictionary<(string,int),Line> tails=new();
            void Terminal(Road road,int node,Line line)
            {
                if(node<Basin.Sites.Length) return;
                var key=(road.code,node);
                if(tails.TryGetValue(key,out var other)) Span(other,line);
                else tails[key]=line;
            }

            void Telegraph(Road road)
            {
                float start=road.a<0?54:79, end=road.Length-(road.b<0?54:79);
                if(end<start+24) return;
                int count=Max(1,RoundToInt((end-start)/49));
                Line previous=default;
                for(int i=0;i<=count;i++)
                {
                    float d=Lerp(start,end,(float)i/count);
                    var q=Verge(road,d,-road.width*.5f-6.3f);
                    if(!Open(q,1.4f)) continue;
                    var p=Place(q);
                    var center=Place(road.At(d));
                    var arm=new Vector3(q.x-center.x,0,q.y-center.z).normalized*1.47f;
                    var top=p+Up*(9.1f+Max(0,center.y-p.y));
                    Beam(p-Up*.65f,top+Up*.48f,Timber,.265f,.265f,true);
                    Beam(p-Up*.36f,p+Up*1.38f,Zinc,.29f,.29f);
                    Beam(p+Up*1.03f,p+Up*1.24f,Oxide,.30f,.30f);
                    Beam(top-arm*1.12f,top+arm*1.12f,Timber,.15f,.15f);
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        var peg=top+arm*sign;
                        Beam(peg,peg+Up*.29f,Chalk,.145f,.145f);
                        Beam(top-Up*.8f,top+arm*(sign*.69f),Iron,.08f,.08f);
                    }
                    var line=new Line(top+Up*.27f,arm);
                    if(previous.end!=default) Span(previous,line);
                    if(i==0) Terminal(road,road.from,line);
                    if(i==count) Terminal(road,road.to,line);
                    previous=line;
                }
            }

            void Marker(Vector3 p,bool trail)
            {
                var axis=Up+Ring(Rand(0,PI*2))*Rand(0,.085f);
                var top=p+axis*(trail?1.47f:1.03f);
                Beam(p-axis*.26f,top,trail?Timber:Chalk,.17f,.17f);
                Beam(top-axis*.35f,top-axis*.07f,Tar,.18f,.18f);
                Beam(top-axis*.26f,top-axis*.135f,trail?Ochre:Scarlet,.19f,.19f);
            }

            // Follow the outside of the bend, keeping passing room on the
            // shoulder. Posts and rails share one rigid collision mesh.
            void Rail(Road road,float d,float sign)
            {
                var last=Vector3.zero;
                for(int i=-5;i<=5;i++)
                {
                    var q=Verge(road,d+i*4,sign*(road.width*.5f+1.95f));
                    if(!Open(q,.3f,1)) break;
                    var p=Place(q);
                    Beam(p-Up*.44f,p+Up*.88f,Iron,.15f,.15f);
                    var top=p+Up*.74f;
                    if(i!=-5)
                    {
                        Beam(last,top,Zinc,.14f,.37f,true);
                        Beam(last+Up*.18f,top+Up*.18f,Iron,.17f,.065f);
                    }
                    if(i%2==0) Beam(top+Up*.14f,top+Up*.36f,Ochre,.16f,.17f);
                    last=top;
                }
            }

            void Shoulder(Road road,float d)
            {
                float side=Rand()<.5f?-1:1;
                float offset=road.width*.5f;
                int tint=Rush+(int)Rand(0,3.99f);
                for(int bank=-1;bank<=1;bank+=2)
                {
                    var q=Verge(road,d+bank*2,bank*(offset+Rand(1.8f,6.2f)));
                    for(int i=0;i<6;i++)
                    {
                        var p=q+Spread(2.56f);
                        if(!Open(p,.45f,.43f)) continue;
                        if(i==0 && Rand()<.42f) Boulder(Place(p),Rand(.19f,.58f),Rand(.12f,.4f),Slate);
                        else if(i==1 && Rand()<.46f && Open(p,1,1.75f))
                            Crown(Place(p)+Up*.24f,Rand(.65f,1.36f),Rand(.44f,.91f),tint-4,4);
                        else Tuft(Place(p),Rand(.39f,1.08f),tint);
                    }
                }
                var center=Verge(road,d,-side*(offset+Rand(11,26)));
                float pine=Highland(center.x,center.y), ash=Ash(center.x,center.y);
                if(Rand()<.42f)
                {
                    float size=Rand(.75f,2.4f)*(1+ash);
                    if(Open(center,size*1.2f)) Boulder(Place(center),size,size*Rand(.43f,1.28f),Slate+(int)Rand(0,4.99f));
                }
                else
                {
                    for(int j=0;j<3;j++)
                    {
                        var p=center+Spread(6.4f);
                        if(!Open(p,4.5f)) continue;
                        Tree(Place(p),Rand(5.3f,12.7f)+pine*4,.13f+pine*.78f,.12f+ash*.75f+Marsh(p.x,p.y)*.58f);
                    }
                }
            }

            public void Verges()
            {
                state=103151;
                foreach(var road in Basin.Roads)
                {
                    if(road.code=="F0")
                    {
                        for(int i=0;i<57;i++)
                            Ripples(new Vector3(FordX+Rand(-21,21),WaterLevel,ShoreZ-Rand(81,198)),Glint);
                        Flush("Reed water");
                        continue;
                    }
                    if(road.kind==0 || road.code=="A8" || road.code=="R4") Telegraph(road);
                    int spacing=road.kind==0?33:road.kind==1?47:96;
                    float half=road.width*.5f;
                    for(float d=60;d<road.Length-60;d+=spacing)
                    {
                        var a=(road.At(d)-road.At(d-26)).normalized;
                        var b=(road.At(d+26)-road.At(d)).normalized;
                        float turn=a.y*b.x-a.x*b.y;
                        bool rail=road.kind<2 && Abs(turn)>.245f;
                        for(int sign=-1;sign<=1;sign+=2)
                        {
                            if(rail && sign*turn<0)
                            {
                                Rail(road,d,sign);
                                continue;
                            }
                            if(road.kind>0 && sign<0) continue;
                            var q=Verge(road,d,sign*(half+1.24f));
                            if(Open(q,.21f,.49f)) Marker(Place(q),road.kind==2);
                        }
                        if(rail) d+=18;
                    }
                    Flush(road.code+" • line works");
                    for(float d=10;d<road.Length-10;d+=Rand(9,18))
                    {
                        Shoulder(road,d);
                        if(points.Count>11000) Flush(road.code+" • roadside");
                    }
                    Flush(road.code+" • roadside");
                }
            }
        }
    }
}
