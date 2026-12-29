using UnityEngine;

namespace Courier
{
    public sealed partial class Career
    {
        public struct Call
        {
            internal GameObject actor;
            public Vector2 pos;
            public int kind, target;
            public string Title=>kind switch {0=>"running on fumes",1=>"the travelling shop",2=>"a weak signal",_=>"the last mile"};
            public string Radio=>kind switch {
                0=>"A stalled truck. Driver's flag is up.",
                1=>"Mobile mechanic by the road. Straightens rims and sorts out springs.",
                2=>"A surveyor has a fix on lost post.",
                _=>"Postal relay. One more letter needs a lift."
            };
            public string Offer=>kind switch {
                0=>"I bled the lines and she coughed back to life for half a minute. I can pay you for four litres. That'll get me to the high road.",
                1=>"Look at that front end. I've got half a coil and two good hands. Just enough for a field repair.",
                2=>"The tower's picking up a bag with an old postal beacon inside. Log the frequency for me and I'll mark it on your map.",
                _=>"Chain's snapped for the third time. You wouldn't have room for a letter, would you? Just slip it under the visor. The office at "+Basin.Sites[target].name+" will sign for it."
            };
            public string Deal=>kind switch {0=>"4 L for 75 sc",1=>"25 sc for 30%",2=>"+45 sc",_=>"100 sc on arrival"};
            public string Action=>kind switch {0=>"share diesel",1=>"repair truck",2=>"take reading",_=>"carry letter"};
        }
        public Call[] Calls { get; private set; }
        public int Caller { get; private set; }=-1;
        public bool CanTalk => Caller>=0 && Foot.Walking && !Foot.Hands.Holding &&
            (Here-Calls[Caller].pos).sqrMagnitude<36;
        int hailed=-1;

        // Keep encounters beside the carriageway, away from sharp changes in
        // grade, junctions, finds, obstacles and drift fields. A saved seed
        // puts the same people in the same places when the driver returns.
        void SetCalls(OutpostLife shop)
        {
            int[] across={27,42,33,21,24,35,37,23,31,39,30,41};
            Calls=new Call[across.Length];
            var random=new System.Random(Data.seed^3125);
            Physics.SyncTransforms();
            for(int i=0;i<across.Length;i++)
            {
                var road=Basin.Roads[across[i]];
                int kind=(i+Data.seed%4)%4;
                int drop=random.Next(Basin.Sites.Length);
                for(int k=0;k<150;k++)
                {
                    float d=Mathf.Lerp(92,road.Length-92,(float)random.NextDouble());
                    var forward=(road.At(d+4)-road.At(d-4)).normalized;
                    var normal=new Vector2(forward.y,-forward.x)*(random.Next(2)*2-1);
                    var pos=road.At(d)+normal*(road.width*.5f+4.8f);
                    if(NearLookout(pos) || Basin.Nearest(pos).distance<road.width*.5f+4) continue;
                    if(System.Array.Exists(Basin.Finds,f=>(f.pos-pos).sqrMagnitude<90*90) ||
                       System.Array.Exists(Fields,f=>(Basin.XZ(f.point)-pos).sqrMagnitude<95*95)) continue;
                    float height=Landscape.Height(pos.x,pos.y);
                    bool Level(Vector2 v)
                    {
                        var p=pos+v;
                        return Mathf.Abs(height-Landscape.Height(p.x,p.y))<.26f;
                    }
                    if(!Level(normal*3) || !Level(-normal*2) || !Level(forward*3) || !Level(-forward*3)) continue;
                    var facing=Quaternion.LookRotation(new Vector3(normal.x,0,normal.y));
                    var center=new Vector3(pos.x,height,pos.y);
                    if(Physics.CheckBox(center+Vector3.up*2,new(4.1f,1.66f,3.2f),facing,Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore)) continue;
                    if(drop==Basin.NearestSite(pos)) drop=(drop+1)%Basin.Sites.Length;
                    var actor=Yard.Call(shop,world,kind,center,facing);
                    Calls[i]=new Call {actor=actor,pos=pos,kind=kind,target=drop};
                    if((Data.roadside & 1<<i)!=0) actor.SetActive(false);
                    break;
                }
            }
        }

        void SurveyCalls(bool travel)
        {
            Caller=-1;
            for(int i=0;i<Calls.Length;i++)
            {
                var c=Calls[i];
                if(!c.actor || !c.actor.activeSelf) continue;
                float range=(Here-c.pos).sqrMagnitude;
                if((Data.roadside & 1<<i)!=0)
                {
                    if(range>165*165) c.actor.SetActive(false);
                    continue;
                }
                if(range>85*85) continue;
                if(travel && hailed!=i)
                {
                    Broadcast("road call  /  "+c.Radio+"  Stop and talk on foot.");
                    hailed=i;
                }
                Caller=i;
                break;
            }
            if(Stop==Data.letterTo && Stop>=0 && AtDesk)
            {
                Data.letters++;
                Data.letterTo=-1;
                if(Data.pin==Stop) Pin(-1);
                Post("last mile",100);
                Notify("letter signed for   /   +100 sc","paid");
                saveTime=Time.time+1;
            }
        }

        public bool Answer()
        {
            if(!CanTalk) return Deny("approach the caller on foot with empty hands");
            var c=Calls[Caller];
            switch(c.kind)
            {
                case 0:
                    if(Data.rig.fuel<10) return Deny("keep at least 6 L for the trip home");
                    Data.rig.fuel-=4;
                    Post(c.Title,75);
                    Notify("four litres handed over   /   +75 sc","paid");
                    break;
                case 1:
                    if(Data.rig.condition>=99.5f) return Deny("no work needed");
                    if(!Spend(25)) return false;
                    Data.rig.condition=Mathf.Min(Data.rig.condition+30,100);
                    Rig.Refresh();
                    Post(c.Title,-25);
                    Notify($"field repair   /   {Data.rig.condition:0}%   /   -25 sc","purchase");
                    break;
                case 2:
                    int best=-1;
                    float distance=float.MaxValue;
                    for(int n=0;n<Basin.Finds.Length;n++)
                    {
                        if(Data.Found(n) || (Data.rumours & 1<<n)!=0) continue;
                        float gap=(c.pos-Basin.Finds[n].pos).sqrMagnitude;
                        if(gap>=distance) continue;
                        best=n;
                        distance=gap;
                    }
                    if(best>=0) Data.rumours|=1<<best;
                    Post(c.Title,45);
                    Notify((best>=0?Basin.Finds[best].name+" marked":"reading filed")+"   /   +45 sc","paid");
                    break;
                default:
                    if(Data.letterTo>=0) return Deny("deliver the letter under your visor first");
                    Data.letterTo=c.target;
                    Notify("letter for "+Basin.Sites[c.target].name+"   /   stop to deliver","accept");
                    break;
            }
            Data.roadside|=1<<Caller;
            Data.favours++;
            Caller=-1;
            Save();
            return true;
        }
    }
}
