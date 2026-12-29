using UnityEngine;
using static Courier.TerminalDisplay;

namespace Courier
{
    internal sealed class Dashboard
    {
        static readonly Color Glass=new Color32(4,14,10,211);
        readonly Career run;
        Waybill Data=>run.Data;
        FootMode Foot=>run.Foot;
        HaulTrial Game=>run.Game;
        string Key(Bind key)=>Game.Keys.Name(key,HaulTrial.UsingPad);
        string Dispatch=>Key(HaulTrial.UsingPad?Bind.Cycle:Bind.Dispatch);
        int Readout=>HaulTrial.Options.readout;
        bool Compact=>Readout==2 || Readout==0 && Data.jobs>0 && !run.Stopped && !Foot.Walking;

        public Dashboard(Career career)=>run=career;

        static void Panel(float x,float y,float w,float h,Color color)
        {
            Bar(x,y,w,h,Glass);
            Bar(x,y,4,h,color);
        }

        static void Gauge(float x,float y,float w,float value,Color color)
        {
            Bar(x,y,w,6,Rule);
            Bar(x,y,w*Mathf.Clamp01(value),6,color);
        }

        void Header(TerminalDisplay t)
        {
            var day=Game.State.climate;
            bool cargo=Data.load!=null;
            if(!Compact)
            {
                Panel(25,23,299,40,Green);
                string time=run.ClockStopped?"11:17  echo":day.Clock+"  "+day.Description;
                t.Print(40,43,16,$"{time}   /   {Data.money} sc",Paper,278);
            }
            if(cargo)
            {
                var f=Data.load;
                bool express=f.kind==FreightClass.Express;
                Color tint=run.Aboard<f.count?Alarm:Amber;
                Panel(926,23,329,Compact?41:69,tint);
                if(!Compact) t.Print(941,43,17,f.title,tint,291);
                string last=express?(Data.timer>f.TimeLimit?"late":Freight.Clock(f.TimeLimit-Data.timer)):run.Payout+" sc";
                t.Print(941,Compact?43:71,16,$"{run.Aboard}/{f.count} aboard   {run.Condition:0}%   {last}",Paper,300);
            }
            if(run.Radio!="")
            {
                Panel(25,72,445,79,Dim);
                t.Text(41,90,15,run.Radio,45,Paper,21);
            }
            if(run.Message!="")
            {
                int width=Mathf.Clamp(45+run.Message.Length*10,290,570);
                Bar(625-width/2,23,width,42,Glass);
                t.Center(625,44,run.Message.Length>53?14:16,run.Message,Amber,width-12);
            }
        }

        void Instruments(TerminalDisplay t)
        {
            var state=Data.rig;
            Color fuel=state.fuel<7?Alarm:Green;
            float speed=run.Truck.linearVelocity.magnitude*3.6f;
            int gear=(int)Game.driver.currentGear;
            string letter=gear==1?"D":gear<0?"R":"N";
            if(Compact)
            {
                string left=Foot.Walking?"cab  "+Itinerary.Range(Vector2.Distance(run.Here,Basin.XZ(run.Truck.position))):
                    $"{speed:0} km/h  {(Game.driver.isStarted?letter:"off")}";
                Panel(25,643,303,53,fuel);
                t.Print(39,669,17,left+$"    {state.fuel:0.0} L",Paper,276);
                Gauge(40,688,274,state.fuel/run.Rig.Capacity,fuel);
                return;
            }
            Panel(25,573,287,123,fuel);
            if(Foot.Walking)
            {
                t.Print(42,600,17,"cab  "+Itinerary.Range(Vector2.Distance(run.Here,Basin.XZ(run.Truck.position))),Paper);
            }
            else
            {
                t.Print(40,599,26,$"{speed:000}",Paper);
                t.Print(98,603,14,"km/h",Dim);
                t.Print(149,600,23,Game.driver.isStarted?letter:"off",Game.driver.isStarted?Amber:Alarm);
            }
            string surface=run.Rig.Surface switch {0=>"road",1=>"gravel",2=>"trail",_=>"rough"};
            t.Print(202,602,15,surface,Paper,91,TextAnchor.MiddleRight);
            t.Print(42,636,15,$"fuel  {state.fuel:0.0} L",fuel);
            Gauge(175,632,118,state.fuel/run.Rig.Capacity,fuel);
            Color wear=state.condition<40?Alarm:Paper;
            t.Print(42,669,15,$"rig   {state.condition:0}%",wear);
            Gauge(175,665,118,state.condition*.01f,wear);
        }

        void Bearing(Vector2 p,Vector2 direction,Color color)
        {
            Vector2 forward=Basin.XZ(Game.chase.transform.forward);
            float angle=Vector2.SignedAngle(direction,forward)*Mathf.Deg2Rad;
            Vector2 arrow=new(Mathf.Sin(angle),-Mathf.Cos(angle));
            Vector2 side=new(-arrow.y,arrow.x);
            Line(p-arrow*14,p+arrow*14,5,color);
            Line(p+arrow*15,p+arrow*2+side*11,5,color);
            Line(p+arrow*15,p+arrow*2-side*11,5,color);
        }

        void Direction(TerminalDisplay t)
        {
            int destination=run.Destination;
            var route=run.Route;
            bool onSite=destination==run.Stop && destination>=0;
            if(destination!=Itinerary.None)
            {
                float x=Compact?837:431;
                Panel(x,620,418,76,Amber);
                var bearing=route.heading;
                float range=route.distance;
                string line=route.instruction;
                if(onSite) line=run.Stopped?"["+Dispatch+"] dispatch":"stop at the office";
                else if(destination==Itinerary.Point && range<26)
                    line=run.Data.fieldPin?run.MarkerHint:run.Recovering?"recover case on foot":
                        run.Crossing?Foot.Walking && run.CloseToPost?"["+Dispatch+"] collect letter":"walk to the green box":
                        run.SampleHint;
                else if(!Foot.Walking && Vector2.Dot(bearing.normalized,Basin.XZ(run.Truck.transform.forward))<-.52f)
                    line="turn around";
                if(onSite) t.Center(x+38,658,23,"+",Amber,48);
                else Bearing(new(x+38,658),bearing,Amber);
                t.Print(x+74,643,18,run.TargetName+"   "+Itinerary.Range(range),Paper,328);
                t.Print(x+74,672,16,line,Amber,322);
            }
            string prompt="";
            if(Foot.Hands.Holding) prompt=$"[{Key(Bind.Rotate)}] rotate   [{Key(Bind.Roll)}] roll   [{Key(Bind.Toggle)}] release";
            else if(Foot.Walking && Foot.Hands.CanAct) prompt=Foot.Hands.Prompt+"   ["+Key(Bind.Toggle)+"] lift";
            else if(run.Stop>=0 && !onSite && run.Stopped && (Data.jobs>0 || Data.load==null))
                prompt=$"[{Dispatch}] {Basin.Sites[run.Stop].name}  /  dispatch";
            else if(Data.load!=null && run.Missing>=0 && !run.Recovering)
                prompt=$"case B-{run.Missing+1} off deck   /   [{Key(Bind.Map)}] locate";
            if(prompt!="")
            {
                Bar(370,572,540,36,Glass);
                t.Center(640,590,16,prompt,Paper,530);
            }
        }

        void Signals(TerminalDisplay t)
        {
            if(run.InField)
            {
                var f=run.Fields[run.ClosestField];
                bool calm=run.Surge<.32f;
                var tint=calm?Green:Alarm;
                Panel(925,105,330,48,tint);
                string signal=Data.Own(Career.Shield)?"damped":calm?"lull":"surge";
                t.Print(942,124,16,"! "+f.Name+"   /   "+signal,tint,307);
                Gauge(942,139,293,run.Surge,tint);
            }
            int caller=run.Caller;
            bool showCaller=caller>=0 && (run.CanTalk || run.NearSafe<0 && (run.Nearby<0 ||
                (run.Calls[caller].pos-run.Here).sqrMagnitude<(Basin.Finds[run.Nearby].pos-run.Here).sqrMagnitude));
            if(run.NearVan>=0)
            {
                int id=run.NearVan;
                var call=run.recoveries[id];
                var v=Basin.XZ(call.van.Hook)-run.Here;
                string hint=!Data.Own(Career.Winch)?"needs a ground winch":Foot.Walking?"use winch from the cab":
                    !run.InLine(call)?"park on road by van":run.OnVan && run.Braced?"pulling clear":
                    !run.OnVan && !run.Stopped?"stop here":!run.Aiming(call) && !run.OnVan?"look at the tow eye":
                    $"hold [{Key(Bind.Handbrake)}] + [{Key(Bind.Winch)}]";
                Panel(925,163,330,71,Amber);
                Bearing(new(958,198),v,Amber);
                t.Print(994,186,16,call.name+$"   +{call.pay} sc",Paper,251);
                t.Print(994,213,hint.Length>25?13:15,hint,Amber,249);
            }
            else if(run.NearSafe>=0 && !showCaller)
            {
                int i=run.NearSafe;
                var safe=run.safes[i];
                var vector=safe.position-run.Here;
                string hint=run.Opened(i)?
                    !Foot.Walking?"["+Key(Bind.Vehicle)+"] collect on foot":Foot.Hands.Holding?"empty your hands":
                    vector.sqrMagnitude<16?"["+Dispatch+"] take pouch":"walk to the safe":
                    !Data.Own(Career.Winch)?"needs a ground winch":Foot.Walking?"use the winch from the cab":
                    run.OnDoor?"pulling the lock":run.CanHook()?"hold ["+Key(Bind.Winch)+"] pull door":
                    vector.sqrMagnitude<25?"back up to 5 m":vector.sqrMagnitude>484?"park within 22 m":
                    !run.Stopped?"stop to attach":"look at the red door";
                Panel(925,163,330,71,Amber);
                Bearing(new(958,198),vector,Amber);
                t.Print(994,186,16,safe.name+"   "+Itinerary.Range(vector.magnitude),Paper,251);
                t.Print(994,213,15,hint,Amber,249);
            }
            else if(run.Nearby>=0 && !showCaller)
            {
                var find=Basin.Finds[run.Nearby];
                var vector=find.pos-run.Here;
                Panel(925,163,330,71,Green);
                Bearing(new(958,198),vector,Green);
                t.Print(994,186,16,find.name+"  "+Itinerary.Range(vector.magnitude),Paper,251);
                string hint=vector.magnitude>5?"carrier signal":Foot.Walking?
                    Foot.Hands.Holding?"empty your hands":"["+Dispatch+"] search":"["+Key(Bind.Vehicle)+"] search on foot";
                t.Print(994,213,15,hint,Green,249);
            }
            else if(showCaller)
            {
                var c=run.Calls[caller];
                Panel(925,163,330,71,Amber);
                Bearing(new(958,198),c.pos-run.Here,Amber);
                t.Print(994,186,16,c.Title,Paper,251);
                t.Print(994,213,15,run.CanTalk?"["+Dispatch+"] talk":"flag  /  "+Itinerary.Range((c.pos-run.Here).magnitude),Amber);
            }
            if(run.Pulling || run.Heat>.01f)
            {
                Color c=run.Tripped?Alarm:Amber;
                Panel(945,516,310,61,c);
                string action=run.Tripped?"cooling":run.OnVan?$"van   /   {Data.extracted[run.NearVan]:0.0} of 8 m":
                    run.OnDoor?$"lock   /   {run.Strain:0%}":
                    run.Pulling?$"{run.Hitch}   /   {run.CableLength:0.0} m":"ready";
                t.Print(961,536,16,"winch   "+action,c);
                Gauge(961,558,276,run.OnDoor?run.Strain:run.Heat,c);
            }
        }

        void Hints(TerminalDisplay t)
        {
            Panel(945,592,310,104,Dim);
            t.Print(961,613,15,$"[{Dispatch}] dispatch   [{Key(Bind.Map)}] map",Paper,289);
            if(Foot.Walking)
                t.Print(961,644,15,$"[{Key(Bind.Vehicle)}] enter   [{Key(Bind.Toggle)}] lift",Paper,289);
            else if(Data.Own(Career.Winch))
                t.Print(961,644,15,$"[{Key(Bind.Vehicle)}] exit   [{Key(Bind.Winch)}] winch",Paper,289);
            else
                t.Print(961,644,15,$"[{Key(Bind.Vehicle)}] exit   [{Key(Bind.Journal)}] handbook",Paper,289);
            string message;
            if(run.Truck.transform.up.y<.55f || Data.rig.fuel<=0) message=$"[{Key(Bind.Reset)}] call for recovery";
            else if(Foot.Walking && Data.Own(Career.CameraKit) && !Foot.Hands.Holding) message=$"hold [{Key(Bind.Rotate)}] camera";
            else if(Foot.Walking) message=$"[{Key(Bind.Journal)}] field notes";
            else if(!Game.driver.isStarted) message=$"[{Dispatch}] service  /  ignition";
            else if(Data.jobs==0 && Data.rig.metres<300) message=$"[{Key(Bind.Gas)}] drive   [{Key(Bind.Brake)}] brake";
            else if((int)Game.driver.currentGear!=1 || run.Stopped) message=$"[{Key(Bind.Downshift)} / {Key(Bind.Upshift)}] gears";
            else message=$"grip {run.Rig.Grip*100:0}%   {run.Rig.BurnPerMinute:0.0} L/min";
            t.Print(961,674,15,message,Green,285);
        }

        public void Draw(TerminalDisplay t)
        {
            if(Readout==3) return;
            Header(t);
            Instruments(t);
            Direction(t);
            Signals(t);
            run.PumpDisplay(t);
            if(!Compact) Hints(t);
        }
    }
}
