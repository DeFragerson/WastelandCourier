using System;
using System.Collections.Generic;
using UnityEngine;
using static Courier.MenuInput;
using static Courier.TerminalDisplay;

namespace Courier
{
    // Rebuild the board only when it changes. The line editor, pointer and
    // controller all invoke the same transaction on the selected notice.
    internal sealed partial class DispatchDesk
    {
        enum Tab { Freight, Service, Workshop, Commissions, Record, Trade, Works, Paint }
        readonly struct Entry
        {
            public readonly string title, amount, type, body, detail, action;
            public readonly Func<bool> run;
            public readonly bool confirm;
            public Entry(string title,string amount,string type,string body,string detail,string action,Func<bool> run,bool confirm)
                => (this.title,this.amount,this.type,this.body,this.detail,this.action,this.run,this.confirm)=
                    (title,amount,type,body,detail,action,run,confirm);
        }

        static readonly MenuStrip Tabs=new(48,102,140,44,dx:149);
        static readonly MenuStrip Rows=new(48,194,510,32,dy:34);
        static readonly Rect Done=new(1102,39,127,38), Send=new(621,535,587,54);
        static readonly Rect Yes=new(650,402,213,45), No=new(420,402,213,45);
        static readonly string[] Names={"freight","service","workshop","commissions","record","trade","works","paint"};
        readonly List<Entry> items=new();
        readonly Career run;
        Waybill Data=>run.Data;
        Tab page;
        int focus, hover, rowHover=-1, due;
        string pickupHint;
        bool confirm, agree, mouse, compare;
        Freight receipt;
        public bool Preview { get; private set; }
        float angle, oldFov;
        Pose oldView;
        int Paint=>page==Tab.Paint?focus:Data.paint;
        string InspectKey=>HaulTrial.UsingPad?"lt":"p";
        Vector2 pointer;
        string Key(Bind key)=>run.Game.Keys.Name(key,HaulTrial.UsingPad);
        string Dispatch=>Key(HaulTrial.UsingPad?Bind.Cycle:Bind.Dispatch);
        string Stop(int id)=>Basin.Sites[id].name;
        string Money(int amount)=>amount+" sc";
        string Manual=>Data.manualNext?"by hand +25%":"auto load";
        public DispatchDesk(Career career) => run=career;

        internal void Enter(bool recovery)
        {
            run.Inspect();
            mouse=confirm=agree=false;
            receipt=null;
            hover=-1;
            Select(recovery?Tab.Service:Tab.Freight);
            if(recovery) { focus=items.Count-1; confirm=true; }
        }

        void Select(Tab tab)
        {
            focus=0;
            rowHover=-1;
            page=tab;
            Refresh();
        }

        void Refresh()
        {
            due=run.Due();
            pickupHint="";
            if(page==Tab.Freight && run.Stop>=0 && Data.load==null && Data.Rank>0)
                foreach(int id in PublicWorks.Sites)
                    if(Data.WorkStage(id)<2 && PublicWorks.Shipment(id,Data.WorkStage(id)).from==run.Stop)
                        pickupHint="works   /   pickup here for "+Stop(id)+"   /   "+PublicWorks.Benefit(id);
            items.Clear();
            switch(page)
            {
                case Tab.Freight: FreightPage(); break;
                case Tab.Service: ServicePage(); break;
                case Tab.Workshop: GaragePage(); break;
                case Tab.Commissions: AwardsPage(); break;
                case Tab.Record: LogPage(); break;
                case Tab.Works: WorksPage(); break;
                case Tab.Trade: TradePage(); break;
                case Tab.Paint: PaintPage(); break;
            }
            focus=Mathf.Min(focus,items.Count-1);
        }

        void Add(string title,string amount,string type,string body,string detail="",string action="",Func<bool> execute=null,bool prompt=false)
            =>items.Add(new Entry(title,amount,type,body,detail,action,execute,prompt));

        void Offer(Freight f)
        {
            string route=Stop(f.from)+"  >  "+Stop(f.to)+"   /   "+Itinerary.Range(f.length);
            string type=f.story?$"THE LINE   /   {Data.chapter+1:00}   /   ":f.task==FieldTask.Crossing?"11:17   /   ":f.Steps>0?"FIELD   /   ":"LOCAL   /   ";
            string method=f.task==FieldTask.Salvage?"collect by hand":Manual;
            float litres=run.Departure(f,out var advice);
            string stage=f.Steps>0?" to first stop":"";
            string cases=$"{f.count} case{(f.count==1?"":"s")}  /  {f.Weight} kg  /  {method}  /  ~{litres:0.0} L{stage}";
            string note=advice!=""?advice:f.task switch {
                FieldTask.Relay=>"stamp at "+Stop(f.first)+" and "+Stop(f.second),
                FieldTask.Sample=>"hold under 14 km/h for 4 s in each drift",
                FieldTask.Salvage=>"collect at "+Basin.Finds[f.first].name+" before delivery",
                FieldTask.Crossing=>"A ferry ticket holds the crossing open until you leave.",
                _=>run.SupplyTip()
            };
            Add((f.story || f.task==FieldTask.Crossing?"* ":f.Steps>0?"+ ":"  ")+f.title,Money(f.pay),type+route,f.brief,
                cases+"\n"+f.Clause+"\n"+note,"take job   /   "+Stop(f.to),()=>run.Take(f));
        }

        void FreightPage()
        {
            if(run.Caller>=0)
            {
                var call=run.Calls[run.Caller];
                Add("+ "+call.Title,call.Deal,"ROADSIDE CALL",call.Offer,
                    run.CanTalk?"talking in person":"Get out and walk up to the flag with empty hands.",call.Action,run.Answer);
            }
            void Letter()
            {
                if(Data.letterTo<0) return;
                Add("letter for "+Stop(Data.letterTo),"100 sc","LAST MILE","A letter tucked under the visor. Come to a stop by the office at "+Stop(Data.letterTo)+" to hand it over.",
                    "This delivery takes no space in the bed.","pin on map",()=>{run.Pin(Data.letterTo);return true;});
            }
            if(Data.load is Freight f)
            {
                bool claim=run.CanClaim;
                bool partial=run.Aboard<f.count;
                string instruction=claim ? partial?"Partial payment ends this job. Any missing cases are forfeited.":"The clerk will pay you and unload the bed."
                    :partial?"Check the map for lost freight or use repack at any stop.":"Park by the dispatch office at "+Stop(f.to)+" and check in.";
                if(run.OnTask) instruction=$"step {Data.stage+1}/{f.Steps}   /   "+run.OrderStep;
                string timing=f.kind==FreightClass.Express?"   /   "+(Data.timer>f.TimeLimit?"window closed":Freight.Clock(f.TimeLimit-Data.timer)+" left"):"";
                string brief=run.Crossing && run.CloseToPost?
                    "The slot opens from inside. There's an envelope waiting, addressed to "+Basin.Sites[f.to].keeper+". The stamp is still warm.":f.brief;
                Add(f.title,Money(run.Payout),"MANIFEST   /   "+Stop(f.from)+"  >  "+Stop(f.to),brief,
                    $"{run.Aboard}/{f.count} aboard   /   {run.Condition:0}% intact"+timing+"\n"+f.Clause+"\n"+instruction,
                    claim?"deliver   /   +"+Money(run.Payout):run.NeedsStamp?run.Crossing?"take the letter":"stamp waybill":run.OnTask?"follow field order":"route to "+Stop(f.to),
                    ()=>{
                        if(run.NeedsStamp) return run.Stamp();
                        if(!claim) { run.Pin(-1); return true; }
                        return Sell(f);
                    },claim && partial);
                int missing=run.Missing;
                Add("  inspect freight",f.Weight+" kg","CONDITION REPORT",ConditionReport(),
                    $"time on road   /   {Freight.Clock(Data.timer)}\n"+(Data.assisted?"assisted load":Data.byHand?"hand-loaded premium":"dispatch loading"),
                    missing<0?"":"locate case B-"+(missing+1),missing<0?null:()=>{
                        run.PinPoint(Basin.XZ(run.Game.crates[missing].position),"case B-"+(missing+1),missing+1);
                        return true;
                    });
                if(Data.Own(Career.Tie))
                    for(int n=0;n<f.count;n++)
                    {
                        int id=n;
                        bool tied=Data.belt==id;
                        Add("  case B-"+(id+1),tied?"secured":$"{Data.integrity[id]:0}%","RATCHET STRAP",
                            "Fasten one case to the rails. The strap stretches under load and can slip under a hard knock. Picking it up or repacking releases it.",
                            "Choose a case while stopped. The highest box is usually the most vulnerable.",
                            tied?"release strap":"secure B-"+(id+1),()=>{run.Ratchet(id);return false;});
                    }
                Letter();
                Add(f.Trading?"  discard stock":"  return waybill","cancel","DISPATCH",f.Trading?
                    "Giving up the goods removes all cases and resets your clean streak. You can still change buyer on the trade page.":
                    "Giving up the job removes all its freight and resets your clean streak. Story work remains available at the sender.",
                    f.Trading?"No refund on your "+Money(Exchange.Cost(f))+" investment.":"Payment is forfeited.",
                    f.Trading?"discard stock":"return waybill",()=>{ run.Abandon(); return false; },true);
                return;
            }
            if(run.Next is Freight next)
            {
                if(next.from==run.Stop)
                {
                    Offer(next);
                    if(Data.chapter==DispatchBook.Chapters-1) Offer(DispatchBook.Chapter(Data.chapter,true));
                }
                else
                    Add("* "+next.title,Stop(next.from),(next.story?"THE LINE":"11:17")+"   /   PICKUP AT "+Stop(next.from),next.brief,
                        "Return to the sender for this run. The map can guide you there.","route to "+Stop(next.from),
                        ()=>{run.Pin(-1); return true;});
            }
            if(run.Stop>=0)
            {
                if((Data.surveyed & 1<<run.Stop)==0) Offer(run.FieldOrder(run.Stop));
                for(int n=0;n<3;n++) Offer(DispatchBook.Local(run.Stop,Data.jobs,run.Day,n,Data.seed));
            }
            else Add("local notices","off site","FREIGHT","Stop at a marked yard to see three local consignments. New requests arrive every morning and after each delivery.",
                "The nearest yard is "+Stop(Basin.NearestSite(run.Here))+".","route to nearest stop",
                ()=>{run.Pin(Basin.NearestSite(run.Here)); return true;});
            Letter();
            Add("loading method",Manual,"BED SERVICE","Dispatch can stack your freight for free. Choose hand loading to stage freight on the right of the truck and earn a 25% premium.",
                $"[{Key(Bind.Vehicle)}] get out   /   [{Key(Bind.Toggle)}] lift or release\nNo hand bonus after a tow or repack.",
                Data.manualNext?"use dispatch loading":"load by hand",()=>{Data.manualNext=!Data.manualNext; return false;});
            if(Data.chapter>=DispatchBook.Chapters)
                Add("* the line","signed off","CH 11.17   /   EPILOGUE",DispatchBook.Chapter(Data.chapter-1,Data.quiet).reply,
                    "Service continues. Local boards, lost post and any unclaimed commissions remain open.");
        }

        string ConditionReport()
        {
            string result="";
            for(int n=0;n<Data.load.count;n++)
            {
                var b=run.Game.crates[n];
                bool aboard=BedResistance.Contains(run.Truck.transform.InverseTransformPoint(b.worldCenterOfMass));
                string location=run.Foot.Hands.IsHolding(b)?"in hand":aboard?"on deck":Itinerary.Range(Vector3.Distance(run.Truck.position,b.position))+" out";
                result+=$"B-{n+1}   {b.mass,3:0} kg   {Data.integrity[n],3:0}%   /   {location}\n";
            }
            return result;
        }

        void WorksPage()
        {
            foreach(int id in PublicWorks.Sites)
            {
                int stage=Data.WorkStage(id);
                string yard=Stop(id);
                string service=PublicWorks.Benefit(id);
                if(stage==2)
                {
                    Add(yard,"open","PUBLIC WORKS   /   "+service,
                        PublicWorks.Shipment(id,1).reply,"Both loads signed. Your share is recorded in the yard book.",
                        "route to "+yard,()=>{run.Pin(id);return true;});
                    continue;
                }
                var f=PublicWorks.Shipment(id,stage);
                string pickup=Stop(f.from), status=stage==0?"1/2":"2/2";
                int price=Data.Share(id);
                string amount=price>0?Money(price):"paid in";
                string header="LOAD "+status+"   /   "+pickup+"  >  "+yard+"   /   "+Itinerary.Range(f.length);
                string body=f.brief+"\n\nOpens "+service+" after both loads.";
                string detail=$"{f.title}  /  {f.count} cases  /  {f.Weight} kg  /  +{f.pay} sc base";
                if(Data.Rank<1)
                {
                    Add(yard,amount,header,body,detail+"\nComplete two jobs to buy a share.");
                    continue;
                }
                if(Data.load!=null)
                {
                    bool active=Data.load.task==FieldTask.Works && Data.load.to==id;
                    Add(yard,active?"in transit":amount,header,body,detail+(active?
                        "\nDeliver all cases on the freight page.":"\nFinish the current consignment first."));
                    continue;
                }
                string terms=price==0?"Share paid. Bring every case to "+yard+".":
                    "One-time share of "+Money(price)+". Kept if you cancel.";
                if(run.Stop!=f.from)
                {
                    Add(yard,amount,header,body,detail+"\n"+terms+"\nCollect at "+pickup+" on the works page.",
                        "route to "+pickup,()=>{run.Pin(f.from);return true;});
                    continue;
                }
                float fuel=run.Departure(f,out string warning);
                detail+=$"\n{terms}\n{Manual} / ~{fuel:0.0} L / {f.Clause}";
                if(warning!="") detail+="\n"+warning;
                string action=price==0?"load for "+yard:"buy share and load   /   "+Money(price);
                Add(yard,amount,header,body,detail,action,()=>run.Take(f),price>0);
            }
        }

        void ServicePage()
        {
            bool pumpHere=run.Price>0;
            var rig=Data.rig;
            string tank=$"main tank   /   {rig.fuel:0.0} of {run.Rig.Capacity:0} L";
            string pump=pumpHere?"Diesel sells for "+run.Price+" sc per litre. Or park alongside the island, walk up and hold ["+Key(Bind.Grab)+"] at the pump for four litres for the price of three.":
                "See the map for active pumps. Cinder sells the cheapest fuel. Reopen more islands through public works.";
            Add("fill tank",pumpHere?Money(run.FullFee):"no pump","FUEL EXCHANGE",pump,tank,"fill available space",()=>{run.BuyFuel(true);return false;});
            Add("add 10 litres",pumpHere?Money(Mathf.Min(run.FullFee,run.Price*10)):"no pump","FUEL EXCHANGE",pump,tank,"buy up to 10 L",()=>{run.BuyFuel(false);return false;});
            Add("reserve can",Data.Own(Career.Can)?Data.reserve+" L":"unequipped","FIELD KIT",
                "An extra ten litres for the long stretches. Empty the can into a stopped truck anywhere. Refill an empty can at a pump.",
                tank,Data.reserve>0?"transfer reserve":"refill can"+(pumpHere?"   /   "+run.Price*10+" sc":""),()=>{run.Reserve();return false;});
            Add("repair truck",Data.Workshop(run.Stop)?Money(run.RepairFee):"no garage","WORKSHOP",
                "The rougher the route the faster your rig wears. Hard impacts can bend the frame. Below 40% condition the engine starts losing power.",
                $"condition   /   {rig.condition:0}%\nWorkshops are listed on the map.","repair to 100%",()=>{run.Repair();return false;});
            Add("bunk until 07:00","12 sc","NIGHT DESK","Rent a bunk. Wake up tomorrow at seven with a new list of local freight.",
                "Park at any stop with an empty manifest.","rest until morning",()=>{run.Rest();return false;});
            if(Data.Own(Career.CameraKit))
                Add("bunk until 19:00","12 sc","NIGHT DESK","Wait for the evening watch. Take the camera to one of three places marked ? on the map. Record has the leads.",
                    "Park at any stop with an empty manifest.","rest until evening",()=>{run.Rest(true);return false;});
            if(Data.load!=null)
                Add("repack freight","25 sc","YARD CREW","The yard crew will retrieve every case and restack the load here. Existing damage stays on the waybill.",
                    "Requires a stop. Voids premiums and clean streak credit. Cases left in the sender's yard stay there.","call crew",()=>{run.Repack();return false;},true);
            bool running=run.Game.driver.isStarted;
            Add("ignition",running?"running":"off","CAB CONTROLS",
                "The engine burns diesel while you are on foot. Switch it off before exploring. Use this switch again when you return.",
                "Come to a full stop first.",running?"stop engine":"start engine",()=>{run.Ignition();return false;});
            int nearest=run.NearestPump();
            Add("nearest pump",Stop(nearest),"DIESEL   /   "+Data.FuelPrice(nearest)+" sc per litre",
                "Take a fuel detour. Dispatch will return you to the job route when you buy diesel.",
                tank,"route to "+Stop(nearest),()=>{run.Pin(nearest);return true;});
            if(Data.Own(Career.Winch))
            {
                int van=run.FindVan();
                var call=van<0?null:run.recoveries[van];
                Add("stranded drivers",$"{Data.Rescued} / {Career.RescueCount}","ROAD RECOVERY   /   WINCH",
                    "Park in the middle of the road in line with the van. Look at the tow eye. Hold ["+Key(Bind.Handbrake)+"] and ["+Key(Bind.Winch)+"] together. Release to cool the drum. The wheels stay chocked until you pull again.",
                    van<0?"All three drivers clear. Faster winch cooling fitted.":
                    $"{call.road}   /   {call.name}   /   +{call.pay} sc\nFollow the W marker to a good parking spot.\nFree all three vans for better winch cooling.",
                    van<0?"":"route to "+call.name,van<0?null:()=>{run.PinPoint(call.parking,call.name);return true;});
                int id=run.ClosestSafe();
                var safe=id<0?null:run.safes[id];
                Add("safe collections",$"{Waybill.Count(Data.mailbags)} / {Career.SafeCount}","POSTAL RECOVERY   /   "+Money(Career.PouchPay)+" each",
                    $"Look for red boxes marked S on the map. Stop 5 to 22 m from the door, face it with the camera and hold [{Key(Bind.Winch)}] to pull the lock. Use [{Dispatch}] on foot to take the pouch.",
                    id<0?"All pouches accounted for. Postal scarlet is yours.":$"Nearest   /   {safe.name}   {safe.route}\nRecover all six to unlock postal scarlet paint.",
                    id<0?"":"mark "+safe.name,id<0?null:()=>{run.PinPoint(safe.position,safe.name);return true;});
            }
            int yard=run.TowStop;
            string stop=Stop(yard);
            Add("call for a tow",Money(run.TowFee),"ROADSIDE ASSISTANCE   /   "+stop,
                $"A recovery truck returns you to {stop} with at least {run.TowLitres(yard)} L and 30% condition. Loaded trucks return to the last office. Relief covers any shortfall.",
                "Loaded cargo loses 15 points. Premiums and clean streak credit are void.","tow to "+stop,()=>{run.Rescue();return true;},true);
        }

        void GaragePage()
        {
            for(int n=0;n<Rig.Names.Length;n++)
            {
                int item=n, level=Data.rig.levels[n];
                bool full=level==Rig.MaxLevel;
                string label=Rig.Names[n]+"   "+new string('|',level)+new string('.',Rig.MaxLevel-level);
                Add(label,full?"max":Money(Rig.Cost(n,level)),"UPGRADE   /   "+Rig.Names[n],
                    Rig.Descriptions[n]+" per level.\n\n"+Tuning(n),
                    $"level {level} of {Rig.MaxLevel}   /   "+run.Rig.Rating(n,level)+(full?"":"   >   "+run.Rig.Rating(n,level+1)),
                    full?"":"fit level "+(level+1),full?null:()=>{run.Purchase(item);return false;});
            }
            for(int n=0;n<Career.Gear.Length;n++)
            {
                int item=n+Rig.Names.Length;
                bool owned=Data.Own(n);
                string body=n switch {
                    0=>"Pull yourself free without calling a tow. Look where you want to go and hold ["+Key(Bind.Winch)+"] to reel in. Look behind the cab for a rear pull. Release to detach. Works on an empty tank. Check service for safe collections and stranded drivers.",
                    1=>"Locate unclaimed caches up to 170 m away. Follow the carrier bearing, leave the cab and search on foot with ["+Dispatch+"]. The map will also show nearby drifts.",
                    2=>"A tuned coil on the roof absorbs 82% of the force from a drift. Full survey pay still applies.",
                    4=>"Tie one case down with a sprung webbing strap. Select a case on the freight page after loading. Stop anywhere to change your choice.",
                    5=>"On foot with empty hands, hold ["+Key(Bind.Rotate)+"] to frame a picture. Press ["+Key(Bind.Grab)+"] for the shutter. File keeper portraits, truck and drift prints. Check record for three night leads.",
                    _=>"Keep a spare ten litres on the rack. Transfer to the main tank from the service page while stopped, even out on the trail. The first fill is included."
                };
                Add("+ "+Career.Gear[n],owned?"fitted":Money(Career.GearCost[n]),"FIELD KIT   /   "+Career.Gear[n],body,
                    owned?"installed   /   permanent":"one-time purchase",owned?"":"install equipment",owned?null:()=>{run.Purchase(item);return false;});
            }
        }

        string Tuning(int n)=>n switch {
            0=>$"Current grip {run.Rig.Grip*100:0}% on this surface. Rain cuts grip by 15%.",
            1=>"Damped springs and roll control keep the truck upright when ruts catch the rear wheels.",
            2=>"Extra pull helps you climb with lead or stone aboard. Smoother fuel delivery cuts running costs.",
            3=>"Stop sooner with a loaded bed. Tap the brake before a turn to avoid throwing your freight.",
            4=>$"Current capacity {run.Rig.Capacity:0} L. Fill newly fitted tanks at a pump.",
            _=>"High-friction mesh settles loose cases when the bed pitches. You can still pick them up by hand."
        };

        void AwardsPage()
        {
            for(int n=0;n<Career.AwardCount;n++)
            {
                int item=n;
                var a=run.Award(n);
                bool claimed=run.Earned(n), ready=run.Ready(n);
                string mark=claimed?"x ":ready?"+ ":"  ";
                string progress=Mathf.Min(a.progress,a.required)+" / "+a.required;
                Add(mark+a.title,claimed?"paid":ready?Money(a.amount):progress,"DRIVERS' FUND   /   "+Money(a.amount),a.description,
                    "progress   /   "+progress+"\n"+(claimed?"paid in full":"claim over the radio from anywhere"),
                    ready?"collect "+Money(a.amount):"",ready?()=>{run.Collect(item);return false;}:null);
            }
        }

        void PaintPage()
        {
            for(int n=0;n<Career.Paints.Length;n++)
            {
                int i=n;
                var finish=Career.Paints[i];
                bool owned=run.Painted(i);
                string challenge=i switch {
                    Career.TidePaint=>"11:17", Career.PostPaint=>"6 safes", Career.NightPaint=>"3 prints", Career.TradePaint=>"10 buyers", _=>""
                };
                bool locked=challenge!="" && !owned;
                string price=Data.paint==i?"applied":owned?"owned":locked?challenge:Money(finish.price);
                int jobs=finish.rank switch {1=>2,2=>6,3=>12,4=>24,_=>0};
                Add(finish.name,price,"MOTOR POOL   /   CAB AND TRIM",
                    "Hold ["+InspectKey+"] to preview the finish in the yard. Purchased colours stay in your record and can be applied again for free at any workshop.",
                    locked?i switch {
                        Career.PostPaint=>"Recover all six postal pouches with the ground winch.",
                        Career.NightPaint=>"Follow all three night leads with the field camera.",
                        Career.TradePaint=>"Sell your own stock at all ten offices on the trade page.",
                        _=>"Follow the last ferry after completing the line."
                    }:Data.jobs<jobs?"Unlocks after "+jobs+" deliveries.":"Finish available at any workshop.",
                    Data.paint==i || locked?"":owned?"apply colour":"buy and apply",Data.paint==i || locked?null:()=>{run.Respray(i);return false;});
            }
        }

        bool Inspect(MenuInput n)
        {
            // Drivers often hold the brake while opening the office. Preview
            // begins on a new press, after they let go of the trigger.
            bool active=!confirm && receipt==null && !n.back && (Preview?
                n.keyboard?.pKey.isPressed==true || n.pad?.leftTrigger.isPressed==true:
                Pressed(n.keyboard?.pKey) || Pressed(n.pad?.leftTrigger));
            if(!active && !Preview) return false;
            var camera=run.Game.chase;
            if(!active)
            {
                Preview=false;
                run.Rig.ShowKit();
                run.Coat(Data.paint);
                camera.transform.SetPositionAndRotation(oldView.position,oldView.rotation);
                camera.fieldOfView=oldFov;
                return true;
            }
            if(!Preview)
            {
                oldView=new Pose(camera.transform.position,camera.transform.rotation);
                oldFov=camera.fieldOfView;
                angle=page switch {
                    Tab.Freight=>143,
                    Tab.Workshop=>focus switch {0 or 3 or 5 or 10=>138,1 or 4 or 11=>78,6=>21,_=>39},
                    _=>39
                };
                Preview=true;
            }
            compare=n.keyboard?.shiftKey.isPressed==true || n.pad?.buttonSouth.isPressed==true;
            if(page==Tab.Workshop) run.Rig.ShowKit(compare?-1:focus);
            float spin=n.pad?.rightStick.x.ReadValue()??0;
            if(n.keyboard?.leftArrowKey.isPressed==true) spin=-1;
            if(n.keyboard?.rightArrowKey.isPressed==true) spin=1;
            angle+=(Mathf.Abs(spin)>.08f?spin*85:10)*Time.unscaledDeltaTime;
            run.InspectTruck(angle,compare?Data.paint:Paint);
            return true;
        }

        void LogPage()
        {
            Add("driver 07",Data.CallSign,"SERVICE BOOK   /   "+Data.CallSign,
                $"jobs signed     {Data.jobs}   /   {Data.clean} clean\ncurrent streak  {Data.streak}   /   best {Data.best}\ntotal earned    {Data.paid} sc\nroad distance   {Data.rig.metres/1000:0.0} km\nrecoveries      {Data.tows}",
                $"the line    {Data.chapter}/{DispatchBook.Chapters}    stops   {Waybill.Count(Data.visited)}/{Basin.Sites.Length}\nlost post   {Waybill.Count(Data.caches)}/{Basin.Finds.Length}    drifts  {Waybill.Count(Data.encounters)}/{run.Fields.Length}\nfield jobs  {Waybill.Count(Data.surveyed)}/10    calls   {Data.favours}/12\nRanks at 2, 6, 12 and 24 jobs.");
            if(Data.Own(Career.CameraKit))
            {
                for(int n=0;n<Career.Sightings;n++)
                {
                    int i=n;
                    bool filed=run.HasPrint(Career.FirstNight+i);
                    string name=Career.NightName(i);
                    string status=filed?"filed":"+"+Money(Career.NightFee);
                    Add("? "+name,status,"NIGHT ARCHIVE   /   19:00 TO 05:00",filed?Career.Developed(i):Career.Lead(i),
                        filed?"Print in album. A new exposure will replace it.":
                        "Park and take the picture on foot. If you miss it,\nwait 30 seconds. The service desk offers bunks\nuntil 19:00. All three prints earn indigo paint.",
                        "route to lookout",()=>{run.PinPoint(run.lookouts[i],name);return true;});
                }
            }
            for(int n=0;n<Data.ledger.Count;n+=8)
            {
                string statement=string.Join("\n",Data.ledger.GetRange(n,Mathf.Min(8,Data.ledger.Count-n)));
                Add("ledger   /   "+(n/8+1),n==0?"latest":"","DISTRICT SCRIP   /   "+Money(Data.money),statement);
            }
            Add("controls","cab 07","DRIVER'S CARD",
                $"[{Key(Bind.Gas)}] throttle   [{Key(Bind.Brake)}] brake   [{Key(Bind.Handbrake)}] handbrake\n[{Key(Bind.Downshift)}] twice for reverse\n[{Key(Bind.Upshift)}] twice to drive\n[{Key(Bind.Vehicle)}] leave or enter cab\n[{Key(Bind.Lights)}] lights   [{Key(Bind.Winch)}] hold winch",
                $"[{Key(Bind.Map)}] map   [{Key(Bind.Journal)}] journal   [{Key(Bind.Reset)}] recovery\n[{Dispatch}] dispatch or search on foot");
            Add("save record",run.Saved?"on file":"pending","MAIL OFFICE",
                "The office saves at transactions and regularly on the road. Continue returns you to the cab at rest. Loose cargo stays where you left it.",
                "last save   /   "+(Data.saved??"new driver"),"save now",()=>{if(run.Save()) run.Notify("record saved","accept");return false;});
        }

        bool Execute()
        {
            if(receipt!=null)
            {
                receipt=null;
                Refresh();
                focus=0;
                return false;
            }
            var item=items[focus];
            if(item.run==null) return false;
            if(item.confirm && !confirm) { confirm=true; agree=false; return false; }
            confirm=false;
            if(item.run()) return true;
            Refresh();
            return false;
        }

        internal bool Tick(MenuInput n,bool toggle)
        {
            if(Inspect(n)) return false;
            // A remapped dispatch key can also be the menu's fixed
            // accept or arrow key. Give the active screen first claim.
            toggle &= !n.accept && !n.click && n.vertical==0 && n.horizontal==0 && n.TabStep==0;
            pointer=n.pointer;
            bool moved=mouse && n.moved || n.click;
            mouse=true;
            if(confirm)
            {
                if(n.back || toggle) { confirm=false; return false; }
                if(n.horizontal!=0 || n.next || n.vertical!=0) agree=!agree;
                bool hit=Yes.Contains(pointer)||No.Contains(pointer);
                if(moved && hit) agree=Yes.Contains(pointer);
                if(n.accept || n.click && hit)
                {
                    if(agree) return Execute();
                    confirm=false;
                }
                return false;
            }
            if(toggle || n.back || n.click && Done.Contains(pointer)) return true;
            if(receipt!=null) return (n.accept || n.click && Send.Contains(pointer)) && Execute();
            if(moved) hover=Tabs.Hit(pointer,Names.Length);
            if(n.click && hover>=0) { Select((Tab)hover); return false; }
            int step=n.TabStep!=0?n.TabStep:n.horizontal;
            if(step!=0) { Select((Tab)Cycle((int)page,step,Names.Length)); return false; }
            if(moved)
            {
                rowHover=Rows.Hit(pointer,items.Count);
                if(n.click && rowHover>=0) focus=rowHover;
            }
            int direction=n.scroll!=0?(n.scroll<0?1:-1):n.vertical;
            if(direction!=0) focus=Cycle(focus,direction,items.Count);
            return (n.accept || n.click && Send.Contains(pointer)) && Execute();
        }

        internal void Draw(TerminalDisplay t)
        {
            if(Preview)
            {
                bool pad=HaulTrial.UsingPad;
                bool trial=page==Tab.Workshop || page==Tab.Paint;
                var item=items[focus];
                string name=page!=Tab.Workshop?Career.Paints[Paint].name:
                    focus<Rig.Names.Length?Rig.Names[focus]:Career.Gear[focus-Rig.Names.Length];
                bool bought=page==Tab.Workshop ? item.run==null : Paint==Data.paint;
                string label=trial && !bought?(compare?"current equipment":"trial fit   /   "+name):name;
                string keys=(pad?"[rs]":"[left / right]")+" orbit";
                if(trial && !bought) keys+="   /   hold "+(pad?"[a]":"[shift]")+" compare";
                Bar(306,596,668,80,Ink);
                t.Center(640,620,18,label,Amber,650);
                t.Center(640,651,15,keys+"   /   release ["+InspectKey+"]",Paper,650);
                return;
            }
            string home=run.Stop<0?"on the road":Stop(run.Stop);
            t.Print(48,54,24,"DISPATCH",Bright);
            t.Print(232,54,18,home+"   /   "+(run.AtDesk?Basin.Sites[run.Stop].keeper+" signed in":"radio only"),Paper,490);
            t.Print(709,54,18,$"{Data.rig.fuel:0.0} L    {Data.rig.condition:0}%    {Data.money} sc",Amber,349,TextAnchor.MiddleRight);
            t.Button(Done,HaulTrial.UsingPad?"[b] close":"[esc] close",Done.Contains(pointer));
            Bar(48,87,1183,2,Rule);
            for(int i=0;i<Names.Length;i++)
            {
                bool selected=(int)page==i;
                var cell=Tabs[i];
                Fill(cell,selected?Bright:i==hover?Rule:Highlight);
                bool ready=i==(int)Tab.Commissions && due>0;
                string caption=Names[i]+(ready?" +"+due:"");
                t.Center(cell.center.x,cell.center.y,ready?14:17,caption,selected?Ink:ready?Amber:Paper,cell.width);
            }
            string section=page switch {
                Tab.Freight=> Data.load!=null?"active consignment":"* the line   + field jobs   /   base rates",
                Tab.Service=>"yard and roadside services",
                Tab.Workshop=>"hardware   /   + field kit",
                Tab.Commissions=>"+ claimable    /    x paid",
                Tab.Trade=>$"trade   /   {Waybill.Count(Data.customers)} of 10 buyers   /   net {Signed(Data.tradeBalance)}",
                Tab.Works=>$"buy a share   /   two loads   /   {Waybill.Count(Data.restored)} of 3 open",
                Tab.Paint=>"paint shed   /   permanent unlocks",
                _=>"personal record"
            };
            t.Print(60,169,15,section,Dim,460);
            for(int n=0;n<items.Count;n++)
            {
                var row=Rows[n];
                bool active=focus==n;
                if(active) Fill(row,Green);
                else if(rowHover==n) Fill(row,Highlight);
                else if(n%2==0) Fill(row,new Color32(10,29,20,255));
                var item=items[n];
                bool promoted=item.title.StartsWith("*") || item.title.StartsWith("!");
                bool loss=page==Tab.Trade && item.amount.StartsWith("-");
                t.Print(row.x+13,row.center.y,17,item.title,active?Ink:promoted?Amber:Paper,343);
                t.Print(row.x+324,row.center.y,16,item.amount,active?Ink:loss?Alarm:Green,171,TextAnchor.MiddleRight);
            }
            Bar(587,169,1,428,Rule);
            var entry=items[focus];
            if(page==Tab.Paint)
            {
                Bar(621,383,340,25,Career.Paints[focus].enamel);
                Bar(961,383,245,25,Career.Paints[focus].trim);
            }
            string action=entry.action;
            if(receipt==null)
            {
                t.Print(621,193,15,entry.type,Green,593);
                string label=entry.title.Trim(' ','*','+');
                t.Print(621,241,26,label,Paper,585);
                float y=t.Text(621,291,17,entry.body,53,Paper,24);
                t.Text(621,Mathf.Max(y+11,page is Tab.Works or Tab.Trade?411:428),16,entry.detail,56,Amber,22);
            }
            else
            {
                t.Print(621,193,15,"SIGNED BY "+Basin.Sites[receipt.to].keeper.ToUpperInvariant()+"   /   "+run.Receipt,Green,593);
                t.Print(621,241,26,"delivered   /   +"+Money(run.LastPay),Amber,587);
                t.Text(621,294,18,receipt.reply,50,Paper,25);
                string tip=receipt.Trading?TradeReceipt(receipt):
                    receipt.task==FieldTask.Works?run.WorksTip(receipt.to):
                    receipt.task==FieldTask.Crossing?"Tideglass paint unlocked. Apply it for free at a workshop.":
                    receipt.story && Data.chapter==DispatchBook.Chapters?"The line is complete. Mara has one more ticket for you at Reed Port.":run.SupplyTip();
                if(tip=="") tip=run.Next==null?"Local boards refreshed.":$"Next on the line   /   {run.Next.title} at {Stop(run.Next.from)}";
                t.Text(621,435,16,tip,56,Green);
                action="back to the board";
            }
            if(action!="")
            {
                Fill(Send,Send.Contains(pointer)?Bright:Amber);
                t.Center(Send.center.x,Send.center.y,18,(HaulTrial.UsingPad?"[a]  ":"[enter]  ")+action,Ink,Send.width);
            }
            string info=run.Message;
            if(info=="" && page==Tab.Workshop && !Data.Workshop(run.Stop))
                info="workshops   /   Switchyard, Kiln Nine, Iron Market, Floodgate"+(Data.Workshop(PublicWorks.Port)?", Reed Port":"");
            if(info=="" && page==Tab.Workshop && entry.run!=null) info=$"hold [{InspectKey}] to try the part on your truck";
            if(info=="" && page==Tab.Trade && items.Count>1)
                info="! shortage    x previous customer    /    margin excludes fuel, repairs and streak pay";
            if(info=="" && page==Tab.Works && Data.Rank>0)
                info="Pick a yard and sign for both loads on this page. Set the loading method under freight.";
            if(info=="" && !run.AtDesk) info="park at the office with empty hands to use yard services";
            if(info=="") info=pickupHint;
            if(info=="" && page==Tab.Freight && Data.jobs==0)
                info=$"on the road    /    [{Dispatch}] dispatch    [{Key(Bind.Map)}] map    [{Key(Bind.Journal)}] handbook    [{Key(Bind.Vehicle)}] get out";
            if(info!="") t.Print(48,625,17,info,Amber,1160);
            Bar(48,649,1183,1,Rule);
            t.Print(48,677,15,HaulTrial.UsingPad?"[lb / rb] page    [up / down] select    [a] use":"[left / right] page    [up / down] select    [enter] use",Green,794);
            t.Print(707,677,15,$"hold [{InspectKey}] inspect    d{run.Day:00}   {run.Game.State.climate.Clock}   /   {Data.CallSign}  07",Dim,523,TextAnchor.MiddleRight);
            if(!confirm) return;
            Fill(new(0,0,1280,720),new Color32(1,10,5,205));
            Frame(new(335,219,610,275));
            t.Center(640,268,22,entry.action+"?",Amber,585);
            string note=page==Tab.Works?
                "Your share stays paid if you return a shipment. Deliver both loads to "+entry.title+" to open the yard.":page==Tab.Trade?TradePrompt():entry.detail;
            t.Text(388,319,17,note,50,Paper);
            Fill(agree?Yes:No,Amber);
            t.Center(No.center.x,No.center.y,17,"cancel",agree?Paper:Ink);
            t.Center(Yes.center.x,Yes.center.y,17,"confirm",agree?Ink:Paper);
        }
    }
}
