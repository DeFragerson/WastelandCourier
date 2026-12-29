using UnityEngine;
using static Courier.MenuInput;
using static Courier.TerminalDisplay;

namespace Courier
{
    internal sealed class FrontPage
    {
        Waybill file;
        bool unreadable;
        readonly Texture2D painting=NightShift.Paint();
        const int Count=5;
        static readonly MenuStrip Rows=new(77,315,353,39,dy:44);
        static readonly Rect Left=new(77,265,46,37), Right=new(384,265,46,37);
        static readonly Rect Yes=new(652,398,203,42), No=new(425,398,203,42);
        int focus;
        readonly float opened=Time.realtimeSinceStartup;
        bool confirm, erase, mouse;
        string error;
        int First => file==null?1:0;
        public enum Action { Wait, New, Continue, Practice, Settings }
        public Waybill Continue => file;
        public FrontPage() => ReadSlot();

        void ReadSlot()
        {
            file=Records.Load();
            unreadable=file==null && Records.Occupied;
            focus=First;
        }
        public void Dispose() => Object.Destroy(painting);
        public void SaveError() => error="Preferences not saved. Check storage.";

        public Action Tick(MenuInput nav)
        {
            if(confirm)
            {
                if(nav.back) { confirm=false; return Action.Wait; }
                if(nav.horizontal!=0 || nav.next || nav.vertical!=0) erase=!erase;
                bool hit=Yes.Contains(nav.pointer)||No.Contains(nav.pointer);
                if(nav.moved && hit) erase=Yes.Contains(nav.pointer);
                if(nav.accept || nav.click && hit)
                {
                    if(erase)
                    {
                        if(Records.Archive(file)) return Action.New;
                        error="Couldn't archive that run. Check storage.";
                    }
                    confirm=false;
                }
                return Action.Wait;
            }
            int slotStep=nav.click && Left.Contains(nav.pointer)?-1:nav.click && Right.Contains(nav.pointer)?1:nav.horizontal;
            if(slotStep!=0)
            {
                var options=HaulTrial.Options;
                options.service=Cycle(options.service,slotStep,Records.Slots);
                ReadSlot();
                error=Records.SaveOptions(options)?null:"Couldn't save your slot preference.";
                return Action.Wait;
            }
            if(!mouse) mouse=Time.realtimeSinceStartup-opened>.45f;
            if(nav.click || mouse && nav.moved)
            {
                int row=Rows.Hit(nav.pointer,Count);
                if(row>=First) focus=row;
            }
            int step=nav.next?1:nav.vertical;
            if(step!=0) focus=First+Cycle(focus-First,step,Count-First);
            if(Pressed(nav.keyboard?.homeKey)) focus=First;
            if(!nav.accept && !(nav.click && Rows.Hit(nav.pointer,Count)==focus)) return Action.Wait;
            if(focus==0) return Action.Continue;
            if(focus==1)
            {
                if(file==null && !unreadable) return Action.New;
                confirm=true;
                erase=false;
            }
            else if(focus==2) return Action.Practice;
            else if(focus==3) return Action.Settings;
            else
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.ExitPlaymode();
#else
                Application.Quit();
#endif
            }
            return Action.Wait;
        }

        public void Draw(TerminalDisplay t,bool loading)
        {
            Fill(new(0,0,1280,720),Color.white,painting);
            float time=Time.unscaledTime;
            if(Mathf.Repeat(time,2.2f)<.47f) Bar(971,80,6,6,Alarm);
            // Reflections in the cab and faint cold rain across the cut.
            for(int n=0;n<53;n++)
            {
                float y=Mathf.Repeat(59*n+time*(120+n%13*16),616);
                float x=493+Mathf.Repeat(103*n-y*.18f,810);
                Bar(x,y,1.4f,4+n%8,new Color32(234,240,222,32));
            }
            Bar(80,67,52,7,Amber);
            t.Print(148,71,16,"HUSH BASIN    /    DISTRICT 07",Paper,410);
            t.Print(72,146,74,"WASTELAND",Paper,543);
            t.Print(71,225,86,"COURIER",Amber,543);
            string slot=$"service {Records.Slot+1:00}";
            string summary=unreadable?"unreadable":file==null?"empty":$"day {file.world.climate.day:00}";
            if(!loading)
            {
                Fill(Left,Highlight);
                Fill(Right,Highlight);
                t.Center(Left.center.x,284,20,"<",Green);
                t.Center(Right.center.x,284,20,">",Green);
                t.Center(254,284,16,slot.ToUpperInvariant()+"  /  "+summary,Bright,252);
            }
            if(loading)
            {
                t.Print(81,382,22,"tuning to dispatch ...",Bright);
                for(int i=0;i<18;i++) Bar(82+i*17,414,12,16,i<3+(time*12)%15?Amber:Rule);
            }
            else
            {
                for(int i=0;i<Count;i++)
                {
                    var r=Rows[i];
                    bool active=i==focus;
                    if(active) Fill(r,Amber);
                    string text=i switch {0=>"continue",1=>"new service",2=>"proving ground",3=>"settings",_=>"exit"};
                    if(active) t.Print(r.x+16,r.center.y,20,">",Ink);
                    t.Print(r.x+43,r.center.y,20,text,i<First?Dim:active?Ink:Paper);
                    if(active && time%1.1f<.67f) Bar(r.xMax-27,r.y+14,8,16,Ink);
                }
                string note=focus switch {
                    0=>$"{file.CallSign}   /   {file.jobs} {(file.jobs==1?"job":"jobs")}   /   {file.money} sc\n{file.saved}   /   {Basin.Sites[file.lastStop].name}",
                    1 when unreadable=>"Can't read this record. A fresh start will\nkeep a copy of the original files.",
                    1=>"Start the mail run at Switchyard.\nOne flatbed, a full tank and 85 scrip.",
                    2=>"The original 441 m test loop.\nPractise handling loose freight.",
                    3=>"Sound, controls, graphics and accessibility.\nShared across all three services.",
                    _=>"Clock out of the service."
                };
                t.Text(81,553,16,error??note,47,error!=null?Alarm:Paper);
            }
            Bar(80,624,1120,1,Rule);
            t.Print(81,661,15,HaulTrial.UsingPad?"[up / down] select    [left / right] slot    [a] accept":"[up / down] select    [left / right] slot    [enter] accept",Green,645);
            t.Print(740,661,15,"INLAND POST    //    CH 11.17",Dim,460,TextAnchor.MiddleRight);
            if(!confirm || loading) return;
            Fill(new(0,0,1280,720),new Color32(1,10,5,187));
            Frame(new(365,242,550,239));
            t.Center(640,293,23,"replace "+slot+"?",Amber);
            t.Center(640,342,17,unreadable?"We can't load this record.":"Your current run will be archived and",Paper,510);
            t.Center(640,365,17,unreadable?"The original files will be kept.":"replaced by a fresh driver record.",Paper,510);
            Fill(erase?Yes:No,Amber);
            t.Center(No.center.x,419,17,"keep record",erase?Paper:Ink);
            t.Center(Yes.center.x,419,17,"start fresh",erase?Ink:Paper);
        }
    }
}
