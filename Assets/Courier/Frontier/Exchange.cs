using UnityEngine;

namespace Courier
{
    // A paper price sheet is good for the life of the load. Keep the edition
    // on the waybill so crossing midnight or reopening the game can't reroll it.
    public static class Exchange
    {
        static readonly (string name,int price,FreightClass kind,string note)[] Goods={
            ("paraffin candles",55,FreightClass.General,"Nell saves the ends of every candle in the sorting hall. Each new wick has a street name printed on it."),
            ("stove fuel",74,FreightClass.Sealed,"A blue flame and no smoke. Petra pours the first measure of every batch on the ground for luck."),
            ("glass diodes",86,FreightClass.Fragile,"One tray holds more voices than a town. Yuri packs each diode in a different page of the telephone book."),
            ("enamel tiles",61,FreightClass.Heavy,"Vera fires these after the last shift. Set them in running water and the old street grid comes up in green."),
            ("treadle parts",63,FreightClass.Heavy,"The market has a row of sewing machines that keep working through a blackout. Lev can sell every spare wheel."),
            ("mineral salts",50,FreightClass.General,"White crystals from the settling ponds. The salt keeps its heat long enough to warm a cold bed."),
            ("sleeping draught",92,FreightClass.Fragile,"Ada counts the little brown bottles twice. She says people have been sleeping in shifts since the flood."),
            ("copper cable",81,FreightClass.Heavy,"The lock crew recovers a length of wire from the river every morning. A different colour of insulation each time."),
            ("barometer glass",78,FreightClass.Fragile,"Sol ships the needles separately. Leave one in overnight and the whole batch starts ticking at once."),
            ("smoked char",68,FreightClass.Sealed,"The smokehouse burns strips of the old pier. On a clear day you can smell supper all the way to the dam.")
        };
        public static int Edition(Waybill record,int day) =>
            (int)((record.seed+day*67L+record.jobs*43L)%999983);
        public static int Cost(Freight f)=>Goods[f.from].price*f.count;
        public static string Stock(int from)=>Goods[from].name;
        public static int Unit(int from)=>Goods[from].price;
        public static string Market(Freight f)
        {
            // There is one shortage and one glut among the other nine towns.
            int slot=(f.to-f.from+9)%10;
            int demand=(f.edition+f.from*7)%9;
            return slot==demand?"shortage":slot==(demand+4)%9?"surplus":"steady";
        }

        public static Freight Manifest(int from,int to,int count,int edition)
        {
            var goods=Goods[from];
            var town=Basin.Sites[to];
            string reply=town.keeper+(to switch {
                0=>" pays out of the night till. The receipt comes out warm, with the ink still running.",
                1=>" loads the stock onto a trolley. There are four rings on the desk where the cups stood.",
                2=>" stacks the goods beside a humming cabinet. A second signature appears below his.",
                3=>" wipes both hands on a clean rag before counting the scrip. For a minute the yard is quiet.",
                4=>" has a row of buyers waiting. They all have the same little stamped tin to carry their change.",
                5=>" keeps weight in one ledger and value in another. Both books are wrapped in oilcloth.",
                6=>" passes the goods through the ward door. Someone inside slips you a packet of boiled sweets.",
                7=>" sets the cases on the scale. A long chain rattles overhead and your payment comes down in a bucket.",
                8=>" reads the numbers into the radio. A burst of static, then a small voice says thank you.",
                _=>" ties a blue rag around each handle. The goods will be on the first boat out tomorrow."
            });
            var f=DispatchBook.Order(from,to,count,goods.kind,goods.name,goods.note,reply,false);
            f.task=FieldTask.Trade;
            f.edition=edition;
            float metres=Vector2.Distance(Basin.Sites[from].pos,town.pos);
            int basis=Market(f) switch {"shortage"=>68,"surplus"=>-32,_=>24};
            int variation=(edition*31+from*19+to*29)%17-8;
            int margin=basis+Mathf.RoundToInt(metres*.019f)+variation;
            f.pay=count*(goods.price+margin);
            return f;
        }

        internal static bool Valid(Waybill record)
        {
            if((uint)record.customers>=1<<Goods.Length) return false;
            var f=record.load;
            if(f?.Trading!=true) return true;
            if(record.Rank<2 || f.story || f.edition<0 || f.edition>=999983) return false;
            var quote=Manifest(f.from,f.to,f.count,f.edition);
            return quote.kind==f.kind && quote.title==f.title && quote.pay==f.pay;
        }
    }

    public sealed partial class Career
    {
        bool BuyStock(Freight f)
        {
            if(Data.Rank<2) return Deny("outrider licence required   /   six deliveries");
            if(Exchange.Edition(Data,Day)!=f.edition) return Deny("outdated prices   /   check trade");
            int investment=Exchange.Cost(f);
            if(!Spend(investment)) return false;
            Post("stock / "+f.title,-investment);
            Data.tradeBalance-=investment;
            return true;
        }

        internal bool ChooseBuyer(int site)
        {
            var f=Data.load;
            if(f?.Trading!=true || site==f.from || site<0 || site>=Basin.Sites.Length) return false;
            // Only the buyer changes. Never restack, reapply the grace period,
            // release a strap, refund stock or change condition on a diversion.
            Data.load=Exchange.Manifest(f.from,site,f.count,f.edition);
            Pin(-1);
            Notify("buyer   /   "+Basin.Sites[site].name,"accept");
            Save();
            return true;
        }

        void SignTrade(Freight f)
        {
            Data.tradeBalance+=LastPay;
            Data.customers|=1<<f.to;
            if(Waybill.Count(Data.customers)==Basin.Sites.Length) Data.colors|=1<<TradePaint;
        }
    }
}
