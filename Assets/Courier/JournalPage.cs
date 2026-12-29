using System.Collections.Generic;
using UnityEngine;
using static Courier.MenuInput;
using static Courier.TerminalDisplay;

namespace Courier
{
    // Entry IDs are independent of order and display copy. The caller owns unlocks.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class JournalPage
    {
        readonly JournalEntry[] catalog;
        const int Rows=7;
        static readonly MenuStrip Entries=new(61,153,279,58,dy:65);
        static readonly Rect Filter=new(61,99,279,38);
        static readonly (string name,string prefix)[] Sections={
            ("all entries",""),("handbook","book."),("the line","line."),("field orders","order."),
            ("stops","place."),("lost post","cache."),("drifts","field."),("album","print."),
            ("public works","works."),("collections","pouch."),("night negatives","watch."),("recoveries","rescue.")
        };
        readonly List<string> unlocked;
        readonly List<JournalEntry> index=new();
        JournalEntry selected;
        int first, hover=-1, section, known=-1;
        bool filtering=>catalog.Length>Rows;
        float scrollY, maxScroll;
        GUIStyle prose;

        public JournalPage(JournalEntry[] entries,List<string> unlockedEntryIds)
        {
            catalog=entries;
            unlocked=unlockedEntryIds;
            Refresh();
        }

        bool Matches(string id)=>section==0 || id!=null &&
            (id.StartsWith(Sections[section].prefix) || section==2 && id=="bellwater.post");

        public string SelectedId
        {
            get { Refresh(); return selected?.id ?? ""; }
            set
            {
                if(!Matches(value))
                {
                    section=0;
                    known=-1;
                }
                Refresh();
                for(int n=0;n<index.Count;n++)
                    if(index[n].id==value) { Select(n); return; }
            }
        }

        void Refresh()
        {
            int total=unlocked?.Count??0;
            if(total==known) return;
            known=total;
            index.Clear();
            if(unlocked!=null)
                foreach(var e in catalog)
                    if(unlocked.Contains(e.id) && Matches(e.id)) index.Add(e);
            if(index.Count==0)
            {
                selected=null;
                first=0; scrollY=maxScroll=0;
            }
            else Select(Mathf.Max(0,index.IndexOf(selected)));
        }

        void Select(int n)
        {
            if(selected!=index[n])
            {
                selected=index[n];
                scrollY=maxScroll=0;
            }
            first=Mathf.Clamp(first,Mathf.Max(0,n-Rows+1),Mathf.Min(n,Mathf.Max(0,index.Count-Rows)));
        }

        public bool FilterInput(MenuInput nav) => filtering && (Pressed(nav.keyboard?.rKey) ||
            Pressed(nav.pad?.buttonWest) || nav.click && Filter.Contains(nav.pointer));

        public void Tick(MenuInput nav)
        {
            if(FilterInput(nav))
            {
                do
                {
                    section=Cycle(section,1,Sections.Length);
                    known=-1;
                    Refresh();
                }
                while(section>0 && index.Count==0);
                hover=-1;
                if(index.Count>0) Select(0);
            }
            Refresh();
            if(selected==null) return;
            var pointer=nav.pointer;
            float scroll=nav.scroll;
            if(nav.moved)
            {
                int hit=Entries.Hit(pointer,Mathf.Min(Rows,index.Count-first));
                hover=hit<0?-1:first+hit;
                if(nav.click && hover>=0) Select(hover);
            }
            bool up=nav.up, down=nav.down;
            if(scroll!=0 && (pointer.x<356 || maxScroll<=0))
            {
                up|=scroll>0; down|=scroll<0;
                scroll=0;
            }
            if(up || down)
            {
                hover=-1;
                Select(Cycle(index.IndexOf(selected),up?-1:1,index.Count));
            }
            if(Pressed(nav.keyboard?.pageDownKey)) scrollY+=290;
            if(Pressed(nav.keyboard?.pageUpKey)) scrollY-=290;
            if(nav.pad!=null) scrollY-=nav.pad.rightStick.ReadValue().y*300*Time.unscaledDeltaTime;
            scrollY=Mathf.Clamp(scrollY-Mathf.Clamp(scroll,-3f,3f)*48,0,maxScroll);
        }

        public void Draw(TerminalDisplay screen)
        {
            if(Event.current.type!=EventType.Repaint) return;
            Refresh();
            Bar(46,82,1188,1,Rule);
            Bar(46,632,1188,1,Rule);
            Bar(355,83,1,549,Rule);
            if(filtering)
            {
                Fill(Filter,Highlight);
                screen.Print(73,118,16,(HaulTrial.UsingPad?"[x] ":"[r] ")+Sections[section].name,Bright,201);
            }
            else screen.Print(73,118,16,"entries",Green,200);
            screen.Print(245,118,14,index.Count.ToString("00"),Dim,80,TextAnchor.MiddleRight);
            if(selected==null)
            {
                screen.Center(795,355,17,"no entries yet",Dim);
                return;
            }

            int number=index.IndexOf(selected)+1;
            for(int n=0;n<Rows && first+n<index.Count;n++)
            {
                var entry=index[first+n];
                var r=Entries[n];
                bool active=entry==selected;
                if(active) Fill(r,Green);
                else if(first+n==hover) Fill(r,Rule);
                if(active) screen.Print(r.x+11,r.y+18,16,">",Ink,18);
                screen.Print(r.x+34,r.y+18,16,entry.title,active?Ink:Bright,r.width-40);
                screen.Print(r.x+34,r.y+40,13,entry.stamp,active?Ink:Dim,r.width-40);
            }

            screen.Print(403,131,26,selected.title,Bright,760);
            screen.Print(403,169,15,selected.stamp,Dim,630);
            Bar(403,198,785,1,Rule);
            if(selected.portrait && selected.id.StartsWith("print."))
            {
                Frame(new Rect(440,209,706,404));
                GUI.color=Color.white;
                GUI.DrawTexture(new Rect(445,215,696,392),selected.portrait,ScaleMode.ScaleToFit,false);
                screen.Print(736,169,16,selected.caption,Paper,451,TextAnchor.MiddleRight);
                Footer(screen,number);
                return;
            }
            var body=new Rect(403,228,selected.portrait==null?735:548,369);
            if(selected.portrait!=null)
            {
                var frame=new Rect(1002,229,184,220);
                Frame(frame);
                GUI.color=Color.white;
                GUI.DrawTexture(new Rect(frame.x+4,frame.y+4,176,212),selected.portrait,ScaleMode.ScaleToFit,true);
                if(!string.IsNullOrEmpty(selected.caption)) screen.Center(frame.center.x,frame.yMax+22,14,selected.caption,Green,220);
            }

            prose ??= new GUIStyle(GUI.skin.label)
            {
                font=screen.Font, fontSize=18, padding=new RectOffset(),
                alignment=TextAnchor.UpperLeft, wordWrap=true, richText=true, clipping=TextClipping.Clip
            };
            prose.normal.textColor=TextColor(Green);
            var content=new GUIContent(selected.body);
            var height=Mathf.Ceil(prose.CalcHeight(content,body.width))+4;
            maxScroll=Mathf.Max(0,height-body.height);
            scrollY=Mathf.Min(scrollY,maxScroll);
            GUI.BeginGroup(body);
            GUI.Label(new Rect(0,-scrollY,body.width,height),content,prose);
            GUI.EndGroup();
            if(maxScroll>0)
            {
                float thumb=Mathf.Max(14,body.height*body.height/height);
                Bar(1211,body.y,2,body.height,Rule);
                Bar(1210,body.y+(body.height-thumb)*scrollY/maxScroll,4,thumb,Green);
                screen.Print(386,675,14,HaulTrial.UsingPad?"[rs] scroll":"[wheel / pgup / pgdn] scroll",Dim);
            }
            Footer(screen,number);
        }

        void Footer(TerminalDisplay screen,int number)
        {
            screen.Print(46,675,14,HaulTrial.UsingPad?"[d-pad] change entry":"[up / down] change entry",Green);
            screen.Print(994,675,14,$"{number:00} / {index.Count:00}",Dim,240,TextAnchor.MiddleRight);
        }
    }
}
