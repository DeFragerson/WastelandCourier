using UnityEngine;
using static Courier.TerminalDisplay;

namespace Courier
{
    // Compare two plans for the same load, without changing the selected route.
    // Sample once when the waybill, pin or route preference changes.
    sealed class RouteProfile
    {
        internal readonly Itinerary alternate=new();
        internal static readonly Color32 Other=new(111,204,217,255);
        static readonly Color32 Gravel=new(223,173,81,255), Rough=new(239,115,73,255);
        const int Width=206, Height=55;
        readonly Color32[] pixels=new Color32[Width*Height];
        readonly string[,] values=new string[2,5];
        readonly string[] labels={"distance","est. diesel","ascent","steepest grade","trail or rough"};
        Texture2D chart;
        string range, roads;
        bool direct, empty;

        internal void Dispose() { if(chart) Object.Destroy(chart); }

        internal void Update(Career run,float fuel)
        {
            var trip=run.Route;
            direct=trip.direct;
            empty=trip.path.Count<2 || trip.distance<1;
            alternate.Plan(empty?Itinerary.None:trip.destination,!direct,trip.goal);
            if(empty) return;
            alternate.Follow(run.Here);
            Read(trip,fuel,true);
            Read(alternate,run.Rig.Estimate(alternate),false);
        }

        void Read(Itinerary trip,float fuel,bool draw)
        {
            var path=trip.path;
            float start=Landscape.Height(path[0].x,path[0].y);
            float low=start, high=start, last=start, climb=0, grade=0, rough=0, distance=0;
            string code="";
            if(draw) roads="";
            for(int i=1;i<path.Count;i++)
            {
                Vector2 a=path[i-1], b=path[i];
                float step=Vector2.Distance(a,b);
                if(step<.01f) continue;
                distance+=step;
                float height=Landscape.Height(b.x,b.y);
                low=Mathf.Min(low,height);
                high=Mathf.Max(high,height);
                climb+=Mathf.Max(0,height-last);
                if(step>=2) grade=Mathf.Max(grade,Mathf.Abs(height-last)/step);
                last=height;
                var middle=(a+b)*.5f;
                if(Basin.KindAt(middle)>=2) rough+=step;
                if(!draw) continue;
                var near=Basin.Nearest(middle);
                string name=near.distance>12?"field":near.road.code;
                if(code==name) continue;
                if(code!="") roads+="  >  ";
                roads+=name;
                code=name;
            }
            int row=trip.direct?1:0;
            values[row,0]=Itinerary.Range(trip.distance);
            values[row,1]=$"{fuel:0.0} L";
            values[row,2]=$"+{climb:0} m";
            values[row,3]=$"{grade*100:0.0}%";
            values[row,4]=Itinerary.Range(rough);
            if(!draw) return;

            range=$"{low:0} to {high:0} m";
            float before=0;
            int edge=1;
            for(int x=0;x<Width;x++)
            {
                float cursor=x*distance/(Width-1);
                float span=Vector2.Distance(path[edge-1],path[edge]);
                while(edge<path.Count-1 && before+span<cursor)
                {
                    before+=span;
                    edge++;
                    span=Vector2.Distance(path[edge-1],path[edge]);
                }
                var p=Vector2.Lerp(path[edge-1],path[edge],span>0?(cursor-before)/span:0);
                float h=Landscape.Height(p.x,p.y);
                int y=Mathf.Clamp(4+Mathf.RoundToInt(46*(h-low)/Mathf.Max(8,high-low)),2,Height-1);
                Color32 tint=Basin.KindAt(p) switch {0=>Bright,1=>Gravel,_=>Rough};
                for(int j=0;j<Height;j++)
                {
                    bool grid=j%13==0 || x%41==0;
                    pixels[x+Width*j]=j>y?(grid?new Color32(29,54,45,255):new Color32(5,19,15,255)):
                        j>=y-1?tint:Color32.Lerp(new Color32(4,19,16,255),tint,grid?.38f:.24f);
                }
            }
            if(!chart) chart=new Texture2D(Width,Height,TextureFormat.RGBA32,false)
                {name="Route profile",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            chart.SetPixels32(pixels);
            chart.Apply(false);
        }

        internal void Draw(TerminalDisplay t)
        {
            if(empty)
            {
                t.Print(815,122,18,"route profile",Bright);
                t.Text(815,177,17,"Pin another stop or mark a point on the map to compare the two routes.\n\nUse up or down for the list of offices.",38,Paper);
                return;
            }
            t.Print(810,104,15,"ELEVATION   /   "+(direct?"SHORTEST":"MAIN ROADS"),Amber,260);
            t.Print(1048,104,15,range,Paper,174,TextAnchor.MiddleRight);
            Fill(new(810,126,412,110),Color.white,chart);
            t.Print(812,254,14,"road",Bright);
            t.Print(887,254,14,"gravel",Gravel);
            t.Print(978,254,14,"trail / rough",Rough);
            t.Print(810,291,15,"ROAD BOOK",Green);
            t.Center(1040,291,15,"main",direct?Other:Amber);
            t.Center(1162,291,15,"shortest",direct?Amber:Other);
            Bar(810,306,412,1,Rule);
            for(int j=0;j<labels.Length;j++)
            {
                float y=323+25*j;
                t.Print(810,y,16,labels[j],Paper,176);
                for(int r=0;r<2;r++)
                    t.Center(1040+r*122,y,16,values[r,j],direct==(r==1)?Amber:Other,118);
            }
            string codes=roads.Length>85?roads[..81]+" ...":roads;
            t.Text(810,453,14,codes,46,Amber,18);
        }
    }
}
