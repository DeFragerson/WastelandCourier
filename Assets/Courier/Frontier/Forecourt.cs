using UnityEngine;
using static Courier.TerminalDisplay;

namespace Courier
{
    public sealed partial class Career
    {
        const float BatchTime=.85f;
        readonly Transform[] hose=new Transform[12];
        bool nearPump, connected, inReach;
        int spent;
        float given, elapsed;
        Vector3 nozzle, filler;

        // Match the 0.1 litre precision of the meter. An instant of idling
        // after a full fill shouldn't lead to another charge.
        static int Charge(float litres,float rate)
        {
            float tenths=Mathf.Round(litres*10);
            return tenths<=0?0:Mathf.CeilToInt(tenths*rate*.1f);
        }

        // When accepting a consignment, check the first leg against the
        // *new* payload. The live wheels still see the empty truck here.
        internal float Departure(Freight job,out string advice)
        {
            var trip=new Itinerary();
            if(job.Steps==0) trip.Plan(job.to,Data.shortest);
            else trip.Plan(Itinerary.Point,Data.shortest,StagePoint(job,0));
            var origin=Basin.XZ(Truck.position);
            trip.Follow(origin);
            float load=job.task==FieldTask.Salvage?0:job.Weight;
            float litres=Rig.Estimate(trip,load);
            // Allow for the empty run out of a dry yard. Otherwise a
            // comfortable arrival can mean a stranding on the next job.
            float escape=0;
            bool openingPump=job.task==FieldTask.Works && job.first==1 && job.to!=PublicWorks.Port;
            if(job.Steps==0 && !openingPump && Data.FuelPrice(job.to)==0)
            {
                var yard=Basin.Sites[job.to].pos;
                trip.Plan(NearestPump(yard),Data.shortest);
                trip.Follow(yard);
                escape=Rig.Estimate(trip,0);
            }
            float fuel=Data.rig.fuel, minimum=litres+escape+1.5f;
            if(fuel>=minimum) advice="";
            else if(Price>0) advice="Fill up here before departure.";
            else if(fuel+Data.reserve>=minimum) advice="Transfer fuel from your reserve before departure.";
            else
            {
                int near=NearestPump();
                trip.Plan(near,Data.shortest);
                trip.Follow(origin);
                string stop=Basin.Sites[near].name;
                float need=Rig.Estimate(trip,load);
                advice=need<=fuel && escape>0 && fuel>=litres ?
                    $"Pin {stop} en route. Allow ~{escape:0.0} L after delivery." :
                    need<=fuel ? $"Fuel stop needed. Pin {stop} on the map." :
                    need<=fuel+Data.reserve ? $"Use your reserve and refuel at {stop}." :
                    $"Nearest diesel at {stop} needs ~{need:0.0} L. Tow available.";
            }
            return litres;
        }

        void Couple()
        {
            connected=true;
            given=elapsed=spent=0;
            Vector3 last=nozzle;
            float sag=Mathf.Max(.36f,(filler-nozzle).magnitude*.18f);
            for(int i=0;i<hose.Length;i++)
            {
                if(!hose[i]) hose[i]=NewLine("Forecourt hose");
                float t=(i+1f)/hose.Length;
                var p=Vector3.Lerp(nozzle,filler,t);
                p.y=Mathf.Max(Landscape.Height(p.x,p.z)+.081f,p.y-4*sag*t*(1-t));
                var segment=hose[i];
                segment.SetPositionAndRotation((last+p)*.5f,Quaternion.FromToRotation(Vector3.up,p-last));
                float w=i==0 || i==hose.Length-1?.15f:.071f;
                segment.localScale=new Vector3(w,(p-last).magnitude*.5f+.023f,w);
                segment.gameObject.SetActive(true);
                last=p;
            }
        }

        internal void EndPump()
        {
            if(!connected) return;
            connected=false;
            foreach(var link in hose) link.gameObject.SetActive(false);
            if(spent==0) return;
            Record($"self service / {given:0.0} L",-spent);
            Notify($"+{given:0.0} litres   /   -{spent} sc","accept");
            Save();
        }

        void Forecourt()
        {
            nearPump=false;
            if(Foot.Walking && AtDesk && Price>0 && !LookingThroughLens && !Foot.Hands.CanAct)
            {
                var eye=Game.chase.transform;
                var site=Basin.Sites[Stop].Center;
                var point=site+new Vector3(10.48f,1.55f,eye.position.z<site.z+18?16.56f:19.44f);
                if(connected) point=nozzle;
                var delta=point-eye.position;
                nearPump=delta.sqrMagnitude<16 && (connected || Vector3.Dot(eye.forward,delta.normalized)>.68f);
                if(nearPump && !connected)
                {
                    nozzle=point;
                    float side=Truck.transform.InverseTransformPoint(nozzle).x<0?-1:1;
                    filler=Truck.transform.TransformPoint(side*1.04f,.58f,-.42f);
                    inReach=(filler-nozzle).sqrMagnitude<=15*15;
                    if(inReach && Data.money>0 && FullFee>0 && Game.Keys.Pressed(Bind.Grab)) Couple();
                }
            }
            if(!connected) return;
            if(!nearPump || !Game.Keys.Held(Bind.Grab)) { EndPump(); return; }
            elapsed+=Time.deltaTime;
            if(elapsed<BatchTime) return;
            float rate=Price*.75f;
            float amount=Mathf.Min(4,Mathf.Min(Rig.Capacity-Data.rig.fuel,Data.money/rate));
            int cost=Mathf.Min(Data.money,Charge(amount,rate));
            if(cost<=0) { EndPump(); return; }
            Data.rig.fuel+=amount;
            Data.money-=cost;
            spent+=cost;
            given+=amount;
            elapsed-=BatchTime;
            Rig.Refresh();
            Rig.Chime("fuel");
            if(Data.pin==Stop) Pin(-1);
            if(Data.money<=0 || FullFee==0) EndPump();
        }

        internal void PumpDisplay(TerminalDisplay t)
        {
            if(!nearPump) return;
            var key=Game.Keys.Name(Bind.Grab,HaulTrial.UsingPad);
            string action=connected?$"+{given:0.0} L    /    -{spent} sc":
                !inReach?"park beside the fuel island":FullFee==0?"tank full":
                Data.money==0?"out of scrip":$"hold [{key}]  /  4 L for {Price*3} sc";
            Bar(414,416,452,87,Ink);
            t.Center(640,440,17,"D-2   /   self service",Green,432);
            t.Center(640,472,18,action,Paper,429);
            Bar(414,497,452*Data.rig.fuel/Rig.Capacity,6,Green);
            if(connected) Bar(414,416,452*elapsed/BatchTime,5,Amber);
        }
    }
}
