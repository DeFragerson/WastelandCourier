using System;
using UnityEngine;

namespace Courier
{
    public enum FreightClass { General, Express, Fragile, Heavy, Sealed }

    [Serializable]
    public sealed class Freight
    {
        public int from,to,count,pay,edition;
        public string title,brief,reply;
        public FreightClass kind;
        public bool story;
        public FieldTask task;
        public int first,second;
        public bool Trading => task==FieldTask.Trade;
        public int Steps=>task switch { FieldTask.None or FieldTask.Works or FieldTask.Trade=>0, FieldTask.Relay or FieldTask.Sample=>2, _=>1 };
        public float length;
        public float TimeLimit => 56+length/8.25f;
        public float Mass(int i) => kind switch {
            FreightClass.Heavy => i==2 ? 46 : 94,
            FreightClass.Fragile => 24+4*i,
            FreightClass.Express => 34,
            FreightClass.Sealed => 55,
            _ => i==0 || i==3 ? 70 : i==1 ? 36 : 18
        };
        public int Weight
        {
            get { float kg=0; for(int i=0;i<count;i++) kg+=Mass(i); return (int)kg; }
        }
        public string Clause => Trading ? "trade  /  paid "+Exchange.Cost(this)+" sc  /  change buyer in trade" : kind switch {
            FreightClass.Express => $"express  /  +35% within {Clock(TimeLimit)}",
            FreightClass.Fragile => "glass  /  +40% at 90%+ condition",
            FreightClass.Heavy => "heavy  /  high centre of gravity",
            FreightClass.Sealed => "sealed  /  +30% without tow or repack",
            _ => "standard  /  +15% at 95%+ condition"
        };
        public static string Clock(float t) => $"{(int)(t/60):00}:{(int)t%60:00}";
        public int Quote(int crates,float condition,float seconds,bool assisted,bool handLoaded)
        {
            if(crates==0) return 0;
            if(Trading)
            {
                // Damaged merchandise has only its scrap value. Traders
                // discount assisted freight and pay for a full hand load.
                float terms=assisted?.8f:handLoaded && crates==count?1.25f:1;
                return Mathf.RoundToInt(pay*(crates/(float)count)*Mathf.Lerp(.1f,1,condition/100)*terms);
            }
            float premium=kind switch {
                FreightClass.Express when seconds<=TimeLimit => .35f,
                FreightClass.Fragile when condition>=90 => .4f,
                FreightClass.Sealed when !assisted => .3f,
                FreightClass.General when condition>=95 => .15f,
                _ => 0
            };
            if(crates<count || assisted) premium=0;
            if(handLoaded && !assisted && crates==count) premium+=.25f;
            float insured=.3f+.7f*Mathf.Clamp01(condition/100);
            return Mathf.RoundToInt(pay*(crates/(float)count)*insured*(1+premium));
        }
    }

    // The story is a continuous run. Local notices rotate independently after a
    // delivery or an overnight stop. They remain available after the last letter.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DispatchBook
    {
        public const int Chapters=15;
        internal static Freight Order(int from,int to,int count,FreightClass kind,string title,string brief,string reply,bool story)
        {
            var route=new Itinerary();
            route.Plan(to,false);
            float length=route.Between(from);
            int rate=65+count*23+Mathf.RoundToInt(length*.064f)+(kind==FreightClass.Heavy?40:0);
            return new Freight{from=from,to=to,count=count,kind=kind,title=title,brief=brief,reply=reply,
                length=length,pay=rate+(story?35:0),story=story};
        }

        public static Freight Chapter(int n,bool quiet=false)
        {
            Freight Run(int a,int b,int crates,FreightClass kind,string title,string brief,string reply) =>
                Order(a,b,crates,kind,title,brief,reply,true);
            return n switch
            {
                0 => Run(0,1,1,FreightClass.General,"the pilot light",
                    "Nell has a new burner for Cinder. Take the M1 north, straight through the first crossing. Petra keeps the pumps running for every truck in the basin.",
                    "Petra has three visitors a week and keeps four cups warm. The fourth sits under the radio. Last night it asked for a delivery."),
                1 => Run(1,2,2,FreightClass.Fragile,"a voice on copper",
                    "A loop aerial and two glass valves. The voice read Petra a freight number from a book buried under Longwave. Yuri wants to hear it for himself.",
                    "The freight number is real. So is the voice. Yuri plays a reel dated twelve winters ago. A woman calls a ferry in from the fog."),
                2 => Run(2,3,3,FreightClass.Heavy,"under the slag",
                    "Kiln Nine can cast a replacement for the aerial bed. Take these three moulds uphill. The back track is narrow. The R4 is kinder to a tall load.",
                    "Vera finds a wedding ring pressed into the lead. She knows the maker. They put his name on the missing wall at Mercy Hill."),
                3 => Run(3,6,1,FreightClass.Express,"a small warm box",
                    "The kiln also makes sterile ampoules. Ada has a patient waiting. The dispatcher's clock starts when you take the job. Late is still better than never.",
                    "The patient is awake. He draws the same shape on every prescription pad. Two circles joined by a thin line. A pair of locks."),
                4 => Run(6,5,2,FreightClass.Sealed,"well water",
                    "Ada has samples from either side of the river. Keep the seals intact to earn her trust. The Siphon laboratory still has a working microscope.",
                    "One jar is sweet. The other holds salt water and the shell of an animal that only lived here before the valley was dammed."),
                5 => Run(5,9,4,FreightClass.General,"four empty suits",
                    "Reed Port ordered four dry suits. The ferry has been chained to a bollard for years. Someone keeps buying tickets in the name of a drowned village.",
                    "Mara has kept the stubs in a tobacco tin. Four tickets. Four different days. Every one stamped at exactly 11:17."),
                6 => Run(9,4,2,FreightClass.Fragile,"the ticket machine",
                    "The press has a cracked face. Lev at Iron Market has the parts. Follow the raised road north out of the reeds and mind the turn by the old rail line.",
                    "The stamp is clean when Lev prises it open. On its brass back, scratched with a point, is the call sign of a lock keeper."),
                7 => Run(4,7,3,FreightClass.Heavy,"counterweight",
                    "Three lead blocks and a paper bag of oranges for the gate crew. Dima says the reservoir has been gaining a metre a night without rain.",
                    "At 11:17 the water holds perfectly still. A road shows through it. Dima has painted a line on the concrete for each time it appeared."),
                8 => Run(7,8,1,FreightClass.Sealed,"the depth recorder",
                    "Sol wants the original drum and chart. Nobody at Northstar has answered a radio call since spring. Look for a turning dish above the trees.",
                    "Sol has been talking all along. Every word from the array is arriving at Longwave twelve winters late."),
                9 => Run(8,2,2,FreightClass.Express,"second hand",
                    "Take a matched pair of clocks to Yuri. One spent a winter below the dish, the other in the cookhouse. He needs them before the next signal window.",
                    "The cookhouse clock runs true. Its twin has no hands. Under the crystal, twelve tiny voices are singing the same skipping song."),
                10 => Run(2,4,4,FreightClass.Fragile,"porcelain line",
                    "Yuri can couple the relay to the old railway wire. Lev has volunteered the roofs of the market. Don't let the insulators knock against each other.",
                    "One by one the market stalls go dark. A green light comes on at the parcel office. The printer starts working without a ribbon."),
                11 => Run(4,0,1,FreightClass.Sealed,"undeliverable",
                    "Nell's name is on a sack of mail that came out of the printer. The paper is wet. Keep it away from the winch oil.",
                    "Nell reads one envelope, then bolts the office. In the morning her half of the yard is covered in small flags made from letters."),
                12 => Run(0,7,4,FreightClass.Heavy,"the spare gate",
                    "Nell has signed out every length of chain in the depot. The old road will surface once more. The people at the far end seem to know your truck.",
                    "The chains sing under load. For seven minutes a road lies between two walls of water. No one drives across. A mailbag washes ashore."),
                13 => Run(7,8,2,FreightClass.Fragile,"return address",
                    "Two wax cylinders from the mailbag. Sol has the last working phonograph. At Northstar you decide where the recording goes.",
                    "A woman asks that someone leave a light on. Sol can send the message across every band or let the families hear it first. The decision is yours."),
                14 when quiet => Run(8,6,1,FreightClass.Sealed,"private channel",
                    "Bring the original recording to the families at Mercy Hill. The array will sign off and leave the drowned village to the people who remember it.",
                    "Ada plays the cylinder behind closed doors. At dusk each window on the hill lights up in turn. For the first time in years the basin sleeps through 11:17."),
                14 => Run(8,0,3,FreightClass.General,"all stations",
                    "Take the amplifiers to Nell. The whole basin will hear the call, even the houses on the other side of the water.",
                    "Nell opens every channel. For a moment there are a hundred voices. Then just a kettle and the sound of a door being unlocked. A fourth cup is taken down."),
                _ => null
            };
        }

        static readonly string[,] Goods={
            {"sorting trays","misdirected mail","printer ribbons","rubber stamps"},
            {"pump seals","kerosene tins","brass valves","fuel filters"},
            {"radio spares","copper windings","vacuum tubes","reel recorders"},
            {"fire bricks","sacks of lime","drill heads","cutting discs"},
            {"tram bearings","spools of cloth","market scales","lamp oil"},
            {"clean water","filter charcoal","test strips","alum powder"},
            {"blood packs","field dressings","clean linen","splints"},
            {"cable shoes","sluice chains","brake shoes","lock keys"},
            {"storm charts","ceramic fuses","barographs","weather balloons"},
            {"salt fish","mooring lines","ship lanterns","tarpaulins"}
        };
        public static Freight Local(int site,int serial,int day,int slot,int seed)
        {
            var r=new System.Random(unchecked(seed+site*601+serial*2137+day*13));
            int step=r.Next(1,10);
            int to=(site+1+(step-1+slot*4)%9)%10;
            var kind=(FreightClass)((r.Next(5)+slot*2)%5);
            int count=kind==FreightClass.Heavy?4:1+(r.Next(4)+slot)%4;
            string goods=Goods[site,(serial+slot+day+seed%4)%4];
            string why=to switch {
                0 => "The south sheds are open again. Nell wants a spare set of everything before the cold settles in.",
                1 => "Petra bartered three nights of generator time for this consignment. Check in by the pumps.",
                2 => "The aerial crew missed the weekly train. High ground, blind bends. Keep your lamps on.",
                3 => "The day shift is down to half rations and borrowed tools. Deliver to Vera under the hopper.",
                4 => "Lev has a buyer waiting with a handcart. Payment is already in the dispatch safe.",
                5 => "Ilya is feeding the whole lowland on one pump. Leave this lot outside the clean room.",
                6 => "Ada has opened another ward. Bring what you can. There's a bed for you if you make it by dark.",
                7 => "A gate crew is working double shifts. Sign the book before they change over.",
                8 => "The dish runs all night in this weather. Sol's order came down in code on the railway wire.",
                _ => "Mara is stocking a supply boat. She trades in dry goods and pays in clean scrip."
            };
            return Order(site,to,count,kind,goods,why,"Received in good order. "+Basin.Sites[to].keeper+" has signed your waybill.",false);
        }
    }
}
