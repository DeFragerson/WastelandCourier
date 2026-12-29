using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using static Courier.TerminalDisplay;

namespace Courier
{
    // Negatives are local to this service. One print per subject plus a free
    // picture slot keeps retakes cheap and prevents an ever-growing save.
    public sealed partial class Career
    {
        internal const int KeeperCount=10, TruckPrint=13, FreePrint=14, PrintCount=FirstNight+Sightings;
        internal bool LookingThroughLens { get; private set; }
        internal bool Exposing { get; private set; }
        int subject;
        float zoom=1;
        float shutter;
        string feedback="";
        internal static string PrintName(int id)=>id switch
        {
            TruckPrint=>"truck 07",
            FreePrint=>"loose postcard",
            >=FirstNight=>NightName(id-FirstNight),
            10=>"inverted rain",11=>"magnetic eye",12=>"red wind",
            _=>Basin.Sites[id].keeper+" / "+Basin.Sites[id].name
        };
        public bool HasPrint(int id)=>(Data.plates & (1<<id))!=0;
        static int Rate(int id)=>id>=FirstNight?NightFee:id==FreePrint?0:id==TruckPrint?40:id<KeeperCount?55:80;
        string FileFor(int id)=>Path.Combine(Records.Folder,"Prints",Data.seed+"-"+id.ToString("00")+".jpg");

        internal void OpenAlbum(JournalEntry e,int id)
        {
            if(!HasPrint(id)) return;
            e.caption=Data.stamps[id];
            Texture2D photo=null;
            try
            {
                string path=FileFor(id);
                if(!File.Exists(path) || new FileInfo(path).Length>2048*1024) return;
                photo=new Texture2D(2,2,TextureFormat.RGB24,false);
                if(photo.LoadImage(File.ReadAllBytes(path),true))
                {
                    photo.hideFlags=HideFlags.DontSave;
                    photo.filterMode=FilterMode.Point;
                    e.portrait=photo;
                    return;
                }
            }
            catch(IOException ex) { Debug.LogWarning("Album: "+ex.Message); }
            catch(UnauthorizedAccessException ex) { Debug.LogWarning("Album: "+ex.Message); }
            if(photo) Destroy(photo);
        }

        int Focus()
        {
            var eye=Game.chase;
            var origin=eye.transform.position;
            bool Centred(Vector3 point,float min,float max)
            {
                var v=point-origin;
                float d=v.magnitude;
                if(d<min || d>max) return false;
                var screen=eye.WorldToViewportPoint(point);
                return screen.z>0 && Mathf.Abs(screen.x-.5f)<.16f && Mathf.Abs(screen.y-.5f)<.22f;
            }
            bool Clear(Vector3 point) => !Physics.Linecast(origin,point,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            int site=Basin.NearestSite(Here);
            var person=Basin.Sites[site].Center+new Vector3(11,1.64f,4);
            // End the sight line just outside the keeper's solid body.
            if(Centred(person,1,32) && Clear(Vector3.MoveTowards(person,origin,.42f))) return site;
            if(Watch>=0 && Apparition!=Vector3.zero && Centred(Apparition,4,160) && Clear(Apparition))
                return FirstNight+Watch;
            var spot=Fields[ClosestField];
            if(Centred(spot.point,3,82) && Clear(spot.point)) return KeeperCount+spot.kind;
            var truck=Truck.transform.TransformPoint(0,1,-.45f);
            if(Centred(truck,3,64) &&
                (!Physics.Linecast(origin,truck,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                || hit.rigidbody==Truck)) return TruckPrint;
            return FreePrint;
        }

        internal void LowerCamera()
        {
            if(!LookingThroughLens) return;
            Game.chase.fieldOfView=FootMode.WalkFov;
            LookingThroughLens=false;
        }

        internal bool FramePhoto(float dt)
        {
            var keys=Game.Keys;
            if(!Data.Own(CameraKit) || Foot.Hands.Holding || !keys.Held(Bind.Rotate))
            {
                LowerCamera();
                return false;
            }
            if(!LookingThroughLens) Foot.Hands.Release();
            LookingThroughLens=true;
            float step=keys.ReachStep(Bind.Farther,dt)-keys.ReachStep(Bind.Closer,dt);
            zoom=Mathf.Clamp(zoom+step,1,4);
            Game.chase.fieldOfView=2*Mathf.Rad2Deg*Mathf.Atan(.62f/zoom);
            subject=Focus();
            if(!Exposing && Time.time>=shutter && keys.Pressed(Bind.Grab))
            {
                if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) return true;
                StartCoroutine(Expose(subject));
            }
            return true;
        }

        // Read the rendered game frame with the entire instrument layer hidden,
        // never another window. Crop to the 16:9 finder and keep the palette.
        static Texture2D Develop()
        {
            int units=Mathf.Max(1,Mathf.Min(Screen.width/16,Screen.height/9));
            int w=units*16,h=units*9;
            var raw=new Texture2D(w,h,TextureFormat.RGB24,false);
            var plate=RenderTexture.GetTemporary(768,432,0,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;
            try
            {
                raw.ReadPixels(new Rect((Screen.width-w)/2,(Screen.height-h)/2,w,h),0,0,false);
                raw.filterMode=FilterMode.Point;
                raw.Apply(false);
                Graphics.Blit(raw,plate);
                RenderTexture.active=plate;
                var print=new Texture2D(768,432,TextureFormat.RGB24,false)
                    {filterMode=FilterMode.Point,hideFlags=HideFlags.DontSave};
                print.ReadPixels(new Rect(0,0,768,432),0,0,false);
                print.Apply(false);
                return print;
            }
            finally
            {
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(plate);
                Destroy(raw);
            }
        }

        IEnumerator Expose(int id)
        {
            Exposing=true;
            Rig.Chime("gear");
            yield return new WaitForEndOfFrame();
            Exposing=false;
            shutter=Time.time+.74f;
            Texture2D photo=null;
            try
            {
                photo=Develop();
                string path=FileFor(id);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path+".writing",photo.EncodeToJPG(93));
                if(File.Exists(path)) File.Replace(path+".writing",path,null);
                else File.Move(path+".writing",path);
            }
            catch(Exception ex)
            {
                if(photo) Destroy(photo);
                Debug.LogWarning("Develop print: "+ex.Message);
                feedback="film lost  /  check storage";
                Notify(feedback,"error");
                yield break;
            }
            var entry=Array.Find(Game.Journal,e=>e.id=="print."+id);
            if(entry.portrait) Destroy(entry.portrait);
            entry.portrait=photo;
            var climate=Game.State.climate;
            Data.stamps[id]=entry.caption=$"day {Day:00}   /   {climate.Clock}   /   {climate.Description}   /   {zoom:0.0}x";
            int payment=HasPrint(id)?0:Rate(id);
            if(payment>0) Post("photo / "+PrintName(id),payment);
            Data.plates|=1<<id;
            if(id>=FirstNight) NightPrint(id);
            Game.State.player.UnlockEntry(entry.id);
            Game.State.player.journalSelection=entry.id;
            feedback=PrintName(id)+(payment>0?$"   /   +{payment} sc":"   /   saved");
            Notify(feedback,"cache");
            if(!Save()) feedback=Message;
        }

        internal void DrawLens(TerminalDisplay t)
        {
            bool paid=subject!=FreePrint && !HasPrint(subject);
            bool done=Time.time<shutter;
            Color ink=paid?Bright:Paper;
            for(int x=-1;x<=1;x+=2)
            for(int y=-1;y<=1;y+=2)
            {
                float u=640+x*204,v=360+y*158;
                Bar(u-(x>0?41:0),v,42,3,ink);
                Bar(u,v-(y>0?31:0),3,34,ink);
            }
            Bar(634,358,12,3,ink);
            Bar(638,354,3,12,ink);
            Bar(348,48,584,48,Ink);
            string title=PrintName(subject)+(paid?$"    +{Rate(subject)} sc":HasPrint(subject)?"    retake":"");
            t.Center(640,72,19,done?feedback:$"{zoom:0.0}x    /    "+title,done?Amber:ink,560);
            Bar(321,629,638,48,Ink);
            string hand=Game.Keys.Name(Bind.Grab,HaulTrial.UsingPad);
            string up=Game.Keys.Name(Bind.Farther,HaulTrial.UsingPad);
            string down=Game.Keys.Name(Bind.Closer,HaulTrial.UsingPad);
            string dial=(up,down) switch { ("wheel up","wheel down")=>"wheel", ("d-up","d-down")=>"d-pad", _=>up+" / "+down };
            string hint=$"[{hand}] shutter    [{dial}] zoom    release to lower";
            t.Center(640,654,hint.Length>60?13:16,hint,Paper,614);
        }
    }
}
