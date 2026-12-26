using System.Collections.Generic;
using UnityEngine;
using static Courier.TerminalDisplay;

namespace Courier
{
    // Entry IDs are independent of order and display copy. The caller owns unlocks.
    public sealed class JournalPage
    {
        readonly JournalEntry[] catalog;
        const int Rows=7, RowHeight=65;
        readonly List<string> unlocked;
        readonly List<JournalEntry> index=new();
        JournalEntry selected;
        int first, hover=-1;
        float scrollY, maxScroll;
        GUIStyle prose;
        static Rect Row(int n) => new(61,153+n*RowHeight,279,58);

        public JournalPage(JournalEntry[] entries,List<string> unlockedEntryIds)
        {
            catalog=entries;
            unlocked=unlockedEntryIds;
            Refresh();
        }

        public string SelectedId
        {
            get { Refresh(); return selected?.id ?? ""; }
            set
            {
                Refresh();
                for(int n=0;n<index.Count;n++)
                    if(index[n].id==value) { Select(n); return; }
            }
        }

        void Refresh()
        {
            index.Clear();
            if(unlocked!=null)
                foreach(var e in catalog)
                    if(unlocked.Contains(e.id)) index.Add(e);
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

        public void Tick(MenuInput nav)
        {
            Refresh();
            if(selected==null) return;
            var pointer=nav.pointer;
            float scroll=nav.scroll;
            if(nav.moved)
            {
                hover=-1;
                for(int n=0;n<Rows && first+n<index.Count;n++)
                    if(Row(n).Contains(pointer))
                    {
                        hover=first+n;
                        if(nav.click) Select(hover);
                        break;
                    }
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
                Select((index.IndexOf(selected)+(up?-1:1)+index.Count)%index.Count);
            }
            if(nav.keyboard?.pageDownKey.wasPressedThisFrame==true) scrollY+=290;
            if(nav.keyboard?.pageUpKey.wasPressedThisFrame==true) scrollY-=290;
            if(nav.pad!=null) scrollY-=nav.pad.rightStick.ReadValue().y*300*Time.unscaledDeltaTime;
            scrollY=Mathf.Clamp(scrollY-Mathf.Clamp(scroll,-3f,3f)*48,0,maxScroll);
        }

        public void Draw(TerminalDisplay screen)
        {
            if(Event.current.type!=EventType.Repaint) return;
            Refresh();
            Fill(new Rect(46,82,1188,1),Rule);
            Fill(new Rect(46,632,1188,1),Rule);
            Fill(new Rect(355,83,1,549),Rule);
            screen.Print(73,118,16,"entries",Green,200);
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
                var r=Row(n);
                bool active=entry==selected;
                if(active) Fill(r,Green);
                else if(first+n==hover) Fill(r,Rule);
                if(active) screen.Print(r.x+11,r.y+18,16,">",Ink,18);
                screen.Print(r.x+34,r.y+18,16,entry.title,active?Ink:Bright,r.width-40);
                screen.Print(r.x+34,r.y+40,13,entry.stamp,active?Ink:Dim,r.width-40);
            }

            screen.Print(403,131,26,selected.title,Bright,760);
            screen.Print(403,169,15,selected.stamp,Dim,630);
            Fill(new Rect(403,198,785,1),Rule);
            var body=new Rect(403,228,selected.portrait==null?735:548,369);
            if(selected.portrait!=null)
            {
                var frame=new Rect(1002,229,184,220);
                Fill(frame,Rule);
                Fill(new Rect(frame.x+1,frame.y+1,182,218),Ink);
                GUI.color=Color.white;
                GUI.DrawTexture(new Rect(frame.x+4,frame.y+4,176,212),selected.portrait,ScaleMode.ScaleToFit,true);
                if(!string.IsNullOrEmpty(selected.caption)) screen.Center(frame.center.x,frame.yMax+22,14,selected.caption,Green,220);
            }

            prose ??= new GUIStyle(GUI.skin.label)
            {
                font=screen.Font, fontSize=18, padding=new RectOffset(),
                alignment=TextAnchor.UpperLeft, wordWrap=true, richText=true, clipping=TextClipping.Clip
            };
            prose.normal.textColor=QualitySettings.activeColorSpace==ColorSpace.Linear?Green.gamma:Green;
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
                Fill(new Rect(1211,body.y,2,body.height),Rule);
                Fill(new Rect(1210,body.y+(body.height-thumb)*scrollY/maxScroll,4,thumb),Green);
                screen.Print(386,675,14,HaulTrial.UsingPad?"[rs] scroll":"[wheel / pgup / pgdn] scroll",Dim);
            }
            screen.Print(46,675,14,HaulTrial.UsingPad?"[d-pad] change entry":"[up / down] change entry",Green);
            screen.Print(994,675,14,$"{number:00} / {index.Count:00}",Dim,240,TextAnchor.MiddleRight);
        }
    }
}
