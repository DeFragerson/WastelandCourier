using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Courier
{
    [Serializable]
    public sealed class Waybill : ISerializationCallbackReceiver
    {
        public int version=1, seed, chapter, jobs, paid, clean, visited=1, caches, equipment, encounters, badges;
        public int money=85, pin=-1, lastStop, tows, streak, reserve;
        public int handJobs, nights, best, roadside, favours, letters, rumours;
        public int letterTo=-1;
        public int belt=-1, paint, colors=1;
        public int surveyed, stage, collected, tracking, plates;
        public int safes, mailbags;
        public int sponsored, framed, restored;
        public int customers, tradeBalance;
        public float[] extracted=new float[Career.RescueCount];
        public bool Freed(int id)=>extracted[id]>=Career.RescueTravel;
        public int Rescued
        {
            get
            {
                int done=0;
                for(int i=0;i<extracted.Length;i++) if(Freed(i)) done++;
                return done;
            }
        }
        public string[] stamps=new string[Career.PrintCount];
        public bool fieldPin, returned;
        public Vector2 marker;
        public string markerName;
        public float sampling;
        public RigState rig=new();
        public Freight load;
        // Unity serializes an inline null class as an object with zeroed fields.
        [SerializeField] bool carrying;
        public void OnBeforeSerialize() => carrying=load!=null;
        public void OnAfterDeserialize()
        {
            if(!carrying) load=null;
            if(extracted==null || extracted.Length==0) extracted=new float[Career.RescueCount];
            if(stamps?.Length!=Career.PrintCount) Array.Resize(ref stamps,Career.PrintCount);
        }
        public float timer;
        public float[] integrity={100,100,100,100};
        public bool assisted, byHand, shortest, quiet, manualNext;
        public WorldState world;
        public List<string> ledger=new();
        public string saved;
        public int Rank => jobs>=24?4:jobs>=12?3:jobs>=6?2:jobs>=2?1:0;
        public string CallSign => Rank switch { 4=>"roadmaster",3=>"veteran",2=>"outrider",1=>"carrier",_=>"rookie" };
        public bool Own(int id) => (equipment & 1<<id)!=0;
        public bool Found(int id) => (caches & 1<<id)!=0;
        public bool Visited(int id) => (visited & 1<<id)!=0;
        public int WorkStage(int id) => (restored & 1<<id)!=0?2:(framed & 1<<id)!=0?1:0;
        public int Share(int id) => (sponsored & 1<<id)==0?PublicWorks.Cost(id):0;
        public int FuelPrice(int id) => id<0?0:id!=PublicWorks.Port && WorkStage(id)==2?3:Basin.Sites[id].Price;
        public bool Workshop(int id) => id>=0 && (Basin.Sites[id].garage || id==PublicWorks.Port && WorkStage(id)==2);
        public static int Count(int bits)
        {
            int count=0;
            while(bits!=0) { bits&=bits-1; count++; }
            return count;
        }
        public bool Valid()
        {
            if(version!=1 || seed<0 || safes<0 || safes>=1<<Career.SafeCount || (mailbags & ~safes)!=0 || rig?.levels?.Length!=Rig.Names.Length || world?.truck==null || world.version!=1 || world.worldId!="hush" || world.truck.id!="truck.07" ||
                world.player?.journalUnlocks==null || world.climate==null || world.cargo==null ||
                integrity?.Length!=4 || ledger==null || pin< -1 || pin>=Basin.Sites.Length ||
                lastStop<0 || lastStop>=Basin.Sites.Length || chapter<0 || chapter>DispatchBook.Chapters ||
                money<0 || reserve<0 || reserve>10 || letterTo< -1 || letterTo>=Basin.Sites.Length ||
                belt< -1 || belt>=(load?.count??0) || paint<0 || paint>=Career.Paints.Length ||
                stage<0 || stage>(load?.Steps??0) || tracking<0 || tracking>(load?.count??0) || !float.IsFinite(marker.sqrMagnitude) ||
                fieldPin && string.IsNullOrEmpty(markerName) || !float.IsFinite(sampling) ||
                !float.IsFinite(timer) || timer<0 || !double.IsFinite(rig.metres) ||
                rig.beams<0 || rig.beams>2 || !float.IsFinite(rig.fuel) || !float.IsFinite(rig.condition) || !ValidPose(world.truck) ||
                !double.IsFinite(world.climate.hour) || world.climate.hour<0 || world.climate.hour>=24 ||
                world.climate.day<0 || !float.IsFinite(world.climate.rate) || world.climate.rate<0) return false;
            static bool ValidPose(BodyState pose) => float.IsFinite(pose.position.sqrMagnitude) &&
                Mathf.Abs(Quaternion.Dot(pose.rotation,pose.rotation)-1)<.01f;
            if(extracted?.Length!=Career.RescueCount) return false;
            foreach(float travel in extracted)
                if(!float.IsFinite(travel) || travel<0 || travel>Career.RescueTravel) return false;
            foreach(int level in rig.levels) if(level<0 || level>Rig.MaxLevel) return false;
            foreach(float value in integrity) if(!float.IsFinite(value) || value<0 || value>100) return false;
            var ids=new HashSet<string>();
            foreach(var item in world.cargo)
                if(item==null || string.IsNullOrEmpty(item.id) || !ids.Add(item.id) || !ValidPose(item)) return false;
            if(load!=null && (load.from<0 || load.from>=Basin.Sites.Length || load.to<0 || load.to>=Basin.Sites.Length ||
                load.count<1 || load.count>4 || load.from==load.to || string.IsNullOrEmpty(load.title) ||
                load.pay<1 || !float.IsFinite(load.length) || load.length<=0 || load.story && chapter>=DispatchBook.Chapters ||
                load.task==FieldTask.Crossing && (chapter!=DispatchBook.Chapters || returned) ||
                !Enum.IsDefined(typeof(FreightClass),load.kind) || !Enum.IsDefined(typeof(FieldTask),load.task))) return false;
            // A damaged file can still parse. A missing physical case
            // would make salvage and signed-for contracts impossible to finish.
            for(int i=1;i<=4;i++)
            {
                string id="freight."+i;
                var box=world.cargo.Find(b=>b.id==id);
                if(box==null || box.active!=(i<=(load?.count??0))) return false;
            }
            if(load!=null && load.Steps!=0)
            {
                int max=load.task==FieldTask.Relay?Basin.Sites.Length:load.task==FieldTask.Sample?12:Basin.Finds.Length;
                if(load.first<0 || load.first>=max || load.second<0 || load.second>=max) return false;
            }
            return PublicWorks.Valid(this) && Exchange.Valid(this);
        }
    }

    // Never overwrite the only readable copy. A failed save leaves the live run intact.
    public static class Records
    {
        public static string Folder => Path.Combine(Application.persistentDataPath,"WastelandCourier");
        static string FileName(string name) => Path.Combine(Folder,name+".json");

        static string Unreadable(string path) => path+"."+DateTime.UtcNow.Ticks+".unreadable";

        static T Read<T>(string path,Predicate<T> valid) where T:class
        {
            try
            {
                if(!File.Exists(path)) return null;
                var value=JsonUtility.FromJson<T>(File.ReadAllText(path));
                if(value!=null && valid(value)) return value;
                Debug.LogWarning("Unusable record "+path);
            }
            catch(Exception ex) { Debug.LogWarning("Read record: "+ex.Message); }
            return null;
        }

        static bool Write<T>(string name,T value,Predicate<T> valid) where T:class
        {
            try
            {
                Directory.CreateDirectory(Folder);
                string path=FileName(name), temp=path+".writing";
                File.WriteAllText(temp,JsonUtility.ToJson(value,true));
                if(Read(temp,valid)==null) return false;
                if(!File.Exists(path)) File.Move(temp,path);
                else File.Replace(temp,path,Read(path,valid)!=null?path+".bak":Unreadable(path));
                return true;
            }
            catch(Exception ex) { Debug.LogWarning("Write record: "+ex.Message); return false; }
        }

        static T Load<T>(string name,Predicate<T> valid) where T:class
        {
            string path=FileName(name);
            return Read(path,valid) ?? Read(path+".bak",valid);
        }

        public const int Slots=3;
        internal static int Slot=>HaulTrial.Options?.service??0;
        static string Line=>"line"+(Slot+1).ToString("00");
        public static Waybill Load() => Load<Waybill>(Line,w=>w.Valid());
        public static bool Save(Waybill data) => Write(Line,data,w=>w.Valid());
        internal static bool Occupied => File.Exists(FileName(Line)) || File.Exists(FileName(Line)+".bak");
        public static bool Archive(Waybill data)
        {
            if(data!=null) return Write(Slot==0?"previous":"previous"+(Slot+1).ToString("00"),data,w=>w.Valid());
            // Neither record is usable in this version. Write preserves the
            // original on replacement. Save the secondary file separately.
            try
            {
                string path=FileName(Line)+".bak";
                if(File.Exists(path)) File.Copy(path,Unreadable(path));
                return true;
            }
            catch(Exception ex) { Debug.LogWarning("Archive record: "+ex.Message); return false; }
        }
        public static CourierOptions Options() => Load<CourierOptions>("preferences",ValidOptions);
        public static bool SaveOptions(CourierOptions options) => Write("preferences",options,ValidOptions);
        static bool ValidOptions(CourierOptions o) => o.version==1 && o.service>=0 && o.service<Slots && o.controls!=null &&
            !o.controls.Exists(binding=>binding==null) && o.volume>=0 && o.volume<=1 && o.roadView>=0 && o.roadView<=2 && o.readout>=0 && o.readout<=3 &&
            o.lookSensitivity>=.25f && o.lookSensitivity<=1.75f && o.dithering>=0 && o.dithering<=3 &&
            Enum.IsDefined(typeof(WindowMode),o.windowMode);
    }
}
