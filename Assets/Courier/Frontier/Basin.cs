using System;
using System.Collections.Generic;
using UnityEngine;

namespace Courier
{
    public readonly struct Site
    {
        public readonly string name, keeper, trade;
        public readonly Vector2 pos;
        public readonly float elevation;
        public readonly bool garage;
        public readonly int Price;
        public bool fuel=>Price>0;
        public Site(string name,int x,int z,int y,string keeper,string trade,int price=0,bool garage=false)
        {
            this.name=name; pos=new(x,z); elevation=y;
            this.keeper=keeper; this.trade=trade;
            Price=price; this.garage=garage;
        }
        public Vector3 Center => new(pos.x,elevation,pos.y);
    }

    public readonly struct Landmark
    {
        public readonly string name;
        public readonly Vector2 pos;
        public readonly int kind;
        public Landmark(string name,Vector2 pos,int kind) => (this.name,this.pos,this.kind)=(name,pos,kind);
    }

    // All distances are metres. The chart, road builder, cargo manifest and road signs
    // use these same centrelines. Vertex IDs below Sites.Length are service stops.
    public sealed class Road
    {
        public readonly string code;
        public readonly Vector2[] points;
        public readonly float[] heights, metres;
        public readonly int from, to, kind;
        public int a => from<Basin.Sites.Length ? from : -1;
        public int b => to<Basin.Sites.Length ? to : -1;
        public float width => kind==0 ? 10f : kind==1 ? 7.4f : 5.4f;
        public float Length => metres[^1];
        public int Other(int node) => from==node ? to : from;
        public int ExitIndex(int node,int index) => from==node ? index : points.Length-1-index;

        public Road(string code,int from,int to,int kind,float crest,params Vector2[] bends)
        {
            this.code=code; this.from=from; this.to=to; this.kind=kind;
            var start=Basin.Nodes[from];
            var end=Basin.Nodes[to];
            var samples=new List<Vector2>{Basin.XZ(start)};
            void Line(Vector2 dest)
            {
                var p=samples[^1];
                int count=Mathf.CeilToInt(Vector2.Distance(dest,p)/6f);
                for(int i=1;i<=count;i++) samples.Add(Vector2.Lerp(p,dest,i/(float)count));
            }
            // Round the surveyed corners without cutting across the next bend.
            for(int i=0;i<bends.Length;i++)
            {
                var corner=bends[i];
                var prev=i==0 ? Basin.XZ(start) : bends[i-1];
                var next=i+1==bends.Length ? Basin.XZ(end) : bends[i+1];
                float tangent=Mathf.Min(kind==0?115:77,.46f*Mathf.Min((prev-corner).magnitude,(next-corner).magnitude));
                var p=Vector2.MoveTowards(corner,prev,tangent);
                var q=Vector2.MoveTowards(corner,next,tangent);
                Line(p);
                int steps=Mathf.CeilToInt(tangent/3f);
                for(int j=1;j<=steps;j++)
                {
                    float t=j/(float)steps;
                    samples.Add(Vector2.Lerp(Vector2.Lerp(p,corner,t),Vector2.Lerp(corner,q,t),t));
                }
            }
            Line(Basin.XZ(end));
            points=samples.ToArray();
            metres=new float[points.Length];
            heights=new float[points.Length];
            for(int i=1;i<points.Length;i++) metres[i]=metres[i-1]+Vector2.Distance(points[i-1],points[i]);
            for(int i=0;i<points.Length;i++)
            {
                float t=Mathf.InverseLerp(a>=0?72:40,Length-(b>=0?72:40),metres[i]);
                float wave=Mathf.Sin(t*Mathf.PI);
                heights[i]=Mathf.SmoothStep(start.y,end.y,t)+crest*wave*wave;
            }
        }

        public Vector2 At(float distance)
        {
            int i=Array.BinarySearch(metres,distance);
            if(i>=0) return points[i];
            i=Mathf.Clamp(~i,1,points.Length-1);
            return Vector2.Lerp(points[i-1],points[i],Mathf.InverseLerp(metres[i-1],metres[i],distance));
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Basin
    {
        public const float West=-1900, East=1900, South=-1650, North=1650;
        public static readonly Site[] Sites={
            new("Switchyard",0,0,0,"Nell","mail depot",3,true),
            new("Cinder",90,685,7,"Petra","fuel exchange",2),
            new("Longwave",-940,430,42,"Yuri","relay station"),
            new("Kiln Nine",-1360,-465,28,"Vera","quarry",0,true),
            new("Iron Market",1100,130,5,"Lev","rail bazaar",3,true),
            new("The Siphon",540,-930,-18,"Ilya","water works",3),
            new("Mercy Hill",-460,-1080,22,"Ada","field infirmary"),
            new("Floodgate",1260,1120,26,"Dima","hydroelectric dam",0,true),
            new("Northstar",-450,1270,56,"Sol","weather array"),
            new("Reed Port",1490,-840,-16,"Mara","marsh ferry",4)
        };
        public static readonly Vector3[] Nodes;
        public static readonly Road[] Roads;
        public static readonly Landmark[] Finds;
        public static Vector2 XZ(Vector3 p) => new(p.x,p.z);
        public static int NearestSite(Vector2 p)
        {
            int result=0;
            for(int i=1;i<Sites.Length;i++)
                if((Sites[i].pos-p).sqrMagnitude<(Sites[result].pos-p).sqrMagnitude) result=i;
            return result;
        }

        static Basin()
        {
            var nodes=new List<Vector3>();
            foreach(var site in Sites) nodes.Add(site.Center);
            nodes.AddRange(new Vector3[]{
                new(0,0,175),new(0,-2,-240),new(90,7,493),new(90,8,862), // 10–13
                new(-940,40,245),new(-940,42,630),new(-1360,29,-238),new(-1360,27,-699),
                new(1100,5,376),new(1100,5,-115),new(540,-16,-708),new(540,-18,-1165),
                new(-460,21,-856),new(-460,22,-1280),new(1260,26,862),new(1260,26,1326),
                new(-450,55,1030),new(-450,56,1440),new(1490,-16,-655),new(1490,-16,-1110),
                new(-510,18,-110),new(650,8,260),new(-555,32,575),new(520,17,907),
                new(585,-9,-355),new(-925,25,-730),
                new(1050,-18.5f,-760),new(1050,-19.35f,-1080) // Old ferry and the sunken post road
            });
            Nodes=nodes.ToArray();
            var lines=new List<Road>();
            void Link(string code,int a,int b,int kind,float rise=0,params Vector2[] via) =>
                lines.Add(new Road(code,a,b,kind,rise,via));
            void Town(int id,int north,int south,string code,int k=0)
            {
                Link(code,south,id,k);
                Link(code,id,north,k);
            }
            Town(0,10,11,"M1"); Town(1,13,12,"M1"); Town(2,15,14,"R4",1);
            Town(3,16,17,"R4",1); Town(4,18,19,"M2"); Town(5,20,21,"M1");
            Town(6,22,23,"A6",1); Town(7,25,24,"M2"); Town(8,27,26,"A8",1);
            Town(9,28,29,"R9",1);

            // Trunk, eastern bypass and northern ring.
            Link("M1",10,12,0,1,new(0,278),new(90,392));
            Link("M1",11,34,0,3,new(0,-368),new(245,-460),new(462,-355));
            Link("M1",34,20,0,1,new(585,-510),new(540,-590));
            Link("M2",19,28,0,3,new(1100,-287),new(1260,-440),new(1490,-495));
            Link("M2",18,24,0,5,new(1100,530),new(1260,710));
            Link("M2",24,33,0,4,new(1060,862),new(830,786),new(645,907));
            Link("M2",33,13,0,2,new(370,907),new(208,862));
            Link("M3",10,31,0,2,new(210,175),new(480,260));
            Link("M3",31,18,0,0,new(823,260),new(970,376));
            Link("A5",19,34,1,2,new(910,-115),new(769,-314));
            Link("A5",28,36,1,-1,new(1270,-655),new(1118,-760));
            Link("R9",29,21,1,-2,new(1490,-1240),new(1140,-1420),new(840,-1350),new(710,-1165));
            Link("A6",21,23,1,7,new(426,-1337),new(26,-1415),new(-240,-1280));
            Link("A6",22,11,1,4,new(-460,-685),new(-210,-544),new(-210,-349));
            Link("A8",13,26,1,7,new(44,1010),new(-138,1125),new(-285,1030));
            Link("A8",27,25,1,6,new(-275,1510),new(30,1430),new(425,1505),new(830,1288),new(1090,1400));
            Link("R4",27,15,1,6,new(-774,1440),new(-1035,1150),new(-857,876));
            Link("R4",14,16,1,4,new(-940,106),new(-1070,27),new(-1280,72),new(-1360,-75));
            Link("R4",17,35,1,-3,new(-1170,-699),new(-1090,-756));
            Link("R4",35,22,1,3,new(-770,-730),new(-640,-856));
            Link("A3",10,30,1,5,new(-181,175),new(-325,25));
            Link("A3",30,14,1,6,new(-708,-86),new(-765,146));
            Link("R7",12,32,1,6,new(-115,493),new(-292,671),new(-414,575));
            Link("R7",32,15,1,3,new(-698,575),new(-805,630));

            // Unmaintained cuts trade distance for grades, washouts and exposure.
            Link("T1",11,30,2,-4,new(-124,-190),new(-231,-242),new(-392,-126));
            Link("T2",30,32,2,11,new(-512,49),new(-633,180),new(-497,304),new(-466,425));
            Link("T3",32,26,2,5,new(-608,721),new(-488,820),new(-547,922));
            Link("T4",30,35,2,10,new(-542,-272),new(-655,-414),new(-852,-355),new(-1010,-538));
            Link("T5",16,30,2,6,new(-1140,-174),new(-930,-248),new(-747,-196));
            Link("T6",17,23,2,7,new(-1370,-927),new(-1184,-1207),new(-975,-1090),new(-786,-1280));
            Link("T7",22,20,2,-7,new(-222,-856),new(-16,-965),new(234,-863),new(372,-732));
            Link("T8",31,34,2,7,new(580,95),new(670,-99),new(582,-211));
            Link("T9",31,33,2,9,new(723,451),new(540,606),new(634,717));
            Link("T10",12,31,2,-6,new(289,494),new(418,366));
            Link("T11",33,25,2,11,new(506,1126),new(712,1210),new(922,1097),new(1077,1190));
            Link("T12",25,28,2,3,new(1540,1326),new(1660,978),new(1523,600),new(1685,265),new(1600,-144),new(1690,-350));
            Link("T13",15,16,2,13,new(-1166,674),new(-1417,532),new(-1540,248),new(-1457,38));
            Link("A5",36,20,1,-1,new(983,-760),new(819,-636),new(684,-708));
            Link("F0",36,37,2);
            Roads=lines.ToArray();

            // Surveyed by road code and station so caches move with the road.
            Landmark Cache(string name,int kind,int road,float portion,float side)
            {
                var r=Roads[road];
                float d=r.Length*portion;
                var t=(r.At(d+2)-r.At(d-2)).normalized;
                return new(name,r.At(d)+new Vector2(t.y,-t.x)*side,kind);
            }
            Finds=new[]{
                Cache("Parcel 14",0,20,.52f,27), Cache("Watch 03",1,27,.51f,-36),
                Cache("Saint Orla",3,40,.56f,30), Cache("Salt survey",5,30,.6f,-30),
                Cache("Coal train",0,36,.6f,31), Cache("Sleeper 8",2,34,.57f,-38),
                Cache("Bird blind",1,31,.44f,-32), Cache("Night shift",4,38,.45f,-26),
                Cache("Windowless",2,45,.55f,35), Cache("Crossing",0,46,.5f,-22),
                Cache("Jacket camp",4,49,.43f,27), Cache("Weather lab",5,50,.51f,-27),
                Cache("Last bell",3,35,.47f,32), Cache("Dry dock",2,29,.49f,-25),
                Cache("White flag",4,54,.48f,33), Cache("Watch 17",1,53,.37f,31),
                Cache("Amber car",0,23,.48f,-28), Cache("Unit six",5,51,.5f,27)
            };
        }

        public static (Road road,int index,float t,float distance) Nearest(Vector2 p)
        {
            var local=Landscape.Nearest(p);
            if(local.road!=null) return local;
            Road road=null;
            int index=0;
            float best=float.MaxValue, t=0;
            foreach(var r in Roads)
                for(int i=1;i<r.points.Length;i++)
                {
                    var a=r.points[i-1];
                    var dir=r.points[i]-a;
                    float u=Mathf.Clamp01(Vector2.Dot(p-a,dir)/dir.sqrMagnitude);
                    float sq=(p-(a+dir*u)).sqrMagnitude;
                    if(sq>=best) continue;
                    best=sq; road=r; index=i; t=u;
                }
            return (road,index,t,Mathf.Sqrt(best));
        }

        public static int KindAt(Vector2 p)
        {
            int i=NearestSite(p);
            var local=p-Sites[i].pos;
            if(Mathf.Abs(local.x)<50 && Mathf.Abs(local.y)<56) return 0;
            return Landscape.RoadKind(p);
        }
    }
}
