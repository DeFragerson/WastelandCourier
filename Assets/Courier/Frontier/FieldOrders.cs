using UnityEngine;

namespace Courier
{
    public enum FieldTask { None, Salvage, Relay, Sample, Crossing, Works, Trade }

    // Optional jobs beyond the station boards. The origin is also the ID
    // printed in the driver's record, one commission from each office.
    public sealed partial class Career
    {
        public Freight FieldOrder(int site)
        {
            Freight Job(int to,FieldTask task,int a,int b,string name,string body,string answer)
            {
                int count=task==FieldTask.Sample?2:1;
                var kind=task==FieldTask.Salvage?FreightClass.Fragile:task==FieldTask.Relay?FreightClass.Express:FreightClass.Sealed;
                var f=DispatchBook.Order(site,to,count,kind,name,body,answer,false);
                f.task=task;
                f.first=a; f.second=b;
                f.length=FieldDistance(f);
                f.pay=155+Mathf.RoundToInt(f.length*.079f);
                return f;
            }

            return site switch {
                0=>Job(1,FieldTask.Salvage,0,0,"the broken lamp",
                    "A light fell out of the sky near Parcel 14. Find the blue case by the post sack, load it by hand and bring it to Petra.",
                    "Petra fits the lamp above the window. A little heat comes through the glass even with the switch off."),
                1=>Job(4,FieldTask.Relay,0,5,"southbound edition",
                    "Take tomorrow's newspaper to Nell, then Ilya. Get both office stamps and drive the proof to Iron Market before the ink dries.",
                    "Lev opens the press. Inside is an edition with your truck on the cover, printed before you left."),
                2=>Job(8,FieldTask.Sample,1,2,"weather in reverse",
                    "Two field recorders. Take a slow reading inside each marked drift. Sol wants to know what rain sounds like on the way up.",
                    "For the first time the chart and the kitchen barometer agree. Sol leaves the door open all night."),
                3=>Job(6,FieldTask.Salvage,10,0,"second skin",
                    "Find the filters left at Jacket Camp. The sealed blue case is on the road side of the camp. Lift it aboard and bring it to the clinic.",
                    "Ada counts the filters twice. She gives one away to a man who has been standing outside since dawn."),
                4=>Job(0,FieldTask.Relay,7,1,"roll call",
                    "Bring the roll book to the dam and the fuel exchange. Each clerk must sign it before you return it to Nell.",
                    "Everyone reported in. Even the keeper of a lock that was dynamited years ago."),
                5=>Job(9,FieldTask.Sample,6,7,"brine and thunder",
                    "Carry two salt cells through the marked drifts. Ease down to a crawl inside each. Mara will trade a week's catch for the results.",
                    "Mara puts one cell to her ear. I hear the lap of water from where I'm standing."),
                6=>Job(3,FieldTask.Relay,5,0,"sealed rounds",
                    "The patients at the pumps and the depot need a visit. Collect a signature at each office. Vera will take the remaining ampoules.",
                    "Vera has set up a room for the night shift. For the first time the medicine chest is full."),
                7=>Job(2,FieldTask.Sample,0,8,"gate harmonics",
                    "Measure the two fields closest to the high road with Dima's tuning forks. Deliver them to the Longwave radio room.",
                    "Yuri leans one fork against the aerial. The windows of the tower ring in reply."),
                8=>Job(7,FieldTask.Salvage,12,0,"the clapper",
                    "Sol left a brass part at Last Bell. Pick up the blue case outside the chapel. Dima needs it for the reservoir alarm.",
                    "The bell can be heard from one end of the basin to the other. Then an answer from under the water."),
                _=>Job(5,FieldTask.Salvage,6,0,"proof of passage",
                    "Look for a blue case near Bird Blind. Load the old ferry register and take it through the lowlands to the water works.",
                    "Ilya spends the evening finding old friends on the list. One by one he reads out the names of their boats.")
            };
        }

        float FieldDistance(Freight f)
        {
            var tree=new Itinerary();
            float length=0;
            var p=Basin.Sites[f.from].pos;
            for(int n=0;n<f.Steps;n++)
            {
                var next=StagePoint(f,n);
                tree.Plan(Itinerary.Point,false,next);
                tree.Follow(p);
                length+=tree.distance;
                p=next;
            }
            tree.Plan(f.to,false);
            tree.Follow(p);
            return length+tree.distance;
        }

        internal Vector2 StagePoint(Freight job,int stage)
        {
            int id=stage==0?job.first:job.second;
            return job.task switch {
                FieldTask.Relay=>Basin.Sites[id].pos,
                FieldTask.Sample=>Basin.XZ(Fields[id].point),
                FieldTask.Crossing=>Mailbox,
                _=>Basin.Finds[id].pos
            };
        }

        public bool OnTask=>Data.load!=null && Data.stage<Data.load.Steps;
        public bool Recovering=>OnTask && Data.load.task==FieldTask.Salvage;
        public int Objective=>Data.stage==0?Data.load.first:Data.load.second;
        public bool NeedsStamp=>OnTask && (Data.load.task==FieldTask.Relay && Stop==Objective ||
            Crossing && CloseToPost);
        public string OrderStep=>Data.load.task switch {
            FieldTask.Relay=>"check in at "+Basin.Sites[Objective].name,
            FieldTask.Crossing=>"park at Bellwater and walk to the last post",
            FieldTask.Salvage=>"lift the blue case at "+Basin.Finds[Objective].name,
            _=>"hold under 14 km/h at "+Fields[Objective].Name+" for 4 s"
        };

        string TargetLabel=>Crossing?"Bellwater":Recovering?Basin.Finds[Objective].name:Fields[Objective].Name;
        Vector2 TargetPoint=>Data.fieldPin?Data.marker:Recovering?Basin.XZ(Game.crates[0].position):StagePoint(Data.load,Data.stage);
        int TargetId=>OnTask?Data.load.task==FieldTask.Relay?Objective:Itinerary.Point:
            Data.load?.to ?? (Next?.from ?? Itinerary.None);

        void StageSalvage()
        {
            var p=Basin.Finds[Data.load.first].pos;
            var hit=Basin.Nearest(p);
            var centre=Vector2.Lerp(hit.road.points[hit.index-1],hit.road.points[hit.index],hit.t);
            var dir=(p-centre).normalized;
            var place=p-dir*5.6f;
            var position=new Vector3(place.x,Landscape.Height(place.x,place.y)+.05f,place.y);
            var body=Game.crates[0];
            body.gameObject.SetActive(true);
            cases[0].Mark(Data.load);
            Pose(body,position,Quaternion.LookRotation(new Vector3(dir.x,0,dir.y)));
            Physics.SyncTransforms();
            CheckCases();
        }

        void StageDone(string message)
        {
            Data.stage++;
            Data.sampling=0;
            Pin(-1);
            Notify(message+"   /   next "+TargetName,"accept");
            Save();
        }
        public bool Stamp()
        {
            if(Crossing)
            {
                if(!CloseToPost || (Basin.XZ(Truck.position)-Mailbox).sqrMagnitude>38*38 ||
                    !Foot.Walking || Foot.Hands.Holding || Aboard<Data.load.count)
                    return Deny("park with both cases and walk up to the post box");
                StageDone("11:17   /   letter sealed");
                Broadcast(Data.quiet?"ada, love. your dad made the last boat.":"all stations. this is bellwater. we can see your lamps.");
                Rig.Chime("bell");
                return true;
            }
            if(!NeedsStamp || !AtDesk || Aboard<Data.load.count) return Deny("park at the next office with the case");
            StageDone("office stamped");
            return true;
        }

        // The on-road instruction and the timer must agree at the edge of a drift.
        string SampleBlock()
        {
            if(Foot.Walking) return "take the reading in the cab";
            if(Aboard!=Data.load.count) return "load every case first";
            if((Basin.XZ(Truck.position)-Basin.XZ(Fields[Objective].point)).sqrMagnitude>22*22)
                return "move within 22 m";
            return Truck.linearVelocity.magnitude*3.6f>=14?"slow below 14 km/h":"";
        }

        internal string SampleHint
        {
            get
            {
                string block=SampleBlock();
                return block!=""?block:$"hold <14 km/h   {Data.sampling:0.0}/4s";
            }
        }

        void FieldWork()
        {
            if(!OnTask) return;
            if(Recovering)
            {
                if(Aboard==1 && !Foot.Hands.Holding) StageDone("case loaded");
                return;
            }
            if(Data.load.task!=FieldTask.Sample) return;
            Data.sampling=SampleBlock()==""?Data.sampling+Time.deltaTime:0;
            if(Data.sampling>=4) StageDone("reading logged");
        }
    }
}
