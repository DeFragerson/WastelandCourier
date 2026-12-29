using UnityEngine;

namespace Courier
{
    // At each recovery site a stranded van is guided by
    // deep wheel ruts. Only its travel along them is free. The courier's
    // truck feels the opposite force at the hitch, in all three dimensions.
    public sealed partial class Career
    {
        internal const int RescueCount=3;
        internal const float RescueTravel=8;
        internal sealed class RecoveryCall
        {
            internal string name, road, report;
            internal int pay;
            internal Vector2 parking, normal;
            internal StrandedVan van;
            internal bool cleared;
        }
        internal readonly RecoveryCall[] recoveries=new RecoveryCall[RescueCount];
        internal int NearVan { get; private set; }=-1;
        internal bool OnVan=>pullingVan>=0;
        internal bool Braced=>Game.Keys.Held(Bind.Handbrake);
        int pullingVan=-1;
        float vanSpeed;
        bool tuned;

        void SetupRescues(OutpostLife shop)
        {
            void Add(int id,int index,float portion,int side,string name,int pay,string report)
            {
                var road=Basin.Roads[index];
                float d=road.Length*portion;
                var tangent=(road.At(d+2)-road.At(d-2)).normalized;
                var normal=new Vector2(tangent.y,-tangent.x)*side;
                var p=road.At(d);
                var point=new Vector3(p.x,Landscape.Height(p.x,p.y),p.y);
                var rotation=Quaternion.LookRotation(new Vector3(normal.x,0,normal.y));
                var call=recoveries[id]=new RecoveryCall{
                    name=name,road=road.code,pay=pay,report=report,normal=normal,parking=p,
                    cleared=Data.Freed(id)
                };
                if(call.cleared) return;
                call.van=Yard.Stranding(shop,world,id,point,rotation);
                call.van.Pull(Data.extracted[id]);
            }
            Add(0,40,.76f,-1,"tool wagon",165,"Moss keeps the tow eye on a piece of string. Last time he was out this way a stranger pulled him clear, cut the line and vanished into the fields. We sat for a while trying to remember what colour the truck was.");
            Add(1,29,.27f,1,"night ward",195,"A cot on each side. A hot water bottle on the left. A stack of wet sheets on the right. Someone's hand came up against the glass as I wound the last turn. The medic said she was travelling alone.");
            Add(2,36,.48f,1,"wire crew",225,"They strung a field telephone between two trees. I picked up the receiver and heard a diesel engine working hard. My door swung shut. A voice I knew very well thanked me for stopping.");
            tuned=Data.Rescued==RescueCount;
        }

        internal int FindVan(float radius=float.PositiveInfinity)
        {
            int result=-1;
            var p=Here;
            float best=radius*radius;
            for(int i=0;i<recoveries.Length;i++)
            {
                var call=recoveries[i];
                if(Data.Freed(i)) continue;
                float d=(p-call.parking).sqrMagnitude;
                if(d<best) { result=i; best=d; }
            }
            return result;
        }

        internal bool InLine(RecoveryCall call)
        {
            var p=Basin.XZ(Truck.position)-call.parking;
            float lateral=Vector2.Dot(p,call.normal);
            return lateral>=-8 && lateral<=1.75f &&
                (p-call.normal*lateral).sqrMagnitude<6*6 && Truck.transform.up.y>.78f;
        }
        internal bool Aiming(RecoveryCall call)
        {
            var dir=Basin.XZ(call.van.Hook-Truck.position).normalized;
            return Vector2.Dot(dir,Basin.XZ(Game.WinchAim).normalized)>.92f;
        }

        bool TryVan()
        {
            if(NearVan<0) return false;
            var call=recoveries[NearVan];
            if(!Aiming(call) || !InLine(call)) return false;
            if(!Stopped) { Deny("stop on the road to attach"); return true; }
            pullingVan=NearVan;
            vanSpeed=0;
            anchor=call.van.Hook;
            Pulling=true;
            rope.gameObject.SetActive(true);
            Rig.Chime("accept");
            return true;
        }

        void CheckVans()
        {
            int prev=NearVan;
            NearVan=FindVan(65);
            if(NearVan>=0 && NearVan!=prev)
            {
                var job=recoveries[NearVan];
                Broadcast(job.road+"  /  "+job.name+" needs a winch");
            }
            for(int i=0;i<recoveries.Length;i++)
            {
                var call=recoveries[i];
                if(!Data.Freed(i) || call.cleared || (call.parking-Here).sqrMagnitude<165*165) continue;
                call.cleared=true;
                call.van.Clear();
            }
            if(!OnVan) return;
            if(!InLine(recoveries[pullingVan]) || Truck.linearVelocity.sqrMagnitude>2.5f)
            {
                EndWinch();
                Notify("line slack  /  centre the truck and set the handbrake","warning");
            }
        }

        void PullVan()
        {
            var call=recoveries[pullingVan];
            if(!Braced || Data.Freed(pullingVan)) { vanSpeed=0; return; }
            var hook=Hook;
            var line=(anchor-hook).normalized;
            float winding=vanSpeed+Vector3.Dot(Truck.GetPointVelocity(hook),line);
            float tension=Mathf.Clamp(3500*(2.55f-winding),0,4600);
            Truck.AddForceAtPosition(line*tension,hook);
            ref float travel=ref Data.extracted[pullingVan];
            float load=1420+pullingVan*195;
            float mud=load*Mathf.Lerp(1.38f,.66f,travel/4);
            float drive=tension*Vector2.Dot(Basin.XZ(line),call.normal);
            vanSpeed=Mathf.Max(0,vanSpeed+(drive-mud)/load*Time.fixedDeltaTime);
            travel=Mathf.Min(RescueTravel,travel+Time.fixedDeltaTime*vanSpeed);
            call.van.Pull(travel);
            anchor=call.van.Hook;
            if(travel<RescueTravel) return;
            // Pay before the next input frame. Releasing the cable, pausing
            // or quitting on the very last centimetre cannot lose the award.
            Game.State.player.UnlockEntry("rescue."+pullingVan);
            EndWinch();
            NearVan=-1;
            if(Data.fieldPin && Data.markerName==call.name) Pin(-1);
            Post(call.name,call.pay);
            tuned=Data.Rescued==RescueCount;
            Notify($"+{call.pay} sc   /   "+(tuned?"new winch cooling fitted":call.name+" clear"),"paid");
            Save();
        }
    }
}
