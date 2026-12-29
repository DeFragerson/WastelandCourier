// Test-only. Tools/drive-check.sh copies this file into a disposable Unity
// project. It deliberately lives outside Assets in the real project.
using System;
using System.Collections;
using System.Collections.Generic;
using Courier;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static UnityEngine.Mathf;

[DefaultExecutionOrder(-10000)]
public sealed class BasinDrive : MonoBehaviour
{
    Keyboard keyboard;
    Gamepad pad;
    KeyboardState keys;
    GamepadState input;
    HaulTrial game;
    Career run;
    Waybill data;
    Rigidbody truck;
    bool shortcut, works, trade, recovery, failed;
    int repacks;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args,"-drive-basin");
        if(!Application.isBatchMode || i<0 || i+1>=args.Length || FindAnyObjectByType<BasinDrive>()) return;
        var host=new GameObject("Road test");
        DontDestroyOnLoad(host);
        var test=host.AddComponent<BasinDrive>();
        test.shortcut=args[i+1]=="shortcut";
        test.works=args[i+1]=="works";
        test.trade=args[i+1]=="trade";
        test.recovery=args[i+1]=="recovery";
    }

    void Update()
    {
        if(keyboard==null || failed) return;
        InputSystem.QueueStateEvent(keyboard,keys);
        InputSystem.QueueStateEvent(pad,input);
        InputSystem.Update();
    }

    void Check(bool ok,string reason)
    {
        if(ok) return;
        failed=true;
        Debug.LogError("ROAD FAIL "+reason);
        Application.Quit(1);
        throw new InvalidOperationException(reason);
    }

    static IEnumerator Frames(int count)
    {
        while(count-->0) yield return null;
    }

    IEnumerator Tap(Key key)
    {
        keys=new KeyboardState(key);
        yield return null;
        keys=default;
        yield return null;
    }


    // Isolated conditions, on a separate save from all mileage tests.
    IEnumerator Recovery()
    {
        run.Abandon();
        var driver=game.driver;
        var wheel=driver.frontLeftWheelCollider;
        yield return Tap(Key.LeftCtrl);
        yield return Tap(Key.LeftCtrl);
        input=new GamepadState{rightTrigger=.28f};
        yield return Frames(8);
        float partial=-wheel.motorTorque/driver.horsePower;
        Check(partial>.08f && partial<.5f,"analog reverse "+partial);
        input=new GamepadState{rightTrigger=1};
        yield return Frames(4);
        Check(-wheel.motorTorque/driver.horsePower>.8f,"full reverse");
        input=default;

        IEnumerator Park(int site)
        {
            input=new GamepadState{leftTrigger=1};
            var p=Basin.Sites[site].Center+Vector3.up*.32f;
            truck.position=p;
            truck.rotation=Quaternion.identity;
            truck.transform.SetPositionAndRotation(p,truck.rotation);
            truck.linearVelocity=truck.angularVelocity=Vector3.zero;
            driver.currentGear=Ezereal.AutomaticGears.Drive;
            Physics.SyncTransforms();
            game.ResetChase();
            yield return Frames(60);
            input=default;
            yield return Frames(4);
            run.Inspect();
            Check(run.AtDesk && run.Stop==site,$"park at {site}   {truck.position}   {truck.linearVelocity}");
        }
        yield return Park(0);
        truck.linearVelocity=Vector3.forward*((driver.maxForwardSpeed+12)/3.6f);
        input=new GamepadState{leftStick=Vector2.right};
        yield return Frames(12);
        Check(truck.linearVelocity.magnitude*3.6f>driver.maxForwardSpeed && wheel.steerAngle>1,"downhill steering");
        Debug.Log($"ROAD reverse {partial:P0}   downhill steering {wheel.steerAngle:F1} deg");

        yield return Park(0);
        data.money=Career.GearCost[Career.Winch];
        Check(run.Purchase(Rig.Names.Length+Career.Winch) && data.money==0,"winch purchase "+run.Message+" scrip "+data.money);
        data.rig.fuel=0;
        run.Rig.Refresh();
        truck.position=new Vector3(0,2.35f,0);
        truck.rotation=Quaternion.Euler(0,0,180);
        truck.transform.SetPositionAndRotation(truck.position,truck.rotation);
        Physics.SyncTransforms();
        yield return Frames(78);
        game.ResetChase();
        yield return Frames(8);
        Check(truck.transform.up.y<0,"inverted");
        keys=new KeyboardState(Key.V);
        yield return Frames(10);
        Check(run.Pulling,"cable attached");
        for(int n=0;n<192 && truck.transform.up.y<.89f && run.Pulling;n++) yield return null;
        keys=default;
        yield return Frames(100);
        Check(!run.Pulling && truck.transform.up.y>.77f && data.rig.fuel==0 && !driver.isStarted,"winch on dead engine");

        int trials=0;
        for(int id=0;id<Basin.Sites.Length;id++)
        {
            if(data.FuelPrice(id)>0) continue;
            foreach(bool direct in new[]{false,true})
            {
                yield return Park(id);
                data.shortest=direct;
                int pump=run.NearestPump();
                var offer=DispatchBook.Order(id,pump,4,FreightClass.Heavy,"relief","test","test",false);
                Check(run.Take(offer),"load at "+id);
                yield return Frames(24);
                data.money=0;
                data.rig.fuel=0;
                run.Rig.Refresh();
                Check(run.TowStop==id,"no unearned delivery "+id);
                run.Rescue();
                yield return Frames(44);
                run.Inspect();
                var trip=new Itinerary();
                trip.Plan(run.NearestPump(),direct);
                trip.Follow(Basin.Sites[id].pos);
                float needed=run.Rig.Estimate(trip,offer.Weight);
                Check(run.Stop==id && !run.CanClaim && run.Aboard==4 && data.assisted && data.money==0 &&
                    data.rig.fuel>needed+1.8f && driver.isStarted && Records.Load().load!=null,"relief from "+id);
                Debug.Log($"ROAD relief   {Basin.Sites[id].name}   {data.rig.fuel:F1} L   to pump {needed:F1} L");
                run.Abandon();
                trials++;
            }
        }
        Debug.Log($"ROAD PASS   reverse, downhill steering, empty-tank winch   {trials} loaded relief tests");
    }

    IEnumerator Start()
    {
        yield return Frames(10);
        bool resume=works || trade;
        Check((Records.Load()!=null)==resume,resume?"continue the main test save":"use a fresh XDG_CONFIG_HOME");
        InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        keyboard=InputSystem.AddDevice<Keyboard>();
        pad=InputSystem.AddDevice<Gamepad>();
        Time.captureDeltaTime=.02f;
        Application.targetFrameRate=-1;
        yield return Frames(5);
        yield return Tap(Key.Home);
        UnityEngine.Random.InitState(1447);
        yield return Tap(Key.Enter);
        yield return Frames(20);
        game=FindAnyObjectByType<HaulTrial>();
        run=game.Run;
        Check(run && run.Fresh!=resume && run.Saved,"new career or resumed main record");
        truck=run.Truck;
        data=run.Data;
        if(resume)
        {
            Time.captureDeltaTime=.04f;
            if(trade) yield return Trade();
            else yield return Projects();
            Application.Quit();
            yield break;
        }
        data.shortest=shortcut;
        yield return Tap(Key.Enter);
        yield return Frames(40);
        Check(run.Aboard==1 && data.load.story,"load first consignment");
        if(recovery)
        {
            yield return Recovery();
            Application.Quit();
            yield break;
        }
        Debug.Log($"ROAD start   seed {data.seed}   shortest {shortcut}");
        Time.captureDeltaTime=.04f;
        for(int chapter=0;chapter<DispatchBook.Chapters;chapter++)
        {
            var offer=DispatchBook.Chapter(chapter,shortcut);
            Check(run.Stop==offer.from && data.chapter==chapter,"wrong dispatch office");
            // The second driver takes the longer final delivery on a stock
            // tank. Break the northern stretches at Cinder as dispatch advises.
            bool refuel=shortcut && (chapter==9 || chapter==14);
            if(chapter!=0)
            {
                if(!shortcut && data.Workshop(run.Stop)) Upgrade();
                if(run.Price>0) run.BuyFuel(true);
            }
            if(refuel) yield return Leg(offer,run.NearestPump(),true);
            yield return Leg(offer,offer.to,!refuel);
            int receipt=run.Payout, wallet=data.money;
            Check(run.Deliver() && data.money>=wallet+receipt && receipt>0,"delivery settlement");
            var disk=Records.Load();
            Check(run.Saved && disk!=null && disk.money==data.money && disk.chapter==chapter+1 &&
                disk.load==null,"save round trip");
        }
        Check(data.quiet==shortcut && data.tows==0 && data.rig.metres>23500,"ending or unplanned recovery");
        Debug.Log($"ROAD PASS   {data.jobs} deliveries   {data.rig.metres:0} m   {data.money} sc   {repacks} repacks");
        Application.Quit();
    }

    // Continue the first driver's actual record. Spend only campaign earnings
    // and collected commissions, including all empty runs to the suppliers.
    IEnumerator Projects()
    {
        Check(run.Stop==0 && data.chapter==DispatchBook.Chapters && data.jobs==15 && data.restored==0,"wrong save");
        double start=data.rig.metres;
        for(int i=0;i<Career.AwardCount;i++) if(run.Ready(i)) run.Collect(i);
        Debug.Log($"ROAD works   starting balance {data.money} sc");
        foreach(int site in new[]{PublicWorks.Port,PublicWorks.ArrayHill,PublicWorks.Kiln})
        {
            for(int stage=0;stage<2;stage++)
            {
                var shipment=PublicWorks.Shipment(site,stage);
                if(run.Price>0) run.BuyFuel(true);
                if(site==PublicWorks.ArrayHill && stage==0)
                {
                    yield return Leg(null,4,true);
                    Check(run.BuyFuel(true),"Iron Market diesel");
                }
                if(site==PublicWorks.ArrayHill && stage==1)
                {
                    yield return Leg(null,1,true);
                    Check(run.BuyFuel(true),"Cinder diesel");
                }
                if(run.Stop!=shipment.from) yield return Leg(null,shipment.from,true);
                if(run.Price>0 && run.FullFee>0) Check(run.BuyFuel(true),"fuel at supplier");
                int balance=data.money-data.Share(site);
                yield return Leg(shipment,site,true);
                Check(data.money<=balance && run.Deliver(),"sign works");
                var record=Records.Load();
                Check(run.Saved && record!=null && record.WorkStage(site)==stage+1 && record.Share(site)==0 &&
                    record.money==data.money && record.chapter==15 && record.load==null,"works on disk");
            }
            if(site==PublicWorks.Port) Check(run.Purchase(Rig.Names.Length+Career.Winch),"fit winch at Reed Port");
            else Check(run.Price==3 && run.NearestPump()==site && run.BuyFuel(true),"reopened pump");
            Debug.Log($"ROAD reopened   {Basin.Sites[site].name}   {data.money} sc");
        }
        Check(data.jobs==21 && data.restored==PublicWorks.All && data.tows==0,"public works");
        Debug.Log($"ROAD PASS   6 works loads   {data.rig.metres-start:0} m   {data.money} sc   {repacks} repacks");
    }

    IEnumerator Trade()
    {
        Check(run.Stop==PublicWorks.Kiln && data.restored==PublicWorks.All &&
            data.customers==0 && data.tradeBalance==0,"resume after works");
        double start=data.rig.metres;
        int n=0,net=0;
        foreach(int buyer in new[]{6,5,9,4,7,8,2,0,1,3})
        {
            if(run.Price>0 && run.FullFee>0) Check(run.BuyFuel(true),"diesel at market");
            int size=1+n++%4;
            var stock=Exchange.Manifest(run.Stop,buyer,size,Exchange.Edition(data,run.Day));
            int paid=Exchange.Cost(stock);
            Check(data.money>=paid,"working capital");
            yield return Leg(stock,buyer,true);
            int sales=run.Payout;
            net+=sales-paid;
            Check(run.CanClaim && run.Deliver(),"sale");
            var disk=Records.Load();
            Check(run.Saved && disk!=null && disk.money==data.money && disk.tradeBalance==net &&
                Waybill.Count(disk.customers)==n && disk.load==null,"trade receipt");
        }
        Check(data.jobs==31 && data.chapter==15 && data.tows==0 && net>0 &&
            run.Painted(Career.TradePaint),"exchange reward");
        run.Respray(Career.TradePaint);
        Check(Records.Load().paint==Career.TradePaint,"paint applied");
        Debug.Log($"ROAD PASS   {n} sales   {data.rig.metres-start:0} m   {net} sc margin before fuel and streaks   {repacks} repacks");
    }

    void Upgrade()
    {
        if(data.rig.levels[4]==0) Check(run.Purchase(4),"saddle tank");
        for(int level=0;level<Rig.MaxLevel;level++)
            foreach(int item in new[]{5,1,0,2,3})
                if(data.rig.levels[item]==level && data.money>Rig.Cost(item,level)+260)
                    Check(run.Purchase(item),"hardware "+item);
        if(data.rig.condition<77) run.Repair();
    }

    IEnumerator Leg(Freight job,int target,bool atSender)
    {
        var road=new Itinerary();
        road.Plan(target,shortcut);
        road.Follow(Basin.Sites[run.Stop].pos);
        var points=new List<Vector2>();
        for(int k=1;k<road.path.Count;k++)
        {
            var a=road.path[k-1];
            var b=road.path[k];
            for(float d=0;d<Vector2.Distance(a,b);d++) points.Add(Vector2.MoveTowards(a,b,d));
        }
        points.Add(road.path[^1]);
        if(data.chapter!=0)
        {
            if(!atSender) Check(run.BuyFuel(true),"northern diesel");
            FaceExit(points[12]-points[0]);
            yield return Frames(18);
            run.Inspect();
            if(atSender && job!=null) Check(run.Take(job),"accept "+job.title);
            if(job==null || target!=job.to) run.Pin(target);
            yield return Frames(14);
        }
        yield return Drive(points);
        input=new GamepadState {leftTrigger=1};
        yield return Frames(17);
        input=default;
        yield return Frames(3);
        run.Inspect();
        string label=job==null?"empty":works || trade?job.title:(data.chapter+1).ToString("00");
        Debug.Log($"ROAD {label}   {Basin.Sites[target].name}   {data.rig.fuel:0.0} L   {run.Aboard}/{job?.count??0}   {run.Condition:0}%");
        Check(run.AtDesk && run.Stop==target && data.rig.fuel>0,"arrival");
        if(job!=null && run.Aboard!=job.count)
        {
            Check(run.Repack(),"repack");
            repacks++;
        }
    }

    // Rotate in place in the stopped yard between legs. At the fuel break
    // carry the load through exactly the same rotation. Never change truck
    // position, or intervene in body or wheel physics during a drive.
    void FaceExit(Vector2 dir)
    {
        var rotation=Quaternion.LookRotation(new Vector3(dir.x,0,dir.y));
        var change=rotation*Quaternion.Inverse(truck.rotation);
        for(int i=0;i<(data.load?.count??0);i++)
        {
            var box=game.crates[i];
            box.position=truck.position+change*(box.position-truck.position);
            box.rotation=change*box.rotation;
            box.transform.SetPositionAndRotation(box.position,box.rotation);
            box.linearVelocity=box.angularVelocity=Vector3.zero;
        }
        truck.rotation=rotation;
        truck.transform.rotation=rotation;
        truck.linearVelocity=truck.angularVelocity=Vector3.zero;
        Physics.SyncTransforms();
        game.ResetChase();
    }

    // Pure pursuit with a slower target speed for hairpins, rough surfaces
    // and the approach to an office. Input goes through the normal bindings.
    IEnumerator Drive(List<Vector2> points)
    {
        int index=0,stalled=0;
        var car=game.driver;
        for(int frame=0;frame<32000;frame++)
        {
            var p=Basin.XZ(truck.position);
            int previous=index;
            float best=float.MaxValue;
            for(int k=Max(0,index-5),end=Min(points.Count,index+12);k<end;k++)
            {
                float sq=(points[k]-p).sqrMagnitude;
                if(sq<best) { best=sq; index=k; }
            }
            stalled=index==previous?stalled+1:0;
            Check(frame<=175 || (stalled<=140 && best<=245 && truck.transform.up.y>.25f),
                $"off line or stalled at {p}");
            float speed=Vector3.Dot(truck.linearVelocity,truck.rotation*Vector3.forward);
            float left=Vector2.Distance(p,points[^1]);
            if(left<20 && run.Stopped && speed<.19f) yield break;
            int look=index;
            while(look<points.Count-1 && Vector2.Distance(p,points[look])<Clamp(speed*.65f+3,6.7f,16)) look++;
            var vector=points[look]-p;
            Vector3 local=Quaternion.Inverse(truck.rotation)*new Vector3(vector.x,0,vector.y);
            float steer=Atan2(2*3.4f*local.x,Max(1,local.sqrMagnitude))*Rad2Deg;
            float factor=1-InverseLerp(20,car.maxForwardSpeed,speed*3.6f);
            float turn=Clamp(steer/Max(.1f,factor)/car.maxSteerAngle,-1,1);
            float bend=0;
            for(int k=index;k<index+38 && k<points.Count-12;k+=4)
            {
                int a=Max(0,k-12);
                if(k>a) bend=Max(bend,Vector2.Angle(points[k]-points[a],points[k+12]-points[k]));
            }
            float cruise=run.Rig.Surface switch {0=>12,1=>10,_=>7.4f};
            float goal=Min(cruise,Min(Lerp(13,4,InverseLerp(7,75,bend)),Sqrt(3.4f*Max(0,left-4))));
            float power=Clamp01(.12f+(goal-speed)*.65f);
            float brake=Clamp01((speed-goal)*.4f);
            if(left<4.5f || left<20 && speed<.38f) { brake=1; power=turn=0; }
            float stick=Abs(turn)<.005f?0:Sign(turn)*(.13f+Abs(turn)*.78f);
            input=new GamepadState {leftStick=new Vector2(stick,0),rightTrigger=power,leftTrigger=brake};
            yield return null;
        }
        Check(false,"time limit");
    }
}
