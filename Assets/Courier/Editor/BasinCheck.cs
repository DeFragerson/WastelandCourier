using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using Courier;
using Debug=UnityEngine.Debug;
using static TrialCheck;

// Runs on a disposable scene in batch mode. This exercises the same meshes,
// collisions and record serializer as the player, without modifying user saves.
public static class BasinCheck
{
    public static void Run()
    {
        Require(Application.isBatchMode,"Use -batchmode in a separate project copy.");
        var watch=Stopwatch.StartNew();
        var trial=OpenTrial();
        GameObject.Find("Proving ground").SetActive(false);
        GameObject.Find("Dry valley").SetActive(false);
        trial.driver.vehicleRB.gameObject.SetActive(false);
        foreach(var body in trial.crates.Concat(trial.depot)) body.gameObject.SetActive(false);
        var world=new GameObject("Survey").transform;
        Landscape.Build(world);
        var yards=Outposts.Build(world);
        foreach(int id in PublicWorks.Sites)
        {
            int count=world.GetComponentsInChildren<Collider>().Length;
            for(int phase=2;phase>=0;phase--)
            {
                yards.SetWorks(id,phase);
                Require(count==world.GetComponentsInChildren<Collider>().Length,"Colliders changed as a yard opened.");
            }
        }
        Physics.SyncTransforms();
        Debug.Log($"CHECK landscape {watch.ElapsedMilliseconds} ms   {world.GetComponentsInChildren<Collider>().Length} colliders");
        Survey();
        Navigation();
        Economy();
        Trade();
        Construction();
        Debug.Log($"CHECK BASIN OK   {Basin.Sites.Length} offices   {Basin.Roads.Length} roads   {Basin.Finds.Length} finds   {watch.ElapsedMilliseconds} ms");
    }

    static void Survey()
    {
        var peaks=new float[3];
        int samples=0;
        foreach(var road in Basin.Roads)
        {
            var p=road.At(0);
            float last=Landscape.Height(p.x,p.y);
            for(float d=0;d<road.Length;d++)
            {
                p=road.At(d);
                var forward=(road.At(d+1)-road.At(d-1)).normalized;
                var right=new Vector2(forward.y,-forward.x);
                float y=Landscape.Height(p.x,p.y);
                peaks[road.kind]=Mathf.Max(peaks[road.kind],Mathf.Abs(y-last));
                last=y;
                for(int lane=-1;lane<=1;lane++)
                {
                    var v=p+right*(lane*1.20f);
                    float h=Landscape.Height(v.x,v.y);
                    var pos=new Vector3(v.x,h+3.7f,v.y);
                    if(!Physics.Raycast(pos,Vector3.down,out var hit,4) || Mathf.Abs(hit.point.y-h)>.09f)
                        Require(false,$"Breach on {road.code} {d} m at {v}. Expected {h} at road, got {hit.point} on {hit.collider}.");
                    samples++;
                }
                Require(Basin.Nearest(p).distance<.01f,"Nearest link disagrees with road.");
            }
        }
        foreach(var s in Basin.Sites)
            Require(Mathf.Abs(Landscape.Height(s.pos.x,s.pos.y)-s.elevation)<.05f,"Bad office pad "+s.name);
        foreach(var f in Basin.Finds)
        {
            var p=f.pos;
            var hit=Basin.Nearest(p);
            Require(hit.distance>16 && hit.distance<50,"Cache should be seen from the road at "+f.name);
            var to=Vector2.Lerp(hit.road.points[hit.index-1],hit.road.points[hit.index],hit.t);
            // A walkable path up to the chest from the edge of the road.
            for(float d=hit.distance-5;d>2.8f;d-=.5f)
            {
                var v=Vector2.MoveTowards(p,to,d);
                var root=new Vector3(v.x,Landscape.Height(v.x,v.y),v.y);
                if(Physics.CheckCapsule(root+Vector3.up*.46f,root+Vector3.up*1.49f,.28f))
                    Require(false,$"Blocked approach at {f.name}, {v}");
            }
        }
        Require(peaks[0]<.15f && peaks[1]<.22f && peaks[2]<.25f,"Excessive grade.");
        Debug.Log($"CHECK {samples} wheel samples   {Basin.Roads.Sum(r=>r.Length):F0} m   peak grades {peaks[0]:P1} / {peaks[1]:P1} / {peaks[2]:P1}");
    }

    static void Navigation()
    {
        var routes=new Itinerary();
        int count=0;
        for(int to=0;to<Basin.Sites.Length;to++)
        for(int from=0;from<Basin.Sites.Length;from++)
        {
            if(to==from) continue;
            float longer=float.PositiveInfinity;
            foreach(bool direct in new[]{false,true})
            {
                routes.Plan(to,direct);
                routes.Follow(Basin.Sites[from].pos);
                float length=routes.Between(from);
                Require(float.IsFinite(length) && length<=longer+.1f && length>50 &&
                    Mathf.Abs(routes.distance-length)<.25f && routes.path[^1]==Basin.Sites[to].pos,
                    $"Bad route {from} > {to}, shortest={direct}");
                longer=length;
                count++;
            }
        }
        Debug.Log($"CHECK navigation {count} trips");

        var plans=new Itinerary[Basin.Sites.Length];
        for(int i=0;i<plans.Length;i++)
        {
            plans[i]=new Itinerary();
            plans[i].Plan(i,false);
        }
        int signs=0;
        for(int node=plans.Length;node<Basin.Nodes.Length;node++)
        {
            var exits=Basin.Roads.Where(r=>r.from==node || r.to==node).ToArray();
            if(exits.Length<3) continue;
            foreach(var road in exits)
            {
                if(road.code=="F0") continue;
                int id=Itinerary.Signpost(plans,node,road);
                bool preferred=plans.Any(plan=>plan.FirstExit(node)==road);
                Require(id>=0 && plans[id].FirstExit(road.Other(node))!=road &&
                    (!preferred || plans[id].FirstExit(node)==road),$"Wrong sign at {node}, {road.code}");
                signs++;
            }
        }
        Debug.Log($"CHECK junctions {signs} outward directions");
        count=0;
        foreach(var site in Basin.Sites)
        foreach(var marker in Basin.Finds)
        foreach(bool direct in new[]{false,true})
        {
            routes.Plan(Itinerary.Point,direct,marker.pos);
            routes.Follow(site.pos);
            Require(float.IsFinite(routes.distance) && routes.path[^1]==marker.pos &&
                routes.distance+.1f>=Vector2.Distance(site.pos,marker.pos),"Broken marker path to "+marker.name);
            var near=Basin.Nearest(marker.pos);
            var road=near.road;
            float d=Mathf.Lerp(road.metres[near.index-1],road.metres[near.index],near.t);
            foreach(float side in new[]{-1,1})
            {
                routes.Follow(road.At(d+80*side));
                Require(Mathf.Abs(routes.distance-80-near.distance)<.15f,"Approach to "+marker.name);
            }
            count++;
        }
        Debug.Log($"CHECK field navigation {count} plans");
    }

    static void Construction()
    {
        var record=new Waybill {world=new WorldState(4){worldId="hush"}};
        for(int i=1;i<=4;i++) record.world.cargo.Add(new CargoState{id="freight."+i});
        Waybill Copy()=>JsonUtility.FromJson<Waybill>(JsonUtility.ToJson(record));
        foreach(int site in PublicWorks.Sites)
        {
            int bit=1<<site;
            bool garage=site==PublicWorks.Port;
            Require(record.Share(site)>0 && record.WorkStage(site)==0 && (garage?
                !record.Workshop(site):record.FuelPrice(site)==0),"New game has finished works.");
            record.restored|=bit;
            Require(!Copy().Valid(),"Reopened without two shipments.");
            record.restored^=bit;
            for(int stage=0;stage<2;stage++)
            {
                var f=record.load=PublicWorks.Shipment(site,stage);
                for(int n=0;n<4;n++) record.world.cargo[n].active=n<f.count;
                if(stage==0)
                {
                    Require(!Copy().Valid(),"Missing share accepted.");
                    record.sponsored|=bit;
                }
                var mid=Copy();
                Require(mid.Valid() && mid.Share(site)==0 && mid.WorkStage(site)==stage &&
                    mid.load.task==FieldTask.Works && mid.load.to==site && mid.load.Steps==0 &&
                    f.length>0 && f.Quote(f.count,100,0,false,false)>0,"Lost works load.");
                if(stage==0) record.framed|=bit;
                else record.restored|=bit;
                Require(!Copy().Valid(),"Replayed a signed construction order.");
                record.load=null;
                foreach(var box in record.world.cargo) box.active=false;
                int done=stage+1;
                Require(Copy().Valid() && record.WorkStage(site)==done && (garage?
                    record.Workshop(site)==(done==2):record.FuelPrice(site)==(done==2?3:0)),
                    "Service opened at the wrong stage.");
            }
        }
        var fresh=new Waybill();
        Require(!fresh.Workshop(PublicWorks.Port) && fresh.FuelPrice(PublicWorks.Kiln)==0 &&
            fresh.FuelPrice(PublicWorks.ArrayHill)==0,"Services leaked into another game.");
        Debug.Log("CHECK public works 6 loads   2 new pumps   1 workshop   persistent investment");
    }

    static void Trade()
    {
        var record=new Waybill {seed=5142,jobs=6,world=new WorldState(4){worldId="hush"}};
        for(int i=1;i<=4;i++) record.world.cargo.Add(new CargoState{id="freight."+i});
        Waybill Copy()=>JsonUtility.FromJson<Waybill>(JsonUtility.ToJson(record));
        int sheets=0,prices=0;
        for(int day=1;day<=9;day++)
        for(int from=0;from<Basin.Sites.Length;from++)
        {
            int low=0,high=0;
            int edition=Exchange.Edition(record,day);
            for(int to=0;to<Basin.Sites.Length;to++)
            {
                if(to==from) continue;
                for(int count=1;count<=4;count++)
                {
                    var f=record.load=Exchange.Manifest(from,to,count,edition);
                    int amount=f.Quote(count,100,0,false,false);
                    Require(f.Trading && f.Steps==0 && f.Weight>0 && Exchange.Cost(f)>0 &&
                        amount==f.pay && amount>0 && f.Quote(count-1,100,0,false,false)<amount &&
                        f.Quote(count,0,0,false,false)<Exchange.Cost(f) &&
                        f.Quote(count,100,0,true,true)<amount && f.Quote(count,100,0,false,true)>amount,
                        "Bad sale value at "+to);
                    prices++;
                }
                if(Exchange.Market(record.load)=="shortage") high++;
                if(Exchange.Market(record.load)=="surplus") low++;
            }
            Require(low==1 && high==1,"Unbalanced daily sheet.");
            foreach(var c in record.world.cargo) c.active=true;
            var saved=Copy();
            Require(saved.Valid() && saved.load.edition==edition && saved.load.pay==record.load.pay,
                "Lost trade price on resume.");
            saved.load.pay++;
            Require(!saved.Valid(),"Invalid sale price accepted.");
            sheets++;
        }
        Debug.Log($"CHECK trade {sheets} sheets   {prices} quotes   1 to 4 cases   persistent prices");
    }

    static void Economy()
    {
        var record=new Waybill {seed=1447,world=new WorldState(4){worldId="hush"}};
        Waybill Copy()=>JsonUtility.FromJson<Waybill>(JsonUtility.ToJson(record));
        Require(!Copy().Valid(),"Missing cargo table was accepted.");
        for(int i=1;i<=4;i++) record.world.cargo.Add(new CargoState{id="freight."+i});
        Require(Copy().Valid() && Copy().load==null,"Empty save became a phantom shipment.");
        record.world.cargo.Add(record.world.cargo[0]);
        Require(!Copy().Valid(),"Duplicate cargo ID was accepted.");
        record.world.cargo.RemoveAt(4);
        record.mailbags=1;
        Require(!Copy().Valid(),"Collected a pouch through a closed door.");
        record.safes=1;
        Require(Copy().Valid(),"Lost safe state.");
        int sender=0;
        float distance=0;
        for(int i=0;i<DispatchBook.Chapters;i++)
        {
            var f=record.load=DispatchBook.Chapter(i);
            Require(f.from==sender && f.story && !string.IsNullOrEmpty(f.reply),"Break in chapter "+i);
            for(int n=0;n<4;n++) record.world.cargo[n].active=n<f.count;
            Require(Copy().Valid() && Copy().load.title==f.title,"Lost manifest.");
            var bad=Copy();
            bad.world.cargo[0].active=false;
            Require(!bad.Valid(),"Inactive freight on manifest.");
            int basePay=f.Quote(f.count,100,0,false,false);
            Require(basePay>=f.pay && f.Quote(f.count,100,0,false,true)>basePay &&
                f.Quote(0,0,0,false,false)==0 && f.Quote(f.count,0,0,true,false)<basePay,
                "Invalid payout "+f.title);
            sender=f.to;
            distance+=f.length;
        }
        Require(DispatchBook.Chapter(DispatchBook.Chapters)==null && sender==0 &&
            DispatchBook.Chapter(DispatchBook.Chapters-1,true).to==6,"Missing ending.");
        int tested=0;
        for(int site=0;site<Basin.Sites.Length;site++)
        for(int day=1;day<=15;day++)
        {
            var titles=new HashSet<string>();
            var ends=new HashSet<int>();
            for(int slot=0;slot<3;slot++)
            {
                var f=DispatchBook.Local(site,day+7,day,slot,record.seed);
                Require(f.from==site && f.to!=site && f.count>=1 && f.count<=4 &&
                    !f.story && f.pay>100 && f.length>0 && titles.Add(f.title) && ends.Add(f.to),"Bad local order.");
                tested++;
            }
        }
        Debug.Log($"CHECK dispatch {distance/1000:F2} km of story   {tested} local offers   both endings");
    }
}
