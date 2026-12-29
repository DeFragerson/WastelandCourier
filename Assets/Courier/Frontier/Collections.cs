using UnityEngine;

namespace Courier
{
    public sealed partial class Career
    {
        internal const int SafeCount=6, PouchPay=135;
        internal readonly PostSafe[] safes=new PostSafe[SafeCount];
        internal int NearSafe { get; private set; }=-1;
        internal bool OnDoor=>attached>=0;
        internal float Strain { get; private set; }
        int attached=-1;

        internal bool Opened(int i)=>(Data.safes & 1<<i)!=0;
        internal bool Cleared(int i)=>(Data.mailbags & 1<<i)!=0;

        void SetSafes(OutpostLife shop)
        {
            // Surveyed sites have a straight, obstacle-free pull from the
            // carriageway, with enough room to bring either end of the cab in.
            void Place(int id,int road,float portion,int side)
            {
                var safe=safes[id]=Yard.Safe(shop,world,id,road,portion,side);
                safe.Restore(Opened(id),Cleared(id));
            }
            Place(0,26,.36f,-1);
            Place(1,28,.38f,1);
            Place(2,57,.46f,-1);
            Place(3,32,.76f,1);
            Place(4,48,.71f,-1);
            Place(5,43,.22f,-1);
        }

        internal int ClosestSafe(float range=float.PositiveInfinity)
        {
            int index=-1;
            var here=Here;
            float best=range*range;
            for(int i=0;i<SafeCount;i++)
            {
                if(Cleared(i)) continue;
                float d=(safes[i].position-here).sqrMagnitude;
                if(d>=best) continue;
                best=d;
                index=i;
            }
            return index;
        }

        internal bool CanHook()
        {
            if(NearSafe<0 || Opened(NearSafe) || Foot.Walking || !Stopped || Truck.transform.up.y<.78f) return false;
            var safe=safes[NearSafe];
            Vector2 target=safe.position-Basin.XZ(Truck.position);
            if(target.sqrMagnitude<5*5 || target.sqrMagnitude>22*22) return false;
            return Vector2.Dot(target.normalized,Basin.XZ(safe.frame.forward))>.36f &&
                Vector2.Dot(target.normalized,Basin.XZ(Game.WinchAim).normalized)>.95f;
        }

        void AttachSafe()
        {
            attached=NearSafe;
            anchor=safes[attached].Hook;
            Strain=0;
            Pulling=true;
            rope.gameObject.SetActive(true);
            Rig.Chime("accept");
        }

        void Collecting()
        {
            NearSafe=ClosestSafe(55);
            if(!OnDoor) return;
            if(Truck.linearVelocity.sqrMagnitude>1) { EndWinch(); return; }
            // Flex the clasp before it breaks. If the driver releases
            // early, the spring takes the slack back up.
            Strain=Mathf.Min(1,Strain+Time.deltaTime*.38f);
            if(Strain<1) return;
            int id=attached;
            Data.safes|=1<<id;
            safes[id].speed=106;
            EndWinch();
            Notify("lock broken   /   collect the pouch on foot","purchase");
            Save();
        }

        void Swing()
        {
            for(int i=0;i<safes.Length;i++)
            {
                var s=safes[i];
                bool cable=attached==i;
                float target=Opened(i)?112:cable?Strain*(6+Mathf.Sin(Time.time*56)):0;
                float error=target-s.angle;
                if(Mathf.Abs(error)<.01f && Mathf.Abs(s.speed)<.01f && !cable) continue;
                float dt=Time.fixedDeltaTime;
                s.speed+=(error*54-s.speed*9)*dt;
                s.angle+=s.speed*dt;
                s.door.localRotation=Quaternion.Euler(0,s.angle,0);
                if(cable) anchor=s.Hook;
            }
        }

        bool CollectPouch()
        {
            int id=ClosestSafe(4);
            if(id<0 || !Opened(id)) return false;
            var safe=safes[id];
            safe.bag.gameObject.SetActive(false);
            Data.mailbags|=1<<id;
            NearSafe=-1;
            Game.State.player.UnlockEntry("pouch."+id);
            Post(safe.name,PouchPay);
            bool last=Waybill.Count(Data.mailbags)==SafeCount;
            if(last) Data.colors|=1<<PostPaint;
            Notify($"+{PouchPay} sc   /   "+(last?"postal scarlet unlocked":"pouch recovered   /   new journal entry"),"cache");
            if(Data.fieldPin && Data.markerName==safe.name) Pin(-1);
            Save();
            return true;
        }
    }
}
