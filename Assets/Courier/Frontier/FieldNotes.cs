using System.Collections.Generic;
using UnityEngine;

namespace Courier
{
    // The journal reads these through the same ID list as authored resource
    // assets. Text stays out of the save file, including the two final replies.
    internal static class FieldNotes
    {
        internal static JournalEntry[] Expand(JournalEntry[] authored,Career run)
        {
            var d=run.Data;
            var items=new List<JournalEntry>();
            void Add(string id,string title,string stamp,string body,bool open=false)
            {
                var e=ScriptableObject.CreateInstance<JournalEntry>();
                e.hideFlags=HideFlags.DontSave;
                e.id=id;
                e.title=title;
                e.stamp=stamp;
                e.body=body;
                e.unlockedAtStart=open;
                items.Add(e);
            }
            Add("book.intro","first shift","driver's handbook  /  01",
                "Welcome to the Hush Basin, driver 07. Bring a case to the stop printed on the waybill. Slow to a standstill by the yard office, then open dispatch to collect your pay. The amber route goes to your next job unless you pin another stop on the map.\n\nDefault controls\nT or Y opens dispatch. M or L3 opens the map. J or RB opens this book. F or R3 gets you out of a stationary truck.\n\nDrive with WASD or the left stick and triggers. Brake to a stop, tap Ctrl or X twice for reverse. W or RT powers either direction. Shift or B twice takes you back to drive. L or d-pad up for lights. Hold for high beams. R or Select calls for a tow. With freight aboard, the tow returns you to the last office. If you left cases at the sender, it takes you back there.",true);
            Add("book.load","freight and pay","driver's handbook  /  02",
                "Dispatcher loading is free. For a 25% handling premium, choose hand loading before accepting. The yard will stage your cases to the right of the truck. Leave the cab, look at a case and hold left mouse or RT. E or X toggles your grip. Use the wheel or d-pad to change reach. Right mouse or LT lets you turn the box. Lift it over the bed rail before you let go.\n\nDeliver every case on a story job. Local buyers pay for partial loads. Hard knocks cost scrip. The third clean job in a row and every one after earns 40 extra. A tow or repack costs your premiums and clean streak. Mark a lost case on the chart by looking for a red cross.\n\nAn express window runs only while the world is moving. Missing it costs the bonus, never the job.",true);
            Add("book.gear","the tool roll","driver's handbook  /  03",
                "Fill the tank wherever the sign says fuel. Diesel is cheapest at Cinder. Walk to a pump and hold grab to get four litres for the price of three. Park alongside the island first. The engine burns fuel at idle. Climbing, soft ground and heavy cargo all make it thirstier. A workshop can fit a reserve can. Transfer it while stopped, then refill it at a pump.\n\nWinch fitted? Look in the direction you want to pull. Hold V or LB to set the anchor and reel in. Look behind you for a rear pull. Release to detach. Ease off before it overheats. It works on a dead engine.\n\nListen for a carrier signal. Get out within a few metres of an unclaimed cache, empty your hands and use dispatch to search. A receiver extends your range and marks nearby finds on the chart. A damper cuts the effect of the floating debris fields.",true);
            Add("book.map","route planning","driver's handbook  /  04",
                "Choose a service point on the map to plot a detour. F or R3 finds the nearest pump using the road network. Buying diesel there brings you back to your route. Press Home or Y to follow the waybill again. Fuel estimates assume a steady pace and exclude idling. P or d-pad right compares the two routes and shows the elevation and surfaces ahead. Zoom in for road codes.\n\nZoom with the wheel, plus and minus or the triggers. Pan with WASD, the mouse or right stick. Mark ground with right mouse, or G or Select at the centre. R or X swaps main roads for the shortest route.\n\nA lost case shows in red. Use inspect freight in dispatch to follow its signal. When you get the case back on board, the job route comes back.",true);
            Add("book.camera","the field camera","driver's handbook  /  05",
                "Fit a camera at any workshop. On foot, empty your hands. Hold the rotate control to raise the finder. Use reach controls for zoom. When the brackets turn green, press grab to take the picture.\n\nThe archive pays once per subject. Try the keepers behind their counters, truck 07 from a few steps away and the three kinds of drift. A retake replaces that picture. One extra slot holds a postcard of anything else you find.\n\nOpen the journal to see your latest print. Use the index filter to browse all of them.",true);
            Add("book.safes","safe collections","driver's handbook  /  06",
                "Six red branch safes kept the night mail dry. Rust got to the hinges. Fit a ground winch, then check the service page for the nearest collection. An S marks each remaining safe on the map.\n\nPark 5 to 22 metres from the red door and face the door with the chase camera. When the prompt says pull door, hold the winch until the lock goes. Get out and use dispatch with empty hands to take the pouch. Dispatch pays 135 sc apiece, plus a new finish for the last one.",true);
            Add("book.works","public works","driver's handbook  /  07",
                "After two deliveries you can buy a share in a closed yard. Look on the works page. Pick a project to plot a route to the first supplier. At the supplier, sign for the first load and pay the share price once. The share is permanent. Even if you return a waybill, you never have to buy it again.\n\nBoth loads earn a mileage allowance. Take every case to the site. The first shipment gets the crew working. Pick up the second from the next supplier to open a working fuel island or garage. You'll see the change on your chart and on the street.",true);
            Add("book.night","night negatives","driver's handbook  /  08",
                "A worker can tell you the name of every person in a photograph taken here. Except at night.\n\nWith the field camera fitted, open the record page at dispatch. Pin a lead from the archive. Bunks offer an evening wake-up call if you don't have a load aboard. Look for the question marks on the map.\n\nThe archive pays 185 sc for a clear print of each sighting between 19:00 and 05:00. Look south from the marked stretch of road. Get out and frame the subject until the finder turns green. If you miss something, give it half a minute. File all three prints to earn the indigo finish.",true);
            Add("book.trade","on your own account","driver's handbook  /  09",
                "Sign six deliveries for an outrider licence. Park at any office with an empty truck and open trade. The top row sets the load size. Choose a buyer and pay for the stock. A shortage pays well. A surplus can cost you money.\n\nBuyers honour the same price sheet until you sell. You can change your buyer on the road. Your goods stay where you put them. Sell on the freight page at the agreed stop or on the trade page at any other buyer.\n\nWatch your margin. A hard knock cuts the sale price. A tow or repack cuts it another 20%. Lost cases are worth nothing and there's no refund if you give up the stock. Sell to all ten offices to earn the copper verdigris finish.",true);
            Add("book.rescue","roadside recovery","driver's handbook  /  10",
                "The recovery board opens when you fit the ground winch. Check service for a driver stuck off the road, or mark a W on the map. The pin goes on the road where the ground is firm.\n\nPark in the middle of the road across from the van. Aim the chase camera at the tow eye. Hold the handbrake and the winch together until the van's wheels reach firm ground. Release to let the drum cool. The driver chocks the wheels so you keep your progress.\n\nThree drivers need a pull. The last one will fit a cooling kit for your drum.",true);
            items.AddRange(authored);
            for(int i=0;i<DispatchBook.Chapters;i++)
            {
                var f=DispatchBook.Chapter(i,d.quiet);
                Add("line."+i,f.title,$"the line  /  {i+1:00} of {DispatchBook.Chapters}",Story(f));
            }
            Add("bellwater.post","the last post","ferry service  /  11:17",Story(run.LastPost()));
            for(int i=0;i<Basin.Sites.Length;i++)
            {
                var order=run.FieldOrder(i);
                Add("order."+i,order.title,"field order  /  "+Basin.Sites[i].name,Story(order));
            }
            for(int i=0;i<Basin.Sites.Length;i++)
            {
                var s=Basin.Sites[i];
                Add("place."+i,s.name,s.trade,YardNote(d,i),i==0);
            }
            foreach(int site in PublicWorks.Sites)
            for(int phase=0;phase<2;phase++)
            {
                var order=PublicWorks.Shipment(site,phase);
                Add(PublicWorks.NoteId(site,phase),order.title,"works   /   "+Basin.Sites[site].name,Story(order));
            }
            for(int i=0;i<Basin.Finds.Length;i++)
            {
                var f=Basin.Finds[i];
                string code=Basin.Nearest(f.pos).road.code;
                Add("cache."+i,f.name,"found on "+code+"  /  "+(i+1).ToString("00"),Cache(i));
            }
            string[] cards={
                "The last train through Cinder ran empty. The guard still punched a ticket at every stop. I have the roll here. A child's fare all the way to the coast, every seat.",
                "Lev kept weighing a sack of letters from the market. Each night it got a little lighter. On the sixth morning there were stamps, string and six blank sheets of paper.",
                "An invoice for twelve lengths of rope, a green enamel kettle and a bicycle. Below the total is a sketch of a man riding across the reservoir with his trousers rolled up.",
                "A bag of apricot stones. Each has a house number in pencil. The return address is an orchard we lost to the salt. One has begun to sprout.",
                "A sketch of the old quarry incline. One red line traces the path of a runaway wagon. The letter on the back is a request for the driver's boots.",
                "A recording strip and the little brass comb to play it. One note for every turn of a wheel. At the bottom of the envelope, a forwarding address in my own hand."
            };
            for(int i=0;i<cards.Length;i++)
                Add("pouch."+i,"collection "+(i+1).ToString("00"),"night mail  /  "+run.safes[i].route,cards[i]);
            Add("field.0","blue drift","survey  /  updraft","The scales read half weight. Gravel rises in the wheel tracks and lands after you pass. Stop short of the rising rain. When it thins, you have time to pass before the next surge.");
            Add("field.1","yellow drift","survey  /  magnet","The needle went round three times and pointed at the ground. Pull is towards the eye. Keep a steady hand and allow space on the way out.");
            Add("field.2","red drift","survey  /  crosswind","The grass stands still and the truck goes sideways. I hung a string from the mirror to watch it happen. This one blows towards the northeast, even in a dead calm.");
            for(int i=0;i<Career.RescueCount;i++)
            {
                var call=run.recoveries[i];
                Add("rescue."+i,call.name,"recovery  /  "+call.road,call.report);
            }
            for(int i=0;i<Career.Sightings;i++)
                Add("watch."+i,Career.NightName(i),"archive   /   night negatives",Career.Lead(i)+"\n\n<i>"+Career.Developed(i)+"</i>");
            for(int i=0;i<Career.PrintCount;i++)
            {
                Add("print."+i,Career.PrintName(i),"album   /   "+(i+1).ToString("00"),"This print is missing from the album. Photograph the subject again to replace it.");
                run.OpenAlbum(items[^1],i);
            }
            return items.ToArray();
        }

        internal static string YardNote(Waybill data,int id)
        {
            string facilities=(data.FuelPrice(id)>0?"diesel   ":"")+(data.Workshop(id)?"workshop   ":"")+"bunks";
            string status=data.WorkStage(id) switch {
                1=>"\n\nWork in progress. Check the works board for the second pickup.",
                2=>"\n\nReopened with a share from driver 07.",
                _=>""
            };
            return Basin.Sites[id].keeper+"   /   "+facilities+"\n\n<i>"+Station(id)+"</i>\n\n"+Place(id)+status;
        }

        internal static string Story(Freight f) => Basin.Sites[f.from].name+"  /  "+Basin.Sites[f.to].name+
            "\n\n"+f.brief+"\n\n<i>"+f.reply+"</i>";

        internal static void Dispose(JournalEntry[] entries)
        {
            foreach(var entry in entries)
                if(entry && entry.hideFlags==HideFlags.DontSave)
                {
                    if(entry.portrait && entry.portrait.hideFlags==HideFlags.DontSave) Object.Destroy(entry.portrait);
                    Object.Destroy(entry);
                }
        }

        internal static string Station(int id) => id switch {
            0=>"Nell here. Leave it running if you're coming back out. The starter hates the cold.",
            1=>"Three pumps today. If the one by the window whistles, tap the glass.",
            2=>"This is Longwave. If you hear yourself answering, take your finger off the switch.",
            3=>"First whistle's for the quarry. Second one's for the people under it.",
            4=>"Market's open. You can spend scrip at the workshop. The stalls still take salt.",
            5=>"Mind your boots. There's a white line on the floor where the river wants to be.",
            6=>"Keep the horn quiet. The night shift sleeps in the old waiting room.",
            7=>"You see the marks on the dam? Top one's from before we filled it.",
            8=>"Northstar reading you. If the dish stops, run the engine until it moves again.",
            _=>"Ferry's tied up. The tide table says the next boat left yesterday."
        };

        static string Place(int id) => id switch {
            0=>"The yard clock was taken off a train. At the end of a shift Nell takes it inside and locks it in the mail safe. My number was already painted on the cab.",
            1=>"Petra has been running the exchange on a family of pumps old enough to have names. Fuel comes up warm. Two scrip a litre at the window.",
            2=>"Yuri keeps a room full of little radios. All but one are tuned to empty frequencies. The last plays the sound of somebody's kitchen.",
            3=>"Grit on the teeth before you even see the cut. Vera can straighten a spring with the bucket of the big shovel. Take the R4 if you're top heavy.",
            4=>"A city with wheels under it. Lev says the brake shoes are worth more than the stalls. He checks the chocks every evening before supper.",
            5=>"Ilya writes his readings on the inside of the shed door. On wet days the chalk runs down the boards in the shape of a street plan.",
            6=>"Each person who comes up here brings a blanket. Those who go home leave it behind. There must be a thousand blankets on this hill.",
            7=>"Dima set up a workshop in the dry part of the lock house. There is an old brass handle on his desk with two sets of fingerprints cast into it.",
            8=>"An array built to read the next storm. Sol has a second barometer in the kitchen. They have never agreed about which side of the glass the weather is on.",
            _=>"Mara has spliced every broken cable she could find into one long line. It runs along the bottom of the marsh and comes up in a well."
        };

        static string Cache(int id) => id switch {
            0=>"A brown parcel in a waxed sack. Inside, a child's mitten and a receipt for fourteen more.\n\n<i>Dear driver, put the left hand in the box at the next turn. We're trying to see which way things go.</i>",
            1=>"Lookout log\n\n05:02   Two headlights on M3.\n05:08   Six headlights.\n05:14   Eight.\n05:20   One truck comes through. Driver alone, lights off.",
            2=>"Someone has wedged keys into the cracks for luck. One key fits the cash tin. Inside the lid a traveller has drawn an arrow pointing straight down.",
            3=>"Salt on the reeds, salt in the bearings, salt in a paper twist for lunch. A geologist has drawn a coastline around the water works. The map is dated next spring.",
            4=>"I opened the tool locker and a little dark cloud rolled out. The spanners were warm. A ticket punched for car eight was stuck to the handle of the smallest one.",
            5=>"Two narrow bunks, three pillows. The pillow on the floor has a railway timetable sewn into it. Most of the stations have been picked out, thread by thread.",
            6=>"There is a field guide to birds in the tin. All the names have been crossed through and replaced with the names of people. A small pencilled hand points to a starling. <i>Mother. Back early again.</i>",
            7=>"The fire still had heat in it. Somebody left a pair of boots to dry. I counted the steel toes. Three left boots, all my size.",
            8=>"A strip of silver paper hangs where the window ought to be. It shows the room behind me with a table laid for dinner. When I turned round there was only a nail in the floor.",
            9=>"Found an old crossing bell packed in newspaper. The article said the last train ran in June. The paper has been folded to hide which year.",
            10=>"An oilskin with a name stitched inside. NELL. A second hand has added <i>please leave here</i>. I took the pay envelope and hung the coat back up.",
            11=>"Rain gauge full of fish bones. An unsigned note in the measuring book asks the next observer to check the sky before emptying it.",
            12=>"A bell rope goes into the earth. Someone tied a tea spoon to the end so you'd hear it move. I waited a long time. It went quiet as soon as I started the engine.",
            13=>"There are barnacles inside this shed, level with my eyes. A steel plate on the door gives the draught of a boat a hundred metres long.",
            14=>"No wind. The white cloth was straining west. A message in a sealed tube gave the names of everyone in the camp. The last line was blank and the pencil was out.",
            15=>"Lookout log\n\n11:16   Quiet on the reservoir.\n11:17   All channels open.\n11:18   Of the twenty-three voices heard today, two were still alive.",
            16=>"The glove box was full of little glass fuses. Someone had put them in order from clear to burnt. Between the last two sat an engagement ring.",
            _=>"Behind the meter a crayon picture of six black towers. One has a face in the window. On the back in block letters, <i>when you hear the kettle come home.</i>"
        };
    }

    public sealed partial class Career
    {
        string StationLine(int id) => Basin.Sites[id].keeper+"  /  "+FieldNotes.Station(id);
        int bulletin;
        string Bulletin()
        {
            if(Data.rig.fuel<9) return "reserve light  /  check the chart for diesel before taking a cut";
            if(Game.Weather.Current.rain>.3f) return "road watch  /  standing water on the bends  /  allow extra braking room";
            return (bulletin++%9) switch {
                0=>"07, Nell here. Keep your eyes on the verges. We pay for anything with a carrier signal.",
                1=>"market report  /  diesel holding at 2 sc in Cinder, 4 sc at the ferry",
                2=>"wire check  /  twelve seconds of blank tape requested at Longwave",
                3=>"Petra to all cabs. You see the gravel rise, slow down before it comes back.",
                4=>"gate report  /  water up another notch  /  fishing suspended until further notice",
                5=>"workshop tip  /  swing the camera round to set a rear anchor on the winch",
                6=>"If anyone comes across a coat with my name on it, leave it there. Thanks, 07.",
                7=>"relay test  /  one, two, three, four, four, four, four ...",
                _=>"drivers' fund  /  clean runs pay an extra 40 sc from the third in a row"
            };
        }
    }
}
