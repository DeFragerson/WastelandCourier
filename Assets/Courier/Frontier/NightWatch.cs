using UnityEngine;

namespace Courier
{
    public sealed partial class Career
    {
        // Photographs keep their original slot numbers, including the blank
        // postcard at 14. Later rolls append to the contact sheet.
        internal const int FirstNight=15, Sightings=3, NightFee=185;
        internal static string NightName(int i)=>i switch {
            0=>"the empty train",1=>"the returning fleet",_=>"high street"
        };
        internal static string Lead(int i)=>i switch {
            0=>"T6   /   The railway is down. The night freight runs anyway. Look south across the broken viaduct. Wait for a lit window if you miss the engine.",
            1=>"R9   /   Park south of Reed Port and look south above the bend. Mara swears she can see lanterns and men mending their nets.",
            _=>"A8   /   On the ridge east of Northstar, look south and up. A row of houses stands reflected in a lake that was never there."
        };
        internal static string Developed(int i)=>i switch {
            0=>"A little girl leans out of the mail coach, holding up a ticket. She's pointing at the fare. Someone has punched a hole exactly where your truck is parked.",
            1=>"Mara counts three boats. She knows every one. On a second look she notices the nets. There's a whole string of street lamps tangled in them, still burning.",
            _=>"Sol turns the print upside down. We see an ordinary town and an empty road in the sky. If you look closely, someone on a balcony is pointing a camera up at us."
        };
        internal bool Night=>Game.State.climate.hour>=19 || Game.State.climate.hour<5;
        internal readonly Vector2[] lookouts=new Vector2[Sightings];
        internal int Watch { get; private set; }=-1;
        internal Vector3 Apparition { get; private set; }
        internal bool NightsComplete=>(Data.plates>>FirstNight & 7)==7;
        internal string MarkerHint
        {
            get
            {
                for(int i=0;i<Sightings;i++)
                    if(Data.markerName==NightName(i)) return !Night?"return at 19:00":Foot.Walking?
                        "look south  /  use camera":"look south on foot";
                if(Data.tracking!=0) return Foot.Walking?"lift and load the case":"recover case on foot";
                if(NearVan>=0 && Data.markerName==recoveries[NearVan].name)
                    return !InLine(recoveries[NearVan])?"park at the marker":OnVan && Braced?"hold until clear":"set the handbrake";
                if(NearSafe>=0 && Data.markerName==safes[NearSafe].name)
                    return Opened(NearSafe)?"collect pouch on foot":"aim at the safe door";
                if(Nearby>=0 && Data.markerName==Basin.Finds[Nearby].name) return "search on foot";
                return "field marker";
            }
        }

        NightTrain train;
        NightFleet fleet;
        NightVillage street;
        float showTime;
        bool heard;

        bool NearLookout(Vector2 point)
        {
            foreach(var p in lookouts)
                if((point-p).sqrMagnitude<132*132) return true;
            return false;
        }

        void NightMail(OutpostLife shop)
        {
            train=NightTrain.Build(shop,world);
            fleet=NightFleet.Build(shop,world);
            street=new NightVillage(shop,world);
            lookouts[0]=train.lookout;
            lookouts[1]=fleet.lookout;
            lookouts[2]=street.lookout;
            for(int i=0;i<Sightings;i++) Show(i,-1);
        }

        Vector3 Show(int i,float t)
        {
            switch(i)
            {
                case 0: train.Show(t); return train.subject;
                case 1: fleet.Show(t); return fleet.subject;
                default: street.Show(t); return street.subject;
            }
        }

        void WatchRoad()
        {
            var p=Here;
            int next=-1;
            if(Night)
                for(int i=0;i<lookouts.Length;i++)
                    if((lookouts[i]-p).sqrMagnitude<300*300) { next=i; break; }
            if(next!=Watch)
            {
                if(Watch>=0) Show(Watch,-1);
                Watch=next;
                Apparition=Vector3.zero;
                showTime=0;
                heard=false;
            }
            if(Watch<0) return;
            showTime+=Time.deltaTime;
            Apparition=Show(Watch,showTime);
            if(heard || Apparition==Vector3.zero || (p-lookouts[Watch]).sqrMagnitude>126*126) return;
            heard=true;
            Rig.Echo(Watch,Apparition);
            if(Data.Own(CameraKit) && !HasPrint(FirstNight+Watch))
                Broadcast("night desk  /  "+NightName(Watch)+"  /  look south from the road");
        }

        internal void NightPrint(int index)
        {
            int i=index-FirstNight;
            Game.State.player.UnlockEntry("watch."+i);
            if(Data.fieldPin && Data.markerName==NightName(i)) Pin(-1);
            if(!NightsComplete || Painted(NightPaint)) return;
            Data.colors|=1<<NightPaint;
            Broadcast("three night prints filed  /  indigo finish ready at any workshop");
        }
    }
}
