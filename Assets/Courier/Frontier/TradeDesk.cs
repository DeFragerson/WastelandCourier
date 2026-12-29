namespace Courier
{
    internal sealed partial class DispatchDesk
    {
        int quantity=2;
        static string Signed(int value)=>$"{value:+0;-0;0} sc";
        bool Sell(Freight f)
        {
            if(run.Deliver()) receipt=f;
            return false;
        }

        string TradePrompt()=>Data.load!=null?
            "Sell only the cases aboard? This ends the run. Missing goods are forfeited.":
            "You own the goods. Lost cases and returned loads get no refund. The price sheet stays good until the sale.";

        string TradeReceipt(Freight f)
        {
            int buyers=Waybill.Count(Data.customers);
            int margin=run.LastPay-Exchange.Cost(f)-(Data.streak>=3?40:0);
            string progress=buyers==Basin.Sites.Length?"Copper verdigris finish earned.":$"{buyers} / 10 buyers served.";
            return $"Stock {Money(Exchange.Cost(f))}   /   margin {Signed(margin)}\n{progress}   Trade balance {Signed(Data.tradeBalance)}";
        }

        void TradePage()
        {
            var held=Data.load;
            if(Data.Rank<2 || held!=null && !held.Trading || held==null && !run.AtDesk)
            {
                string status=Data.Rank<2?"locked":held!=null?"busy":"off site";
                string next=Data.Rank<2?$"Outrider licence   /   {Data.jobs} of 6 deliveries signed.":
                    held!=null?"Finish your current shipment first.":"Park at any dispatch window to see today's sheet.";
                Add("district exchange",status,"ON YOUR OWN ACCOUNT",
                    "Buy one to four cases of local stock. Set your own route, change buyers on the road and keep the difference. Watch for shortages. Lost goods come out of your pocket.",
                    next+"\nSell to all ten buyers to earn copper verdigris paint.");
                return;
            }
            bool trading=held!=null;
            int from=held?.from??run.Stop;
            int count=held?.count??quantity;
            int edition=held?.edition??Exchange.Edition(Data,run.Day);
            bool manual=trading?Data.byHand:Data.manualNext;
            int cost=count*Exchange.Unit(from);
            string units=count+(count>1?" cases":" case");
            if(trading)
                Add(held.title,units,"OWN STOCK   /   "+Stop(from)+"  >  "+Stop(held.to),held.brief,
                    $"Paid {Money(cost)}   /   {run.Aboard} aboard   /   {run.Condition:0}% intact\nChange buyer below. Quotes use goods on deck.\nPrices held until sale. No refund on returns.",
                    "route to "+Stop(held.to),()=>{run.Pin(-1);return true;});
            else
                Add("load size",units,"ON YOUR OWN ACCOUNT   /   "+Stop(from),Exchange.Stock(from)+"   /   "+Money(Exchange.Unit(from))+" each\n\nChoose a quantity, then a buyer below. Your scrip pays for the goods. The price sheet holds until you sell, even if you change buyer.",
                    $"Investment {Money(cost)}   /   {Manual}\nSet loading method under freight.\nSell at all ten stops for copper verdigris paint.",
                    "change quantity   /   1 to 4 cases",()=>{quantity=quantity%4+1;return false;});

            for(int n=0;n<Basin.Sites.Length;n++)
            {
                if(n==from) continue;
                int id=n;
                var offer=Exchange.Manifest(from,id,count,edition);
                string market=Exchange.Market(offer);
                int gross=trading?offer.Quote(run.Aboard,run.Condition,Data.timer,Data.assisted,manual):
                    offer.Quote(count,100,0,false,manual);
                string flag=market=="shortage"?"! ":"  ";
                string row=flag+((Data.customers & 1<<id)!=0?"x ":"  ")+Stop(id);
                string header=$"{offer.title}   /   {offer.kind.ToString().ToLowerInvariant()}   /   {market}";
                string details=$"buy {Money(cost)}   /   sell {Money(gross)}   /   net {Signed(gross-cost)}";
                if(!trading)
                {
                    float litres=run.Departure(offer,out var warning);
                    details+=$"\n{units}  /  {offer.Weight} kg  /  {Itinerary.Range(offer.length)}  /  ~{litres:0.0} L";
                    details+="\n"+(warning!=""?warning:"Intact load. Tow or repack cuts value by 20%.");
                }
                else details+=$"\n{run.Aboard}/{count} aboard   /   {run.Condition:0}% intact"+
                    (Data.assisted?"   /   assisted -20%":"")+"\nSale ends this job. Missing cases are forfeited.";
                bool here=trading && run.Stop==id;
                string action=!trading?"buy stock for "+Money(cost)+"   /   "+Stop(id):
                    here?"sell here   /   +"+Money(gross):"change buyer   /   "+Stop(id);
                Add(row,Signed(gross-cost),header,offer.brief,details,action,()=>{
                    if(!trading) return run.Take(offer);
                    if(here && (!run.AtDesk || run.Aboard==0)) return run.Deny("park here with goods on deck");
                    if(!run.ChooseBuyer(id)) return false;
                    return !here || Sell(Data.load);
                },!trading || here && run.Aboard<count);
            }
        }
    }
}
