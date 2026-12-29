using System.Collections.Generic;
using UnityEngine;
using static Courier.TerminalDisplay;
using static Courier.MenuInput;

namespace Courier
{
    // Relief, roads and the highlighted route share the same geographic transform.
    // Rasterize only when the route changes. Text remains sharp at every zoom.
    internal sealed class BasinChart
    {
        const int W=950,H=825;
        static readonly Rect Chart=new(46,83,735,557), Mode=new(808,539,414,40),
            Reset=new(808,588,211,40), Fuel=new(1026,588,196,40);
        static readonly Rect Compare=new(671,24,236,42);
        static readonly MenuStrip Stops=new(808,132,414,33,dy:35);
        static readonly Color32 Highway=new(210,228,181,255), Gravel=new(145,185,150,255), Trail=new(116,147,116,255);
        readonly Career run;
        readonly List<(Vector2 point,string icon,string name,Color color,int caseId)> markers=new();
        readonly Color32[] pixels=new Color32[W*H];
        Color32[] ground;
        Texture2D sheet;
        Vector2 centre, previous, pointer;
        readonly RouteProfile profile=new();
        bool dragging, comparing;
        float zoom=1, litres;
        float Scale=>.162f*zoom;
        int focus;
        Waybill Data=>run.Data;
        Vector2 ScreenPoint(Vector2 p)=>Chart.center+Vector2.Scale(p-centre,new(Scale,-Scale));
        Vector2 WorldPoint(Vector2 p)=>centre+Vector2.Scale(p-Chart.center,new(1/Scale,-1/Scale));

        internal BasinChart(Career career)=>run=career;
        internal void Dispose()
        {
            profile.Dispose();
            if(sheet) Object.Destroy(sheet);
        }

        internal void Enter()
        {
            run.Inspect();
            focus=run.Destination>=0?run.Destination:Basin.NearestSite(run.Here);
            centre=Vector2.zero;
            zoom=1;
            dragging=comparing=false;
            if(!sheet) Bake();
            IndexMarkers();
            Paint();
        }

        // The world is paused here. Draw and select from the same set of
        // discovered locations, so a mouse or pad can't reveal hidden sites.
        void IndexMarkers()
        {
            markers.Clear();
            for(int i=0;i<run.Fields.Length;i++)
            {
                var p=Basin.XZ(run.Fields[i].point);
                if((Data.encounters & 1<<i)!=0 || Data.Own(Career.Scanner) && Vector2.Distance(p,run.Here)<=360)
                    markers.Add((p,"!",run.Fields[i].Name,Alarm,0));
            }
            if(Data.Own(Career.CameraKit))
                for(int i=0;i<Career.Sightings;i++)
                    if(!run.HasPrint(Career.FirstNight+i))
                        markers.Add((run.lookouts[i],"?",Career.NightName(i),Bright,0));
            if(Data.Own(Career.Winch))
            {
                for(int i=0;i<Career.RescueCount;i++)
                    if(!Data.Freed(i))
                    {
                        var call=run.recoveries[i];
                        markers.Add((call.parking,"W",call.name,Amber,0));
                    }
                for(int i=0;i<Career.SafeCount;i++)
                    if(!run.Cleared(i))
                    {
                        var safe=run.safes[i];
                        markers.Add((safe.position,"S",safe.name,run.Opened(i)?Bright:Amber,0));
                    }
            }
            for(int i=0;i<Basin.Finds.Length;i++)
            {
                var find=Basin.Finds[i];
                if(Data.Found(i) || (Data.rumours & 1<<i)!=0 || Vector2.Distance(find.pos,run.Here)<=run.CacheRange)
                    markers.Add((find.pos,Data.Found(i)?"":"*",find.name,Bright,0));
            }
            for(int i=0;i<(Data.load?.count??0);i++)
                if(!run.AboardNow(i))
                    markers.Add((Basin.XZ(run.Game.crates[i].position),"+","case B-"+(i+1),Alarm,i+1));
        }

        bool SelectMarker(Vector2 cursor)
        {
            float best=13*13;
            int index=-1;
            for(int i=0;i<markers.Count;i++)
            {
                var p=ScreenPoint(markers[i].point);
                float sq=(p-cursor).sqrMagnitude;
                if(!Inside(p,10) || sq>best) continue;
                best=sq;
                index=i;
            }
            if(index<0) return false;
            var mark=markers[index];
            run.PinPoint(mark.point,mark.name,mark.caseId);
            Paint();
            return true;
        }

        void Bake()
        {
            sheet=new Texture2D(W,H,TextureFormat.RGBA32,false)
                {name="District relief",wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
            // Eight-metre hillshade. Darker southern faces, ten-metre contours.
            float[] last=new float[(W+1)/2];
            var marsh=new Color32(28,73,81,255);
            var low=new Color32(18,45,36,255);
            var high=new Color32(72,91,59,255);
            for(int y=0;y<H;y+=2)
            {
                float west=0;
                for(int x=0;x<W;x+=2)
                {
                    float h=Landscape.Height(Basin.West+x*4,Basin.South+y*4);
                    float south=last[x/2];
                    float grade=Mathf.Clamp((west+south-2*h)*.042f,-.29f,.31f);
                    var baseColor=Color32.Lerp(low,high,Mathf.InverseLerp(-25,92,h)+grade);
                    bool contour=Mathf.FloorToInt(west*.1f)!=Mathf.FloorToInt(h*.1f) ||
                                 Mathf.FloorToInt(south*.1f)!=Mathf.FloorToInt(h*.1f);
                    if(h< -19.32f && x>635 && y<285) baseColor=marsh;
                    else if(contour) baseColor=Color32.Lerp(baseColor,Gravel,.18f);
                    for(int j=0;j<2 && y+j<H;j++)
                    for(int i=0;i<2;i++)
                    {
                        bool grid=(x+i+25)%125==0 || (y+j+25)%125==0;
                        pixels[(y+j)*W+x+i]=grid?Color32.Lerp(baseColor,Gravel,.28f):baseColor;
                    }
                    west=last[x/2]=h;
                }
            }
            for(int kind=2;kind>=0;kind--)
            foreach(var road in Basin.Roads)
            {
                if(road.kind!=kind) continue;
                for(int i=1;i<road.points.Length;i++)
                {
                    if(kind==2 && ((int)(road.metres[i]/21)&1)!=0) continue;
                    Stroke(road.points[i-1],road.points[i],kind==0?2:1,kind==0?Highway:kind==1?Gravel:Trail);
                }
            }
            ground=(Color32[])pixels.Clone();
        }

        void Stroke(Vector2 a,Vector2 b,int radius,Color32 color)
        {
            var delta=b-a;
            int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude*.34f));
            for(int n=0;n<=steps;n++)
            {
                var p=a+delta*(n/(float)steps);
                int x=Mathf.RoundToInt((p.x-Basin.West)*.25f), y=Mathf.RoundToInt((p.y-Basin.South)*.25f);
                for(int j=-radius;j<=radius;j++)
                for(int i=-radius;i<=radius;i++)
                    if(i*i+j*j<=radius*radius+1 && x+i>=0 && x+i<W && y+j>=0 && y+j<H)
                        pixels[x+i+(y+j)*W]=color;
            }
        }

        void Paint()
        {
            litres=run.Rig.Estimate(run.Route);
            ground.CopyTo(pixels,0);
            if(comparing)
            {
                profile.Update(run,litres);
                var other=profile.alternate.path;
                for(int i=1;i<other.Count;i++) Stroke(other[i-1],other[i],4,Ink);
                for(int i=1;i<other.Count;i++) Stroke(other[i-1],other[i],2,RouteProfile.Other);
            }
            var route=run.Route.path;
            for(int i=1;i<route.Count;i++) Stroke(route[i-1],route[i],4,Ink);
            for(int i=1;i<route.Count;i++) Stroke(route[i-1],route[i],2,Amber);
            sheet.SetPixels32(pixels);
            sheet.Apply(false);
        }

        void Set(int id)
        {
            run.Pin(id);
            focus=id<0?Mathf.Max(0,run.Destination):id;
            Paint();
        }

        void Zoom(float factor,Vector2 point)
        {
            var before=WorldPoint(point);
            zoom=Mathf.Clamp(zoom*factor,1,5);
            centre+=before-WorldPoint(point);
        }

        public bool Tick(MenuInput nav)
        {
            pointer=nav.pointer;
            int step=Pressed(nav.keyboard?.downArrowKey) || Pressed(nav.pad?.dpad.down) || Pressed(nav.pad?.leftStick.down)?1:
                Pressed(nav.keyboard?.upArrowKey) || Pressed(nav.pad?.dpad.up) || Pressed(nav.pad?.leftStick.up)?-1:0;
            if(Pressed(nav.keyboard?.pKey) || Pressed(nav.pad?.dpad.right) ||
                nav.click && Compare.Contains(pointer) || comparing && nav.accept)
            {
                comparing=!comparing;
                Paint();
                return true;
            }
            if(step!=0)
            {
                if(comparing) { comparing=false; Paint(); }
                focus=Cycle(focus,step,Basin.Sites.Length);
                if(zoom>1.1f) centre=Basin.Sites[focus].pos;
            }
            int row=comparing?-1:Stops.Hit(pointer,Basin.Sites.Length);
            if(nav.moved && row>=0) focus=row;
            bool selected=true;
            if(nav.accept || nav.click && row>=0) Set(focus);
            else if(Pressed(nav.keyboard?.fKey) || Pressed(nav.pad?.rightStickButton) || nav.click && Fuel.Contains(pointer))
            {
                Set(run.NearestPump());
                zoom=1;
                centre=Vector2.zero;
            }
            else if(Chart.Contains(pointer) && Pressed(UnityEngine.InputSystem.Mouse.current?.rightButton) ||
                Pressed(nav.keyboard?.gKey) || Pressed(nav.pad?.selectButton))
            {
                bool mouse=Pressed(UnityEngine.InputSystem.Mouse.current?.rightButton);
                if(!mouse && SelectMarker(Chart.center)) return true;
                Vector2 mark=mouse?WorldPoint(pointer):centre;
                run.PinPoint(mark,"field marker");
                Paint();
            }
            else if(Pressed(nav.keyboard?.rKey) || Pressed(nav.pad?.buttonWest) || nav.click && Mode.Contains(pointer))
            {
                Data.shortest=!Data.shortest;
                run.AdjustRoute();
                Paint();
            }
            else if(Pressed(nav.keyboard?.homeKey) || Pressed(nav.pad?.buttonNorth) || nav.click && Reset.Contains(pointer))
            {
                Set(-1);
                centre=Vector2.zero;
                zoom=1;
            }
            else if(nav.click && Chart.Contains(pointer))
            {
                if(SelectMarker(pointer)) return true;
                for(int n=0;n<Basin.Sites.Length;n++)
                {
                    var p=ScreenPoint(Basin.Sites[n].pos);
                    if(!Inside(p,9)) continue;
                    if((p-pointer).sqrMagnitude<=14*14 || OfficeLabel(p,Basin.Sites[n].name).Contains(pointer))
                    {
                        Set(n);
                        return true;
                    }
                }
                dragging=true;
                previous=pointer;
            }
            else selected=false;
            if(!nav.held) dragging=false;
            if(dragging)
            {
                centre+=WorldPoint(previous)-WorldPoint(pointer);
                previous=pointer;
            }
            if(nav.scroll!=0 && Chart.Contains(pointer)) Zoom(nav.scroll>0?1.28f:1/1.28f,pointer);
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            Vector2 pan=Vector2.zero;
            if(nav.keyboard is {} keys)
            {
                pan.x=keys.dKey.ReadValue()-keys.aKey.ReadValue();
                pan.y=keys.wKey.ReadValue()-keys.sKey.ReadValue();
                centre+=pan.normalized*(dt*370/Scale);
            }
            if(nav.pad!=null)
            {
                float delta=nav.pad.rightTrigger.ReadValue()-nav.pad.leftTrigger.ReadValue();
                if(delta!=0) Zoom(Mathf.Exp(delta*dt*1.7f),Chart.center);
                centre+=nav.pad.rightStick.ReadValue()*(dt*370/Scale);
            }
            if(Pressed(nav.keyboard?.equalsKey) || Pressed(nav.keyboard?.minusKey))
            {
                Zoom(Pressed(nav.keyboard?.equalsKey)?1.5f:1/1.5f,Chart.center);
                selected=true;
            }
            centre.x=Mathf.Clamp(centre.x,Basin.West,Basin.East);
            centre.y=Mathf.Clamp(centre.y,Basin.South,Basin.North);
            if(zoom==1) centre=Vector2.zero;
            return selected || step!=0 || pan.sqrMagnitude>0 && (nav.horizontal!=0 || nav.vertical!=0);
        }

        static Rect OfficeLabel(Vector2 p,string name)
        {
            int w=name.Length*9+16;
            float x=Mathf.Clamp(p.x,Chart.x+w/2,Chart.xMax-w/2);
            float y=p.y<Chart.y+36?p.y+23:p.y-23;
            return new Rect(x-w/2,y-11,w,22);
        }
        static bool Inside(Vector2 p,float r)=>p.x>=Chart.x+r && p.x<Chart.xMax-r && p.y>=Chart.y+r && p.y<Chart.yMax-r;
        static void Cross(Vector2 p,Color c)
        {
            Bar(p.x-9,p.y-3,18,6,Ink);
            Bar(p.x-3,p.y-9,6,18,Ink);
            Bar(p.x-8,p.y-1.6f,16,3.2f,c);
            Bar(p.x-1.6f,p.y-8,3.2f,16,c);
        }

        void RoadNumbers(TerminalDisplay t)
        {
            // At detail zoom the road codes can be read without obscuring
            // the routing line. Shift shields away from station names.
            foreach(var r in Basin.Roads)
            {
                if(r.Length<265) continue;
                var p=ScreenPoint(r.At(r.Length*.52f));
                if(!Inside(p,25)) continue;
                bool clear=true;
                foreach(var site in Basin.Sites)
                {
                    var delta=p-ScreenPoint(site.pos);
                    if(Mathf.Abs(delta.x)<74 && Mathf.Abs(delta.y+10)<38) { clear=false; break; }
                }
                if(!clear) continue;
                foreach(var mark in markers)
                {
                    var delta=p-ScreenPoint(mark.point);
                    if(Mathf.Abs(delta.x)<56 && Mathf.Abs(delta.y+6)<29) { clear=false; break; }
                }
                if(!clear) continue;
                int w=r.code.Length==2?29:38;
                Bar(p.x-w/2,p.y-10,w,20,Ink);
                t.Center(p.x,p.y,14,r.code,r.kind==0?Paper:r.kind==1?Green:Amber,w);
            }
        }

        void Terrain(TerminalDisplay t)
        {
            var tl=ScreenPoint(new(Basin.West,Basin.North));
            var br=ScreenPoint(new(Basin.East,Basin.South));
            float left=Mathf.Max(tl.x,Chart.x), top=Mathf.Max(tl.y,Chart.y);
            float right=Mathf.Min(br.x,Chart.xMax), bottom=Mathf.Min(br.y,Chart.yMax);
            GUI.color=Color.white;
            GUI.DrawTextureWithTexCoords(Rect.MinMaxRect(left,top,right,bottom),sheet,
                Rect.MinMaxRect((left-tl.x)/(br.x-tl.x),(br.y-bottom)/(br.y-tl.y),
                    (right-tl.x)/(br.x-tl.x),(br.y-top)/(br.y-tl.y)));
            if(zoom>=1.7f) RoadNumbers(t);
            foreach(var mark in markers)
            {
                var p=ScreenPoint(mark.point);
                if(!Inside(p,10)) continue;
                if(mark.caseId!=0) { Cross(p,Alarm); continue; }
                Bar(p.x-8,p.y-9,16,18,Ink);
                if(mark.icon=="") Bar(p.x-3,p.y-3,6,6,Dim);
                else t.Center(p.x,p.y+(mark.icon=="*"?3:1),18,mark.icon,mark.color,24);
                if(zoom>=2 && Inside(p,83)) t.Center(p.x,p.y-16,14,mark.name,Paper);
            }
            for(int i=0;i<Basin.Sites.Length;i++)
            {
                var site=Basin.Sites[i];
                var p=ScreenPoint(site.pos);
                if(!Inside(p,9)) continue;
                Color c=run.Destination==i?Amber:i==focus?Bright:Paper;
                var label=OfficeLabel(p,site.name);
                Fill(label,Ink);
                t.Center(label.center.x,label.center.y,15,site.name,c,label.width);
                int r=i==focus?9:7;
                Bar(p.x-r,p.y-r,r*2,r*2,Ink);
                Bar(p.x-r+2,p.y-r+2,r*2-4,r*2-4,c);
                if(!Data.Visited(i)) Bar(p.x-3,p.y-3,6,6,Ink);
            }
            if(run.Destination==Itinerary.Point)
            {
                var pin=ScreenPoint(run.Route.goal);
                if(Inside(pin,14))
                {
                    Cross(pin,Amber);
                    if(Inside(pin,78))
                    {
                        Bar(pin.x-79,pin.y+11,158,24,Ink);
                        t.Center(pin.x,pin.y+23,15,run.TargetName,Amber,156);
                    }
                }
            }
            if(zoom>1) Cross(Chart.center,Dim);
            if(run.Foot.Walking)
            {
                var truck=ScreenPoint(Basin.XZ(run.Truck.position));
                if(Inside(truck,9)) Cross(truck,Paper);
            }
            var player=ScreenPoint(run.Here);
            if(Inside(player,14))
            {
                var view=run.Foot.Walking?run.Game.chase.transform:run.Truck.transform;
                var dir=Vector2.Scale(Basin.XZ(view.forward).normalized,new(1,-1));
                var side=new Vector2(-dir.y,dir.x);
                for(int i=-1;i<=1;i+=2)
                {
                    var tail=player-dir*9+side*(i*9);
                    Line(tail,player+dir*12,9,Ink);
                    Line(tail,player+dir*12,5,new Color32(94,238,247,255));
                }
            }
            t.Center(68,122,17,"N",Paper,32);
            Bar(66,141,4,25,Paper);
            float scale=zoom>2?100:500;
            float line=Scale*scale;
            Bar(65,604,line+16,34,Ink);
            Bar(73,629,line,3,Paper);
            t.Print(73,614,13,scale+" m",Paper);
        }

        void Offices(TerminalDisplay t)
        {
            t.Print(817,103,15,"SERVICE POINT",Green);
            t.Print(1007,103,15,"FUEL   GARAGE",Green,210,TextAnchor.MiddleRight);
            for(int i=0;i<Basin.Sites.Length;i++)
            {
                var s=Basin.Sites[i];
                var r=Stops[i];
                bool selected=focus==i;
                if(selected) Fill(r,Bright);
                else if(run.Destination==i) Fill(r,Highlight);
                var c=selected?Ink:run.Destination==i?Amber:Data.Visited(i)?Paper:Dim;
                t.Print(r.x+9,r.center.y,17,(run.Destination==i?"> ":"  ")+s.name,c,247);
                int price=Data.FuelPrice(i);
                t.Center(1111,r.center.y,15,price>0?price+" sc":"-",c,80);
                t.Center(1185,r.center.y,15,Data.Workshop(i)?"yes":"-",c,60);
            }
        }

        public void Draw(TerminalDisplay t)
        {
            Frame(Chart);
            Terrain(t);
            Fill(Compare,Compare.Contains(pointer)?Rule:Highlight);
            string button=(HaulTrial.UsingPad?"[d-pad >] ":"[p] ")+(comparing?"offices":"route profile");
            t.Center(Compare.center.x,Compare.center.y,15,button,comparing?Amber:Bright,Compare.width);
            if(comparing) profile.Draw(t);
            else Offices(t);
            string destination=run.Destination==Itinerary.None?"free roam":run.TargetName+"   /   "+Itinerary.Range(run.Route.distance);
            t.Print(810,496,18,destination,Amber,427);
            string tank=$"tank {Data.rig.fuel:0.0} L"+(Data.reserve>0?$"  + {Data.reserve} L":"");
            t.Print(810,521,15,$"est. {litres:0.0} L   /   "+tank,litres>Data.rig.fuel?Alarm:Paper,417);
            Fill(Fuel,Fuel.Contains(pointer)?Rule:Highlight);
            Fill(Mode,Mode.Contains(pointer)?Rule:Highlight);
            Fill(Reset,Reset.Contains(pointer)?Rule:Highlight);
            t.Center(Mode.center.x,Mode.center.y,16,(HaulTrial.UsingPad?"[x] ":"[r] ")+(Data.shortest?"shortest  /  use main roads":"main roads  /  use shortest"),Paper,414);
            t.Center(Reset.center.x,Reset.center.y,16,(HaulTrial.UsingPad?"[y]":"[home]")+" follow job",Paper,204);
            t.Center(Fuel.center.x,Fuel.center.y,16,(HaulTrial.UsingPad?"[r3]":"[f]")+" nearest pump",Paper,188);
            string first=comparing?"offices":"pin";
            t.Print(48,674,15,HaulTrial.UsingPad?"[a] "+first+"   [rs] pan   [triggers] zoom   [select] mark":"[enter] "+first+"   [wasd / drag] pan   [wheel] zoom   [rmb / g] mark",Green,725);
            t.Print(808,674,14,"+ case  ! drift  * post"+(Data.Own(Career.Winch)?"  S safe  W tow":"")+(Data.Own(Career.CameraKit)?"  ? night":""),Paper,430);
        }
    }
}
