using System;
using System.Collections.Generic;
using UnityEngine;

namespace Courier
{
    // One live run owns the truck, shared money and all physical contract cases.
    // Mutations live here so a controller, pointer and keyboard share the same rules.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class Career : MonoBehaviour
    {
        public Waybill Data { get; private set; }
        public Rig Rig { get; private set; }
        public HaulTrial Game { get; private set; }
        public FootMode Foot { get; private set; }
        public Rigidbody Truck { get; private set; }
        public Itinerary Route { get; }=new();
        public int Stop { get; private set; }=-1;
        public int Nearby { get; private set; }=-1;
        public int Destination => Data.fieldPin?Itinerary.Point:Data.pin>=0?Data.pin:TargetId;
        public string TargetName => Destination>=0?Basin.Sites[Destination].name:
            Data.fieldPin?Data.markerName:OnTask?TargetLabel:"free roam";
        public bool Stopped => Truck.linearVelocity.sqrMagnitude<.55f*.55f && Truck.angularVelocity.sqrMagnitude<.5f;
        public bool AtDesk => Stop>=0 && Stopped && !Foot.Hands.Holding;
        public Freight Next { get; private set; }
        public string Message { get; private set; }="";
        public string Radio { get; private set; }="";
        public string Receipt { get; private set; }="";
        public int LastPay { get; private set; }
        public bool Fresh { get; private set; }
        public bool Saved { get; private set; }
        public Vector2 Here => Basin.XZ(Foot.Walking?Game.chase.transform.position:Truck.position);
        public int Price => Data.FuelPrice(Stop);
        public int RepairFee => Mathf.CeilToInt((100-Data.rig.condition)*1.65f);
        public int TowFee => Mathf.Min(Data.money,45);
        bool LeftAtSender
        {
            get
            {
                if(Data.load==null || Recovering) return false;
                for(int i=0;i<Data.load.count;i++)
                    if((Data.collected & 1<<i)==0 && !AboardNow(i)) return true;
                return false;
            }
        }
        // A rescue cannot advance an active consignment. A dry yard has no
        // pump, so relief there includes enough diesel to reach the next one.
        public int TowLitres(int yard)
        {
            if(Data.FuelPrice(yard)>0) return 6;
            var start=Basin.Sites[yard].pos;
            var trip=new Itinerary();
            trip.Plan(NearestPump(start),Data.shortest);
            trip.Follow(start);
            float need=Rig.Estimate(trip,Data.load?.Weight??0,Data.rig);
            return Mathf.Max(6,Mathf.CeilToInt(need*1.1f+2));
        }
        public int TowStop
        {
            get
            {
                if(Data.load!=null && !Recovering) return LeftAtSender?Data.load.from:Data.lastStop;
                var pos=Basin.XZ(Truck.position);
                if(Data.rig.fuel>=14) return Basin.NearestSite(pos);
                int target=0;
                for(int i=1;i<Basin.Sites.Length;i++)
                    if(Data.FuelPrice(i)>0 && (pos-Basin.Sites[i].pos).sqrMagnitude<(pos-Basin.Sites[target].pos).sqrMagnitude)
                        target=i;
                return target;
            }
        }
        public int FullFee => Charge(Rig.Capacity-Data.rig.fuel,Price);
        public int CacheRange => Data.Own(1)?170:52;
        public int Missing { get; private set; }=-1;
        public float Condition { get; private set; }=100;
        public int Aboard { get; private set; }
        public int Payout => Data.load?.Quote(Aboard,Condition,Data.timer,Data.assisted,Data.byHand) ?? 0;
        public bool CanClaim => Data.load!=null && !OnTask && Stop==Data.load.to && AtDesk &&
            Aboard>0 && (!Data.load.story && (Data.load.task==FieldTask.None || Data.load.Trading) || Aboard==Data.load.count);
        public int Day => Game.State.climate.day;
        public bool InField { get; private set; }
        readonly FreightCase[] cases=new FreightCase[4];
        float messageEnd, radioEnd, surveyTime, saveTime, airTime;
        bool lowTank, emptyTank;
        Transform world;
        Vector3 spawn;
        int lastRadio=-1;
        public const int Winch=0, Scanner=1, Shield=2, Can=3, Tie=4, CameraKit=5;
        public static readonly string[] Gear={"ground winch","survey receiver","field damper","reserve can","ratchet strap","field camera"};
        public static readonly int[] GearCost={210,235,375,145,190,160};

        internal void Setup(HaulTrial game,FootMode foot,Waybill record)
        {
            Game=game;
            Foot=foot;
            Truck=game.driver.vehicleRB;
            spawn=Truck.position;
            Data=record;
            Fresh=Data.world==null;
            Saved=!Fresh;
            Next=NextJob();
            GameObject.Find("Proving ground").SetActive(false);
            GameObject.Find("Dry valley").SetActive(false);
            game.chase.farClipPlane=680;
            world=new GameObject("The Hush Basin").transform;
            var clock=System.Diagnostics.Stopwatch.StartNew();
            Landscape.Build(world);
            Debug.Log($"BASIN landscape {clock.ElapsedMilliseconds} ms");
            yards=Outposts.Build(world);
            foreach(int site in PublicWorks.Sites) yards.SetWorks(site,Data.WorkStage(site));
            var shop=Yard.RoadSigns(world);
            for(int i=0;i<cases.Length;i++)
            {
                var body=game.crates[i];
                cases[i]=body.gameObject.AddComponent<FreightCase>();
                cases[i].Setup(this,shop,i);
                body.gameObject.SetActive(false);
            }
            NightMail(shop);
            CreateDisturbances(shop);
            SetCalls(shop);
            SetSafes(shop);
            SetupRescues(shop);
            RaiseVillage(shop);
            shop.Finish();
            if(!Fresh) Restore(Data.world);
            Physics.SyncTransforms();
            Rig=Truck.gameObject.AddComponent<Rig>();
            Rig.Setup(game,Data.rig);
            Rig.FitGear(Data.equipment);
            game.gameObject.AddComponent<SkyEvents>().Setup(game);
            InitWinch();
            if(Data.Own(Tie) && Data.belt>=0 && AboardNow(Data.belt)) BindCase(Data.belt);
            else Data.belt=-1;
            Survey(false);
            saveTime=Time.time+40;
            airTime=14;
            Debug.Log($"BASIN ready {clock.ElapsedMilliseconds} ms, {Basin.Roads.Length} roads");
        }

        void Restore(WorldState saved)
        {
            var p=saved.truck.position;
            // A rolled truck is recoverable with the winch. Never turn a
            // reload into a free tow or pull staged freight across the map.
            float clearance=p.y-Landscape.Height(p.x,p.z);
            bool safe=Inside(Basin.XZ(p)) && clearance>-.66f && clearance<6;
            if(safe)
            {
                Pose(Truck,p,saved.truck.rotation);
                Game.driver.isStarted=saved.truck.engineOn;
                Game.driver.currentGear=(Ezereal.AutomaticGears)Mathf.Clamp(saved.truck.gear,-1,1);
            }
            // Resume seated and at rest. Positions are preserved even for cargo
            // dropped along the route, including the original depot props.
            foreach(var body in Foot.Hands.Bodies)
            {
                var tag=body.GetComponent<CargoIdentity>();
                var item=saved.cargo.Find(c=>c.id==tag.id);
                if(item==null) continue;
                int index=Array.IndexOf(Game.crates,body);
                if(index>=0 && (Data.load==null || index>=Data.load.count)) continue;
                body.gameObject.SetActive(item.active);
                if(index>=0) cases[index].Mark(Data.load,saved.player.heldCargoId==tag.id);
                Pose(body,item.position,item.rotation);
            }
            if(!safe) Recover(LeftAtSender?Data.load.from:Data.lastStop,TowFee);
        }

        static bool Inside(Vector2 p) => p.x>=Basin.West && p.x<=Basin.East && p.y>=Basin.South && p.y<=Basin.North;
        static void Pose(Rigidbody rb,Vector3 pos,Quaternion rot)
        {
            rb.linearVelocity=rb.angularVelocity=Vector3.zero;
            rb.position=pos;
            rb.rotation=rot;
            rb.transform.SetPositionAndRotation(pos,rot);
            rb.WakeUp();
        }

        void Park(int id)
        {
            Pose(Truck,Basin.Sites[id].Center+spawn,Quaternion.identity);
            foreach(var wheel in Truck.GetComponentsInChildren<WheelCollider>())
                wheel.motorTorque=wheel.brakeTorque=wheel.steerAngle=0;
        }

        public void Notify(string text,string cue="")
        {
            Message=text;
            messageEnd=Time.unscaledTime+4;
            if(cue!="") Rig.Chime(cue);
        }
        void Broadcast(string line)
        {
            Radio=line;
            radioEnd=Time.time+8;
            Rig.Chime("radio");
        }
        void Post(string label,int change)
        {
            Data.money+=change;
            Data.paid+=Math.Max(0,change);
            Record(label,change);
        }
        void Record(string label,int change)
        {
            Data.ledger.Insert(0,$"d{Day:00}  {Game.State.climate.Clock}   {label}   {change:+0;-0;0} sc");
            if(Data.ledger.Count>24) Data.ledger.RemoveAt(Data.ledger.Count-1);
        }

        public bool Save()
        {
            Game.RefreshState();
            Rig.RememberBeams();
            Data.world=Game.State;
            Data.saved=DateTime.Now.ToString("yyyy-MM-dd  HH:mm");
            Saved=Records.Save(Data);
            if(!Saved) Notify("save failed   /   check storage","error");
            saveTime=Time.time+50;
            return Saved;
        }

        public void Pin(int site)
        {
            Data.pin=site;
            Data.fieldPin=false;
            Data.tracking=0;
            AdjustRoute();
        }
        public void PinPoint(Vector2 p,string label,int tracking=0)
        {
            Data.pin=-1;
            Data.fieldPin=true;
            Data.tracking=tracking;
            Data.marker=new Vector2(Mathf.Clamp(p.x,Basin.West,Basin.East),Mathf.Clamp(p.y,Basin.South,Basin.North));
            Data.markerName=label;
            AdjustRoute();
        }
        public int NearestPump()=>NearestPump(Basin.XZ(Truck.position));
        int NearestPump(Vector2 at)
        {
            // Measure along the selected road network. Straight-line proximity
            // can put the driver on the wrong side of a ridge or the marsh.
            var trip=new Itinerary();
            trip.Plan(Itinerary.Point,Data.shortest,at);
            int closest=-1;
            float distance=float.PositiveInfinity;
            for(int i=0;i<Basin.Sites.Length;i++)
            {
                if(Data.FuelPrice(i)==0) continue;
                float length=trip.Between(i);
                if(length<distance) { distance=length; closest=i; }
            }
            return closest;
        }
        public void AdjustRoute()
        {
            Route.Plan(Destination,Data.shortest,Destination==Itinerary.Point?TargetPoint:default);
            Route.Follow(Here);
        }
        public void CheckCases()
        {
            Missing=-1;
            Aboard=0;
            float sum=0;
            for(int i=0;i<(Data.load?.count??0);i++)
            {
                if(AboardNow(i))
                {
                    Aboard++;
                    // Repacking must not deliver an entire stack left on
                    // the sender's kerb. A case earns recovery away from
                    // the yard only once it has ridden out on the truck.
                    var start=Basin.Sites[Data.load.from].pos;
                    if((Basin.XZ(Truck.position)-start).sqrMagnitude>48*48)
                        Data.collected|=1<<i;
                    sum+=Data.integrity[i];
                }
                else if(Missing==-1) Missing=i;
            }
            Condition=Aboard==0?100:sum/Aboard;
        }

        void Survey(bool travel)
        {
            var p=Basin.XZ(Truck.position);
            int id=Basin.NearestSite(p);
            var site=Basin.Sites[id];
            int old=Stop;
            Stop=Vector2.Distance(p,site.pos)<=32 && Vector2.Distance(Here,site.pos)<=40 ? id : -1;
            if(Stop>=0)
            {
                Data.lastStop=id;
                if(!Data.Visited(id))
                {
                    Data.visited|=1<<id;
                    Post("survey / "+site.name,30);
                    Notify(site.name.ToLowerInvariant()+" logged  /  +30 sc","paid");
                    Game.State.player.UnlockEntry("place."+id);
                    saveTime=Math.Min(saveTime,Time.time+4);
                }
                if(travel && old!=id) Broadcast(StationLine(id));
            }
            Nearby=-1;
            float nearest=CacheRange*CacheRange;
            for(int i=0;i<Basin.Finds.Length;i++)
            {
                if(Data.Found(i)) continue;
                float range=(Here-Basin.Finds[i].pos).sqrMagnitude;
                if(range>nearest) continue;
                nearest=range;
                Nearby=i;
            }
            if(Nearby>=0 && lastRadio!=Nearby && nearest<45*45)
            {
                lastRadio=Nearby;
                Broadcast("carrier signal  /  "+Basin.Finds[Nearby].name.ToLowerInvariant()+"  /  search on foot");
            }
            int prior=Aboard;
            CheckCases();
            SurveyCalls(travel);
            Tide(travel);
            if(travel && prior>Aboard && !Foot.Hands.Holding && Data.load!=null)
                Notify("lost freight   /   check map or repack at a stop","warning");
            if(Data.tracking>0)
            {
                if(AboardNow(Data.tracking-1)) Pin(-1);
                else Data.marker=Basin.XZ(Game.crates[Data.tracking-1].position);
            }
            if(Route.destination!=Destination || Destination==Itinerary.Point && (Route.goal-TargetPoint).sqrMagnitude>4)
                AdjustRoute();
            else Route.Follow(Here);
        }

        internal void Tick()
        {
            if(Time.unscaledTime>messageEnd) Message="";
            if(Time.time>radioEnd) Radio="";
            if(Data.load!=null) Data.timer+=Time.deltaTime;
            Forecourt();
            if(Time.time>=surveyTime)
            {
                Survey(true);
                surveyTime=Time.time+.25f;
                var cab=Truck.position;
                if(!Inside(Basin.XZ(cab)) || !Inside(Here) || cab.y<Landscape.Height(cab.x,cab.z)-3)
                {
                    Rescue(true);
                    return;
                }
            }
            if(!lowTank && Data.rig.fuel<7)
                Notify("low fuel   /   find a pump or use your reserve","warning");
            if(!emptyTank && Data.rig.fuel<=0)
                Notify("tank empty   /   dispatch for roadside help","warning");
            lowTank=Data.rig.fuel<7;
            emptyTank=Data.rig.fuel<=0;
            if(Time.time>=saveTime && !Foot.Hands.Holding && Truck.transform.up.y>.65f) Save();
            TickWinch();
            FieldWork();
            UpdateTide();
            WatchRoad();
            airTime-=Time.deltaTime;
            if(airTime<=0 && Stop<0 && Radio=="" && !InField)
            {
                airTime=UnityEngine.Random.Range(78,145);
                Broadcast(Bulletin());
            }
        }

        public void Inspect()
        {
            Survey(false);
            Message="";
        }

        // The short third case sits on the front stack. A second crate goes
        // aft on two-case jobs so the introductory runs teach weight gradually.
        void Pack(bool byHand)
        {
            Unclip();
            var job=Data.load;
            for(int i=0;i<job.count;i++)
            {
                var body=Game.crates[i];
                body.gameObject.SetActive(true);
                cases[i].Mark(job);
                bool aft=i==3 || (job.count==2 && i==1);
                var local=new Vector3(0,.914f+(aft?0:i)*.738f,aft?-2.32f:-1.12f);
                Vector3 p=Truck.transform.TransformPoint(local);
                if(byHand)
                {
                    p=Truck.transform.TransformPoint(3.1f,0,-.5f-1.18f*i);
                    p.y=Landscape.Height(p.x,p.z)+.06f;
                }
                Pose(body,p,byHand?Quaternion.identity:Truck.rotation);
            }
            Physics.SyncTransforms();
            CheckCases();
        }

        public bool Take(Freight offer)
        {
            if(!AtDesk || Data.load!=null || offer==null || Stop!=offer.from)
                return Deny("park at the sender with an empty manifest");
            if(Foot.Hands.Onboard()>0) return Deny("remove loose salvage from the bed first");
            if(Truck.transform.up.y<.92f) return Deny("park on level ground");
            bool manual=Data.manualNext && offer.task!=FieldTask.Salvage;
            if(manual && Foot.Walking) return Deny("enter the cab to stage a hand load");
            if(manual)
            {
                for(int i=0;i<offer.count;i++)
                {
                    var side=Truck.transform.TransformPoint(3.1f,0,-.5f-1.18f*i);
                    side.y=Landscape.Height(side.x,side.z)+.6f;
                    if(Physics.CheckBox(side,Vector3.one*.52f,Quaternion.identity,Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore)) return Deny("clear the right side of the truck first");
                }
            }
            if(offer.task==FieldTask.Works && !StartWorks(offer)) return false;
            if(offer.Trading && !BuyStock(offer)) return false;
            Data.load=offer;
            Data.collected=0;
            Data.stage=0;
            Data.sampling=0;
            Data.timer=0;
            Data.assisted=false;
            Data.byHand=manual || Recovering;
            for(int i=0;i<4;i++) Data.integrity[i]=100;
            if(Recovering) StageSalvage();
            else Pack(manual);
            Pin(-1);
            Departure(offer,out var advice);
            if(advice!="") Broadcast(advice);
            Notify(Recovering?OrderStep:manual?"freight on right   /   load by hand":"loaded   /   bound for "+TargetName.ToLowerInvariant(),"accept");
            Save();
            return true;
        }

        void ClearLoad()
        {
            Unclip();
            foreach(var body in Game.crates) body.gameObject.SetActive(false);
            Data.load=null;
            Data.collected=0;
            Data.stage=0;
            Data.sampling=0;
            CheckCases();
            Pin(-1);
        }

        public bool Deliver()
        {
            CheckCases();
            if(!CanClaim) return Deny("park at the receiver with the required cases aboard");
            var job=Data.load;
            LastPay=Payout;
            bool perfect=Aboard==job.count && !Data.assisted;
            for(int i=0;i<job.count;i++) perfect&=Data.integrity[i]>=95;
            Data.streak=perfect?Data.streak+1:0;
            Data.best=Mathf.Max(Data.best,Data.streak);
            if(Data.byHand && !Data.assisted && Aboard==job.count) Data.handJobs++;
            if(Game.State.climate.hour>=20 || Game.State.climate.hour<5) Data.nights++;
            int bonus=Data.streak>=3 ? 40 : 0;
            if(perfect) Data.clean++;
            if(job.task==FieldTask.Crossing)
            {
                Data.returned=true;
                Data.colors|=1<<TidePaint;
                Game.State.player.UnlockEntry("bellwater.post");
                Next=null;
            }
            else if(job.task==FieldTask.Works) SignWorks(job);
            else if(job.Trading) SignTrade(job);
            else if(job.task!=FieldTask.None)
            {
                Data.surveyed|=1<<job.from;
                Game.State.player.UnlockEntry("order."+job.from);
            }
            if(job.story)
            {
                Game.State.player.UnlockEntry("line."+Data.chapter);
                Data.quiet=Data.chapter==DispatchBook.Chapters-1 && job.to==6;
                if(Data.quiet) System.Array.Find(Game.Journal,e=>e.id=="line."+Data.chapter).body=FieldNotes.Story(job);
                Data.chapter++;
                Next=NextJob();
                if(Data.quiet)
                    Array.Find(Game.Journal,e=>e.id=="bellwater.post").body=FieldNotes.Story(LastPost());
            }
            LastPay+=bonus;
            Receipt=$"{Aboard}/{job.count} cases   /   {Condition:0}% intact"+(bonus>0?"   /   +40 streak":"");
            Data.jobs++;
            Post(job.title,LastPay);
            ClearLoad();
            Notify($"delivered   /   +{LastPay} sc","paid");
            Save();
            return true;
        }

        public bool Deny(string reason)
        {
            Notify(reason,"error");
            return false;
        }

        public void Abandon()
        {
            if(Data.load==null || Foot.Hands.Holding) { Deny("set down the freight first"); return; }
            Data.streak=0;
            ClearLoad();
            Notify("waybill returned   /   no payment");
            Save();
        }

        public bool Repack()
        {
            if(!AtDesk || Data.load==null) return Deny("park at a dispatch yard first");
            if(Truck.transform.up.y<.92f) return Deny("right the truck on level ground first");
            if(Recovering) return Deny("collect the case in person first");
            if(LeftAtSender && Stop!=Data.load.from) return Deny("collect freight left at the sender first");
            if(Data.money<25) return Deny("need 25 sc   /   or recover the cases by hand");
            Data.assisted=true;
            Post("freight recovery",-25);
            Pack(false);
            Notify("freight recovered   /   -25 sc","purchase");
            Save();
            return true;
        }

        public void Rescue(bool boundary=false)
        {
            EndWinch();
            EndPump();
            Foot.Recall();
            int dest=TowStop;
            int cost=boundary?0:TowFee;
            Recover(dest,cost);
            Rig.Refresh();
            Physics.SyncTransforms();
            Game.ResetChase();
            Survey(false);
            Notify((boundary?"district boundary":"tow")+"   /   "+Basin.Sites[dest].name.ToLowerInvariant()+"   -"+cost+" sc","accept");
            Save();
        }

        void Recover(int dest,int cost)
        {
            Park(dest);
            Data.tows++;
            Post("recovery",-cost);
            if(Data.load!=null) Data.assisted=true;
            if(Data.load!=null && !Recovering)
            {
                for(int i=0;i<Data.load.count;i++)
                    Data.integrity[i]=Mathf.Max(0,Data.integrity[i]-15);
                Pack(false);
            }
            Data.rig.fuel=Mathf.Max(TowLitres(dest),Data.rig.fuel);
            Data.rig.condition=Mathf.Max(30,Data.rig.condition);
            Game.driver.isStarted=true;
            Game.driver.currentGear=Ezereal.AutomaticGears.Drive;
        }

        public bool BuyFuel(bool topOff)
        {
            if(!AtDesk || Price==0) return Deny("park at a fuel station");
            float amount=Mathf.Min(Rig.Capacity-Data.rig.fuel,topOff?Rig.Capacity:10);
            amount=Mathf.Min(amount,Data.money/(float)Price);
            if(FullFee==0 || amount<=0) return Deny(FullFee==0?"tank already full":"insufficient scrip");
            int price=Mathf.Min(Data.money,Charge(amount,Price));
            Data.rig.fuel+=amount;
            Rig.Refresh();
            Post("diesel",-price);
            if(Data.pin==Stop) Pin(-1);
            Notify($"+{amount:0.0} litres   /   -{price} sc","fuel");
            Save();
            return true;
        }

        public bool Purchase(int item)
        {
            if(!AtDesk || !Data.Workshop(Stop)) return Deny("park at a workshop");
            int index=item-Rig.Names.Length;
            if(index<0 && Data.rig.levels[item]>=Rig.MaxLevel || index>=0 && Data.Own(index))
                return Deny("already fitted");
            int cost=index<0?Rig.Cost(item,Data.rig.levels[item]):GearCost[index];
            if(!Spend(cost)) return false;
            if(index<0) Data.rig.levels[item]++;
            else Data.equipment|=1<<index;
            if(index==Can) Data.reserve=10;
            string label=index<0?Rig.Names[item]:Gear[index];
            Post(label,-cost);
            Rig.FitGear(Data.equipment);
            Rig.Refresh();
            Notify(label+" fitted   /   -"+cost+" sc"+(index==CameraKit?"   /   night leads in record":""),"purchase");
            Save();
            return true;
        }

        bool Spend(int cost) => cost<=Data.money || Deny($"need {cost-Data.money} more sc");
        public void Repair()
        {
            if(!AtDesk || !Data.Workshop(Stop)) { Deny("park at a workshop"); return; }
            if(RepairFee==0) { Deny("no repairs required"); return; }
            if(!Spend(RepairFee)) return;
            Post("repairs",-RepairFee);
            Data.rig.condition=100;
            Rig.Refresh();
            Notify("truck restored","purchase");
            Save();
        }

        public void Reserve()
        {
            if(!Data.Own(Can)) { Deny("fit a reserve can at a workshop"); return; }
            if(Data.reserve>0)
            {
                if(!Stopped) { Deny("stop to transfer fuel"); return; }
                int litres=Mathf.Min(Data.reserve,Mathf.FloorToInt(Rig.Capacity-Data.rig.fuel));
                if(litres<1) { Deny("tank full"); return; }
                Data.rig.fuel+=litres;
                Data.reserve-=litres;
                Rig.Refresh();
                Notify($"+{litres} litres from reserve","fuel");
            }
            else
            {
                if(!AtDesk || Price==0) { Deny("refill the can at a fuel station"); return; }
                if(!Spend(10*Price)) return;
                Post("reserve fuel",-10*Price);
                Data.reserve=10;
                Notify("reserve filled   /   10 L","fuel");
            }
            Save();
        }

        public void Ignition()
        {
            if(!Stopped) { Deny("stop first"); return; }
            if(Data.rig.fuel<=0) { Deny("tank empty"); return; }
            // Use the same controller message as the driver's bound action.
            Game.driver.SendMessage("OnStartCar");
            Notify(Game.driver.isStarted?"engine running":"engine off","accept");
            Save();
        }

        public void Rest(bool dusk=false)
        {
            if(!AtDesk) { Deny("park at a dispatch yard"); return; }
            if(Data.load!=null) { Deny("finish your consignment first"); return; }
            if(!Spend(12)) return;
            var c=Game.State.climate;
            if(c.automatic) Game.Weather.Forecast.Next();
            if(!dusk || c.hour>=19) c.day++;
            c.hour=dusk?19:7;
            c.transition=c.duration;
            Post("bunk & board",-12);
            Notify(dusk?"19:00   /   night desk open":"next morning   /   new notices","accept");
            Save();
        }

        public bool Search()
        {
            if(!Foot.Walking || Foot.Hands.Holding) return false;
            if(CollectPouch()) return true;
            if(Nearby<0 ||
                Vector2.Distance(Here,Basin.Finds[Nearby].pos)>5) return false;
            int id=Nearby;
            int reward=45+((Data.seed%59+id*31)%59);
            Data.caches|=1<<id;
            if(Data.fieldPin && Data.markerName==Basin.Finds[id].name) Pin(-1);
            Game.State.player.UnlockEntry("cache."+id);
            Post("found / "+Basin.Finds[id].name,reward);
            Notify($"cache logged   /   +{reward} sc   /   new journal entry","cache");
            Nearby=-1;
            Save();
            return true;
        }
    }
}
