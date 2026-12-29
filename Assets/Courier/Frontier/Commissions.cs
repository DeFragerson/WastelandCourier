using UnityEngine;

namespace Courier
{
    // The driver can claim each field stipend once. Requirements come from
    // ordinary play, including the open-ended service after the last chapter.
    public sealed partial class Career
    {
        internal const int AwardCount=12;
        public (string title,string description,int amount,int progress,int required) Award(int index) => index switch {
            0=>("white gloves","Deliver one hand-loaded consignment without calling for help.",90,Data.handJobs,1),
            1=>("glass road","Complete three clean deliveries in a row. Return every case at 95% condition or better.",110,Data.best,3),
            2=>("night shift","Make three deliveries between 20:00 and 05:00.",125,Data.nights,3),
            3=>("all frequencies","Log the ten district stops.",240,Waybill.Count(Data.visited),Basin.Sites.Length),
            4=>("meter reader","Record six different drifts on the road.",150,Waybill.Count(Data.encounters),6),
            5=>("dead letters","Recover six of the lost post sacks on foot.",150,Waybill.Count(Data.caches),6),
            6=>("a light left on","Carry the last message from Northstar.",350,Data.chapter,DispatchBook.Chapters),
            7=>("roadmaster","Complete 24 contracts on any line.",450,Data.jobs,24),
            9=>("good neighbour","Help four travellers at roadside flags. Approach on foot with empty hands.",100,Data.favours,4),
            10=>("special delivery","Finish the field order at every office in the basin.",475,Waybill.Count(Data.surveyed),Basin.Sites.Length),
            11=>("faces on the line","Photograph the ten keepers at their dispatch windows. Finish the album for the district archive.",280,Waybill.Count(Data.plates & ((1<<KeeperCount)-1)),KeeperCount),
            _=>("return to sender","Search every lost post sack.",600,Waybill.Count(Data.caches),Basin.Finds.Length)
        };

        internal bool Earned(int i) => (Data.badges & 1<<i)!=0;
        internal bool Ready(int i)
        {
            var entry=Award(i);
            return !Earned(i) && entry.progress>=entry.required;
        }
        internal int Due()
        {
            int count=0;
            for(int i=0;i<AwardCount;i++) if(Ready(i)) count++;
            return count;
        }

        internal void Collect(int i)
        {
            if(!Ready(i)) { Deny(Earned(i)?"already paid":"commission incomplete"); return; }
            var entry=Award(i);
            Data.badges|=1<<i;
            Post(entry.title,entry.amount);
            Notify(entry.title+"   /   +"+entry.amount+" sc","paid");
            Save();
        }

        internal string SupplyTip()
        {
            if(Data.rig.fuel<7) return "Low fuel. Transfer your reserve or pin the closest pump on the chart.";
            if(Stop==1 && Data.chapter==1 && Data.FuelPrice(PublicWorks.Kiln)==0) return "Fill up at Cinder. The next three receivers have no pumps.";
            if(Stop==4 && Data.chapter==7 && Data.FuelPrice(PublicWorks.ArrayHill)==0) return "Plan a stop at Cinder on the north run. Check your tank before leaving.";
            if(Data.jobs==2 && Data.sponsored==0) return "Now a carrier. Check works to reopen a pump or workshop on the line.";
            if(Data.jobs==6 && Data.customers==0) return "Outrider licence issued. Trade lets you buy stock and pick your own buyer.";
            if(Due()>0) return "A field stipend is ready. Check commissions in dispatch.";
            if(Data.jobs<2) return "Open dispatch at the receiver to collect. Keep all cases in the bed.";
            return "";
        }
    }
}
