using System;

namespace Courier
{
    // Two signed waybills reopen a yard. Site IDs are stable save keys.
    // All service queries read the driver's record, never the global road data.
    public static class PublicWorks
    {
        public const int Kiln=3, ArrayHill=8, Port=9;
        public const int All=(1<<Kiln)|(1<<ArrayHill)|(1<<Port);
        public static readonly int[] Sites={Kiln,ArrayHill,Port};
        public static int Cost(int site)=>site switch { Kiln=>440, ArrayHill=>525, Port=>395, _=>0 };
        public static string Benefit(int site)=>site==Port?"workshop":"diesel at 3 sc/L";
        public static string NoteId(int site,int stage)=>"works."+site+"."+stage;

        public static Freight Shipment(int site,int phase)
        {
            Freight Load(int from,int count,FreightClass kind,string title,string brief,string reply)
            {
                var f=DispatchBook.Order(from,site,count,kind,title,brief,reply,false);
                f.task=FieldTask.Works;
                f.first=phase;
                // The district pays a mileage allowance. The driver owns a share
                // of the equipment and keeps it even if a shipment is returned.
                f.pay=55+UnityEngine.Mathf.RoundToInt(f.length*.018f);
                return f;
            }

            return (site,phase) switch {
                (Kiln,0)=>Load(1,4,FreightClass.Heavy,"a vein of oil",
                    "Vera is firing the old retort. Bring the tank sections from Cinder and she'll set aside the first draw of diesel for the western road.",
                    "Vera rolls a tank over the scales. Something rolls the other way inside. She marks it full and calls Longwave for a meter."),
                (Kiln,1)=>Load(2,2,FreightClass.Fragile,"sight glasses",
                    "Yuri has two flow meters from a ship that ran ashore on the hill. Keep the glasses padded. The night shift is waiting at Kiln Nine.",
                    "A coin runs down the slot. The needle jumps. The first driver in line has a four-mile walk behind him and an empty tin in each hand."),
                (ArrayHill,0)=>Load(7,3,FreightClass.Heavy,"six fathoms",
                    "Dima can spare a length of heated pipe. Haul it from the dam to the high yard at Northstar before the rock freezes over.",
                    "The pipe goes six fathoms down and comes up warm. Sol sits with his back against it until the sun comes out."),
                (ArrayHill,1)=>Load(4,4,FreightClass.Sealed,"polar diesel",
                    "Lev has found a priming pump with the seals still on it and three drums of winter mix. The driver who brings them gets to turn the key.",
                    "Sol turns the dish away from the shed. A row of amber lamps comes on and the pump starts ticking. The northern road has fuel again."),
                (Port,0)=>Load(0,3,FreightClass.General,"open the loft",
                    "Mara wants to turn the net loft into a workshop. Nell has found a set of chain blocks and two long boxes of tools at Switchyard.",
                    "Mara hoists the first engine onto the bench. It used to run the ferry. The work order is for tomorrow morning, twelve years ago."),
                (Port,1)=>Load(5,2,FreightClass.Express,"a blue flame",
                    "Bring two welding bottles from The Siphon. The ferry crew will stay after the last shift to put the doors on the new garage.",
                    "At closing time Mara slides the doors open again. A truck is waiting with a broken axle. There's a line of little wet footprints on the step."),
                _=>null
            };
        }

        internal static bool Valid(Waybill data)
        {
            if((data.sponsored & ~All)!=0 || (data.framed & ~data.sponsored)!=0 ||
                (data.restored & ~data.framed)!=0) return false;
            var f=data.load;
            if(f?.task!=FieldTask.Works) return true;
            if(f.story || (data.sponsored & 1<<f.to)==0 || data.WorkStage(f.to)!=f.first) return false;
            var plan=Shipment(f.to,f.first);
            return plan!=null && f.from==plan.from && f.count==plan.count && f.kind==plan.kind;
        }
    }

    public sealed partial class Career
    {
        OutpostLife yards;

        bool StartWorks(Freight order)
        {
            if(Data.Rank<1) return Deny("complete two jobs to sponsor a yard");
            int site=order.to;
            if(PublicWorks.Cost(site)==0 || Data.WorkStage(site)!=order.first || order.first>=2)
                return Deny("that order is closed");
            int cost=Data.Share(site);
            if(cost>0)
            {
                if(!Spend(cost)) return false;
                Data.sponsored|=1<<site;
                Post("shares / "+Basin.Sites[site].name,-cost);
            }
            return true;
        }

        void SignWorks(Freight order)
        {
            int site=order.to;
            if(order.first==0) Data.framed|=1<<site;
            else Data.restored|=1<<site;
            yards.SetWorks(site,Data.WorkStage(site));
            Game.State.player.UnlockEntry(PublicWorks.NoteId(site,order.first));
            Array.Find(Game.Journal,e=>e.id=="place."+site).body=FieldNotes.YardNote(Data,site);
        }

        internal string WorksTip(int site)
        {
            int stage=Data.WorkStage(site);
            if(stage==2) return Basin.Sites[site].name+" is open for "+PublicWorks.Benefit(site)+". Check the map for the new service.";
            int from=PublicWorks.Shipment(site,stage).from;
            return "First load signed. Collect the final shipment at "+Basin.Sites[from].name+" on the works page.";
        }
    }
}
