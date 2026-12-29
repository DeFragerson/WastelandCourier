using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Courier
{
    // The roads are the terrain. One surveyed surface drives collision, paint,
    // wheel ruts, construction pads, and the height queries used by landmarks.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class Landscape
    {
        const int Tile = 12, Tiles = 16, Chunk = Tile*Tiles, HalfX = 11*Chunk, HalfZ = 10*Chunk;
        const int Columns = 2*HalfX/Tile, Rows = 2*HalfZ/Tile;
        const float Step = Tile/8f, WaterLevel=-19.35f;
        const float FordX=1050, ShoreZ=-760, Crossing=320;
        static Survey survey;
        static Survey Ground => survey ??= new Survey();

        public static float Height(float x,float z) => Ground.Height(x,z);
        public static int RoadKind(Vector2 point)
        {
            var hit=Ground.Nearest(point);
            return hit.Gap<=.5f?hit.Road.kind:3;
        }

        // Cheap for following a route. A null road means the query is outside
        // the 52 metre search band and a wider search may be necessary.
        public static (Road road,int index,float t,float distance) Nearest(Vector2 p)
        {
            var hit=Ground.Nearest(p);
            return hit.id<0?(null,0,0,float.MaxValue):(hit.Road,hit.index,hit.t,Abs(hit.side));
        }

        public static bool Shallows(Vector3 contact)
        {
            if(Abs(contact.y-WaterLevel)>=.08f || Marsh(contact.x,contact.z)<=.65f) return false;
            var hit=Ground.Nearest(new Vector2(contact.x,contact.z));
            return hit.Gap>9 || hit.Ford;
        }

        public static void Build(Transform root)
        {
            var host = new GameObject("The basin");
            host.transform.SetParent(root,false);
            var assets = host.AddComponent<LandscapeAssets>();
            var grid = Ground;
            var surface = new GroundMesh(grid,assets);
            for (int z=0; z<Rows; z+=Tiles)
            for (int x=0; x<Columns; x+=Tiles)
                surface.Build(x,z);
            Dress(assets,grid);
            LandscapeBirds.Nest(assets);
        }

        static float Ease(float t) => t*t*(3-2*t);
        static float Fade(float a,float b,float t) => Ease(Clamp01((t-a)/(b-a)));
        static float Hash(int x,int y)
        {
            uint h = (uint)x*1597334677u ^ (uint)y*3812015801u;
            h = (h^(h>>16))*2246822519u;
            return (h^(h>>13))*(1f/4294967296f);
        }

        static float Noise(float x,float z)
        {
            int a=FloorToInt(x), b=FloorToInt(z);
            float u=Ease(x-a), v=Ease(z-b);
            return LerpUnclamped(LerpUnclamped(Hash(a,b),Hash(a+1,b),u),
                LerpUnclamped(Hash(a,b+1),Hash(a+1,b+1),u),v);
        }

        static float Marsh(float x,float z) => Fade(450,1000,x)*Fade(-400,-780,z);
        static float Highland(float x,float z) => Fade(520,1050,z)*(1-.56f*Fade(375,970,x));
        static float Ash(float x,float z) => Fade(-640,-1250,x)*(1-Fade(300,840,z));

        // The narrow flooded cut opens onto a pool. Extend its flat bed beyond
        // the far landing by a full coarse terrain cell in every direction.
        static float Inlet(float x,float z)
        {
            float south=ShoreZ-z, lateral=Abs(x-FordX);
            if(south<18 || south>512 || lateral>184) return 0;
            float width=25+100*Fade(91,198,south)+14*Noise(x*.019f,z*.016f);
            return Fade(18,76,south)*(1-Fade(446,512,south))*(1-Fade(width,width+43,lateral));
        }

        // A compact spatial index keeps sampling proportional to the number of
        // nearby road spans, independent of total route length.
        readonly struct Span
        {
            public readonly int road,index;
            public readonly float x,z,dx,dz,squared;
            public Span(int id,int i,Vector2 a,Vector2 b)
            {
                road=id; index=i;
                x=a.x; z=a.y; dx=b.x-a.x; dz=b.y-a.y;
                squared=dx*dx+dz*dz;
            }
        }

        struct Square
        {
            public List<int> lines;
            public int site,find,step;
        }

        struct Trace
        {
            public int id,index;
            public float along,side,y,slope,t;
            public Road Road => Basin.Roads[id];
            public float Gap => id<0 ? 1000 : Abs(side)-Road.width*.5f;
            public bool Ford => id>=0 && Road.code=="F0";
        }

        struct Sample
        {
            public float height;
            public float edge;
            public int lane;
            public Vector2 track,earth;
        }

        sealed class Survey
        {
            // A coarse datum fits the broad landforms through the road survey.
            // A second, local pass then cuts precise grades and drainage ditches.
            const int Spacing=64, Width=HalfX*2/Spacing+1, Depth=HalfZ*2/Spacing+1;
            readonly float[] datum = new float[Width*Depth];
            readonly Square[] map = new Square[Columns*Rows];
            readonly Span[] spans;
            readonly Pullout[] pads = new Pullout[Basin.Finds.Length];

            readonly struct Pullout
            {
                public readonly Vector2 center,axis;
                public readonly float level,length;

                public Pullout(Vector2 p,Trace road,float y)
                {
                    center=p;
                    axis=(p-road.Road.At(road.along)).normalized;
                    length=road.Gap;
                    level=road.y+Clamp(y-road.y,-1.18f,1.18f);
                }

                // Limit the earthen ramp around each pad and grade a narrow
                // spur to the nearest road. This leaves a driveable approach
                // even at discoveries set into a steep hillside.
                public void Grade(Vector2 p,Trace road,ref float y,ref float gravel)
                {
                    var d=p-center;
                    float radius=d.magnitude;
                    if(radius>60) return;
                    float gap=road.Gap;
                    float lateral=Abs(d.x*axis.y-d.y*axis.x);
                    float along=Vector2.Dot(d,axis);
                    float track=(1-Fade(2.4f,8,lateral))*(1-Fade(1,18,along))*Fade(-length-1,-length+2,along);
                    float roadLevel=road.id<0?level:road.y;
                    float ramp=LerpUnclamped(roadLevel,level,Fade(1,length-11,along+length));
                    y=LerpUnclamped(y,ramp,track*Fade(.72f,2.5f,gap));
                    float bank=Max(radius-12,0)*.28f;
                    float cut=level+Clamp(y-level,-bank,bank);
                    y=LerpUnclamped(y,cut,(1-Fade(26,60,radius))*Fade(.72f,3.7f,gap));
                    float clearing=Max(1-Fade(9,17,radius),track);
                    gravel=Max(gravel,clearing*Fade(-1,1,gap));
                }

                public bool Occupied(Vector2 p,float radius)
                {
                    var d=p-center;
                    if(d.sqrMagnitude<(16+radius)*(16+radius)) return true;
                    var path=d-axis*Clamp(Vector2.Dot(d,axis),-length,0);
                    return path.sqrMagnitude<(4+radius)*(4+radius);
                }
            }

            public Survey()
            {
                var lines=new List<Span>(6000);
                var weights=new float[datum.Length];
                for (int id=0; id<Basin.Roads.Length; id++)
                {
                    var road=Basin.Roads[id];
                    for(int i=1; i<road.points.Length; i++)
                    {
                        Vector2 a=road.points[i-1], b=road.points[i];
                        if ((a-b).sqrMagnitude<1e-6f) continue;
                        int index=lines.Count;
                        lines.Add(new Span(id,i,a,b));
                        int col=Column(a.x), row=Row(a.y);
                        // The longest surveyed span is six metres.
                        for(int j=Max(0,row-5);j<=Min(Rows-1,row+5);j++)
                        for(int k=Max(0,col-5);k<=Min(Columns-1,col+5);k++)
                            (map[j*Columns+k].lines ??= new List<int>(20)).Add(index);

                        int u=FloorToInt((a.x+HalfX)/Spacing), v=FloorToInt((a.y+HalfZ)/Spacing);
                        for(int j=Max(0,v-8);j<=Min(Depth-1,v+8);j++)
                        for(int k=Max(0,u-8);k<=Min(Width-1,u+8);k++)
                        {
                            float dx=k*Spacing-HalfX-a.x, dz=j*Spacing-HalfZ-a.y;
                            float w=3600/(3600+dx*dx+dz*dz);
                            w*=w;
                            weights[j*Width+k]+=w;
                            datum[j*Width+k]+=w*road.heights[i-1];
                        }
                    }
                }
                spans=lines.ToArray();
                for(int i=0;i<datum.Length;i++)
                {
                    float background=(i/Width*Spacing-HalfZ)*.017f-(i%Width*Spacing-HalfX)*.015f;
                    datum[i]=(datum[i]+background*.04f)/(weights[i]+.04f);
                }
                for(int i=0;i<Basin.Sites.Length;i++)
                {
                    var p=Basin.Sites[i].pos;
                    for(int z=Row(p.y-102);z<=Row(p.y+102);z++)
                    for(int x=Column(p.x-102);x<=Column(p.x+102);x++)
                        map[z*Columns+x].site=i+1;
                }
                for(int i=0;i<Columns*Rows;i++)
                {
                    float x=i%Columns*Tile+Tile*.5f-HalfX, z=i/Columns*Tile+Tile*.5f-HalfZ;
                    var candidates=map[i].lines;
                    float d=Abs(Nearest(x,z,candidates).side);
                    // A step transition needs at least one tile of run.
                    map[i].step=d<11 ? 1 : d<24 ? 2 : d<37 ? 4 : 8;
                    if(d>=48) continue;

                    // A span farther than the nearest span plus one tile
                    // diagonal cannot win anywhere in this square. Include
                    // its full length so testing just its start is sufficient.
                    float limit=d+Tile*1.415f+6;
                    int n=0;
                    for(int k=0;k<candidates.Count;k++)
                    {
                        ref readonly var s=ref spans[candidates[k]];
                        float dx=s.x-x, dz=s.z-z;
                        if(dx*dx+dz*dz<=limit*limit) candidates[n++]=candidates[k];
                    }
                    candidates.RemoveRange(n,candidates.Count-n);
                }
                for(int i=0;i<Basin.Finds.Length;i++)
                {
                    var p=Basin.Finds[i].pos;
                    pads[i]=new Pullout(p,Nearest(p),At(p.x,p.y).height);
                    for(int z=Row(p.y-60);z<=Row(p.y+60);z++)
                    for(int x=Column(p.x-60);x<=Column(p.x+60);x++)
                    {
                        ref var cell=ref map[z*Columns+x];
                        cell.find=i+1;
                        float dx=(x+.5f)*Tile-HalfX-p.x, dz=(z+.5f)*Tile-HalfZ-p.y;
                        float edge=Max(Abs(dx),Abs(dz));
                        cell.step=Min(cell.step,edge<22 ? 2 : edge<37 ? 4 : 8);
                    }
                }
            }

            static int Column(float x) => Clamp(FloorToInt((x+HalfX)/Tile),0,Columns-1);
            static int Row(float z) => Clamp(FloorToInt((z+HalfZ)/Tile),0,Rows-1);
            public int Stride(int x,int z) => map[z*Columns+x].step;
            public Trace Nearest(Vector2 p) => Nearest(p.x,p.y,map[Row(p.y)*Columns+Column(p.x)].lines);
            public bool Reserved(Vector2 p,float radius)
            {
                int id=map[Row(p.y)*Columns+Column(p.x)].find;
                return id>0 && pads[id-1].Occupied(p,radius);
            }

            Trace Nearest(float x,float z,List<int> lines)
            {
                float best=52*52, fraction=0, sign=0;
                int index=-1;
                if(lines!=null)
                for(int i=0;i<lines.Count;i++)
                {
                    ref readonly var s=ref spans[lines[i]];
                    float u=x-s.x, v=z-s.z;
                    float t=Clamp01((u*s.dx+v*s.dz)/s.squared);
                    float dx=x-(s.x+t*s.dx), dz=z-(s.z+t*s.dz);
                    float sq=dx*dx+dz*dz;
                    if(sq>=best) continue;
                    best=sq; index=lines[i]; fraction=t;
                    sign=u*s.dz-v*s.dx;
                }
                if(index<0) return new Trace{id=-1,side=1000};
                ref readonly var segment=ref spans[index];
                var road=Basin.Roads[segment.road];
                int j=segment.index;
                return new Trace {
                    id=segment.road, index=j, t=fraction, side=sign<0?-Sqrt(best):Sqrt(best),
                    along=LerpUnclamped(road.metres[j-1],road.metres[j],fraction),
                    y=LerpUnclamped(road.heights[j-1],road.heights[j],fraction),
                    slope=Abs(road.heights[j]-road.heights[j-1])/(road.metres[j]-road.metres[j-1])
                };
            }

            float Datum(float x,float z)
            {
                float a=Clamp((x+HalfX)/Spacing,0,Width-1.001f), b=Clamp((z+HalfZ)/Spacing,0,Depth-1.001f);
                int i=(int)b*Width+(int)a;
                float u=a-(int)a, v=b-(int)b;
                return LerpUnclamped(LerpUnclamped(datum[i],datum[i+1],u),LerpUnclamped(datum[i+Width],datum[i+Width+1],u),v);
            }

            // The crown is shallow enough to drive either lane. The least
            // maintained cuts add staggered wheel impacts and adverse camber.
            static float Grade(Trace hit)
            {
                float s=hit.along, d=Abs(hit.side);
                var road=hit.Road;
                if(hit.Ford) return road.heights[0];
                float lip=Fade(road.width*.5f,road.width*.5f+4,d);
                float slope=road.kind==0 ? -.011f*d : -.005f*d;
                float wave=.019f*Sin(.24f*s);
                if(road.kind!=0)
                {
                    // Cut washboards shallower on climbs, so a heavy load can
                    // still make the ascent on the original suspension.
                    float t=(road.kind==1?.54f:.83f)*(1-.4f*Fade(.03f,.11f,hit.slope));
                    float rut=1-Fade(.16f,.93f,Abs(d-1.05f));
                    float wash=Fade(.34f,.69f,Noise(s*.043f,hit.id+1.71f));
                    float bump=Sin(s*.9f+hit.side*.4f)*.075f+Sin(s*.48f)*.079f;
                    float bank=.049f*Clamp(hit.side,-3,3)*Sin(.068f*s);
                    wave+=t*(bank+wash*(bump-rut*.093f));
                }
                float amount=Fade(18,42,Min(s,road.Length-s));
                return hit.y+amount*(wave+slope-lip*.21f);
            }

            public Sample At(float x,float z)
            {
                ref readonly var square=ref map[Row(z)*Columns+Column(x)];
                var hit=Nearest(x,z,square.lines);
                float marsh=Marsh(x,z), ash=Ash(x,z), pine=Highland(x,z);
                float ridge=Noise(x*.0064f+43.9f,z*.0064f+8.1f);
                float soil=Noise(x*.027f,z*.027f);
                float gap=hit.Gap;
                float bank=Fade(1.5f,44,gap);
                float broad=Noise(x*.0028f+18.3f,z*.0028f+5.8f);
                float y=Datum(x,z)+(1-.90f*marsh)*((broad-.48f)*26+(ridge-.4f)*(15+ash*19+pine*27)+(soil-.5f)*3);
                y=LerpUnclamped(y,-21.3f+ridge*5+(soil-.5f)*1.5f,marsh);
                if(hit.id>=0) y=LerpUnclamped(Grade(hit),y,bank);
                // A steep broken rim closes the playfield far beyond the last road.
                float wall=Max(Abs(x)-Basin.East,Abs(z)-Basin.North);
                y+=Fade(-88,6,wall)*(42+ridge*70)+Fade(0,65,wall)*(48+soil*25);

                float inlet=Inlet(x,z);
                y=LerpUnclamped(y,WaterLevel,inlet);
                bool water=inlet>=1 || marsh>.65f && gap>9 && y<WaterLevel;
                if(water) y=WaterLevel;
                float tone=.54f+(soil-.5f)*.18f+(ridge-.5f)*.2f+.2f*Fade(500,1400,x);
                tone=LerpUnclamped(tone,.39f,pine*.93f);
                tone=LerpUnclamped(tone,.22f,ash);
                tone=water?.045f:LerpUnclamped(LerpUnclamped(tone,.34f,marsh),.045f,inlet);
                tone=Clamp(tone+(soil-.5f)*.052f,.018f,.764f);
                float yard=0;
                int avenue=-1;
                if(square.site!=0)
                {
                    var site=Basin.Sites[square.site-1];
                    float dx=x-site.pos.x, dz=z-site.pos.y;
                    float border=Max(Abs(dx)-50,Abs(dz)-56);
                    yard=1-Fade(0,10,border);
                    float flat=1-Fade(12,43,border);
                    y=LerpUnclamped(y,site.elevation,flat);
                    if(border<4)
                    {
                        avenue=square.site;
                        hit.side=dx;
                        hit.along=dz;
                    }
                }
                if(square.find!=0)
                    pads[square.find-1].Grade(new Vector2(x,z),hit,ref y,ref yard);

                Sample sample=new(){height=y,lane=-1,edge=1000};
                float blend=LerpUnclamped(.89f,.47f,yard);
                if(hit.id>=0 || avenue>=0)
                {
                    int kind=avenue>=0?0:hit.Road.kind;
                    float half=avenue>=0?5:hit.Road.width*.5f;
                    if(Abs(hit.side)<half+6)
                    {
                        sample.edge=Abs(hit.side)-half;
                        sample.lane=avenue>=0 ? Basin.Roads.Length+avenue : hit.id;
                        float u=Clamp(.5f+.277f*hit.side/half,.016f,.984f);
                        sample.track=hit.Ford?new Vector2((4+u)*.2f,hit.along/Crossing):
                            new Vector2((kind+u)*.2f,hit.along/48f);
                        if (avenue<0 && Min(hit.along,hit.Road.Length-hit.along)<8) sample.lane=-1;
                        // Earth and track triangles meet on a shared strip of
                        // loose gravel, even where the road runs diagonally.
                        float paving=kind==0?.04f:kind==1?.32f:.18f;
                        float verge=LerpUnclamped(paving,.47f,Fade(-.82f,.34f,sample.edge));
                        blend=LerpUnclamped(verge,blend,Fade(1.66f,5.5f,sample.edge));
                        if(hit.Ford) blend=LerpUnclamped(blend,.89f,inlet);
                    }
                }
                sample.earth=new Vector2((3+blend)*.2f,tone);
                return sample;
            }

            // The mesh and placement queries use the same diagonal and the
            // same edge bisections at transitions between resolutions.
            public float Height(float x,float z)
            {
                int col=Column(x), row=Row(z), step=Stride(col,row);
                int i=Clamp((int)((x+HalfX-col*Tile)/Step),0,7)/step*step;
                int j=Clamp((int)((z+HalfZ-row*Tile)/Step),0,7)/step*step;
                float x0=col*Tile-HalfX+i*Step, z0=row*Tile-HalfZ+j*Step;
                float w=step*Step, u=Clamp01((x-x0)/w), v=Clamp01((z-z0)/w);
                int seams=Seams(col,row,i,j,step);
                float H(float a,float b) => At(x0+w*a,z0+w*b).height;
                if(seams==0)
                {
                    if(u+v<1) return H(0,0)*(1-u-v)+H(1,0)*u+H(0,1)*v;
                    return H(1,1)*(u+v-1)+H(0,1)*(1-u)+H(1,0)*(1-v);
                }
                float side=Min(Min(u,1-u),Min(v,1-v));
                int face=side==u?0:side==1-v?1:side==1-u?2:3;
                float ratio=1-2*side;
                float mid=H(.5f,.5f);
                if(ratio<=0) return mid;
                float t=((face==0?v:face==1?u:face==2?1-v:1-u)-side)/ratio;
                float Edge(float a) => face switch {
                    0 => H(0,a), 1 => H(a,1), 2 => H(1,1-a), _ => H(1-a,0)
                };
                float edge=(seams&(1<<face))==0 ? Lerp(Edge(0),Edge(1),t)
                    : t<.5f?Lerp(Edge(0),Edge(.5f),t*2):Lerp(Edge(.5f),Edge(1),t*2-1);
                return LerpUnclamped(mid,edge,ratio);
            }

            public int Seams(int x,int z,int i,int j,int step)
            {
                if(step==1) return 0;
                int result=0;
                if(i==0 && x>0 && Stride(x-1,z)<step) result|=1;
                if(j+step==8 && z<Rows-1 && Stride(x,z+1)<step) result|=2;
                if(i+step==8 && x<Columns-1 && Stride(x+1,z)<step) result|=4;
                if(j==0 && z>0 && Stride(x,z-1)<step) result|=8;
                return result;
            }
        }
    }
}
