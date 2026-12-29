using System.Collections.Generic;
using UnityEngine;
using static Courier.MenuInput;
using static Courier.TerminalDisplay;

namespace Courier
{
    public sealed class BindingPage
    {
        static readonly string[] Groups={"shared","driving","on foot"};
        static readonly Rect Back=new(876,57,132,34);
        static readonly Rect Reset=new(808,620,200,36);
        static readonly MenuStrip Tabs=new(276,108,238,36,dx:246);
        static readonly MenuStrip Lines=new(276,184,730,31,dy:32);
        static Rect Cell(int i,bool pad) => new(pad?808:606,Lines[i].y,198,31);
        readonly List<CourierBindings.Definition> rows=new();
        readonly CourierBindings keys;
        int group, focus, overTab;
        bool gamepad, listening, overBack, overReset;
        string notice;
        float until;
        Bind Command => rows[focus].command;

        public BindingPage(CourierBindings keys) => this.keys=keys;

        public void Enter()
        {
            overTab=-1;
            overReset=overBack=false;
            gamepad=HaulTrial.UsingPad;
            Section(0);
        }

        void Section(int n)
        {
            group=n;
            rows.Clear();
            foreach(var d in CourierBindings.Catalog)
                if(d.section==group) rows.Add(d);
            focus=rows.FindIndex(d=>keys.Path(d.command,gamepad)!=null);
            listening=false;
            notice="";
        }

        void Message(string s)
        {
            notice=s;
            until=Time.unscaledTime+3.5f;
        }

        public bool Tick(MenuInput nav)
        {
            if(listening)
            {
                if(nav.cancel || (nav.click && Back.Contains(nav.pointer)))
                {
                    listening=false;
                    notice="";
                }
                else if(keys.Capture(Command,gamepad) is string path)
                {
                    listening=!keys.Change(Command,gamepad,path,out string message);
                    Message(message);
                }
                return false;
            }
            overBack=Back.Contains(nav.pointer);
            overReset=Reset.Contains(nav.pointer);
            if(nav.back || (overBack && nav.click)) return true;
            if((overReset && nav.click) || Pressed(nav.keyboard?.f9Key) || Pressed(nav.pad?.buttonNorth))
            {
                keys.Defaults();
                Message("default controls restored");
                return false;
            }
            overTab=Tabs.Hit(nav.pointer,Groups.Length);
            if(nav.click && overTab>=0) { Section(overTab); return false; }
            int tab=nav.TabStep;
            if(tab!=0) Section(Cycle(group,tab,Groups.Length));
            if(nav.vertical!=0 || nav.scroll!=0)
            {
                int step=nav.vertical!=0 ? nav.vertical : nav.scroll>0 ? -1 : 1;
                do focus=Cycle(focus,step,rows.Count); while(keys.Path(Command,gamepad)==null);
            }
            if(nav.horizontal!=0 && keys.Path(Command,!gamepad)!=null) gamepad=!gamepad;
            int hit=nav.moved?Lines.Hit(nav.pointer,rows.Count):-1;
            if(hit>=0)
            {
                bool column=Cell(hit,true).Contains(nav.pointer);
                if(Cell(hit,column).Contains(nav.pointer) && keys.Path(rows[hit].command,column)!=null)
                {
                    focus=hit;
                    gamepad=column;
                    listening=nav.click;
                }
            }
            if(nav.accept) listening=true;
            if(listening) notice="";
            return false;
        }

        string Caption()
        {
            if(!string.IsNullOrEmpty(notice) && Time.unscaledTime<until) return notice;
            if(listening)
                return gamepad?"press a button    [start] cancel":"press a key or mouse button    [esc] cancel";
            return HaulTrial.UsingPad ? "[lb/rb] page    [d-pad] move    [a] change" :
                "[tab] page    [arrows] move    [enter] change";
        }

        public void Draw(TerminalDisplay t)
        {
            Frame(new(245,36,790,648));
            t.Print(276,74,22,"remap controls",Bright);
            t.Button(Back,listening?(gamepad?"[start] cancel":"[esc] cancel"):BackLabel,overBack);
            for(int i=0;i<Groups.Length;i++)
            {
                var rect=Tabs[i];
                bool active=group==i;
                Fill(rect,active?Green:overTab==i?Rule:new Color32(12,35,22,255));
                t.Center(rect.center.x,rect.center.y,15,Groups[i],active?Ink:Green,210);
            }
            t.Print(297,165,14,"action",Dim);
            t.Center(Cell(0,false).center.x,165,14,"keyboard / mouse",Dim,198);
            t.Center(Cell(0,true).center.x,165,14,"gamepad",Dim,198);
            for(int i=0;i<rows.Count;i++)
            {
                var line=Lines[i];
                var row=rows[i];
                if(focus==i) Fill(line,Highlight);
                t.Print(297,line.center.y,16,row.label,i==focus?Bright:Green,286);
                for(int col=0;col<2;col++)
                {
                    bool pad=col==1;
                    var cell=Cell(i,pad);
                    bool selected=i==focus && gamepad==pad;
                    bool bound=keys.Path(row.command,pad)!=null;
                    bool stick=pad && !bound &&
                        row.command is Bind.Left or Bind.Right or >=Bind.Forward and <=Bind.StrafeRight;
                    string label=selected && listening?"...":stick?"left stick":keys.Name(row.command,pad);
                    if(selected) Fill(cell,listening?Bright:Rule);
                    t.Center(cell.center.x,cell.center.y,15,label,
                        selected?(listening?Ink:Bright):bound?Green:Dim,196);
                }
            }
            Bar(276,605,730,1,Rule);
            t.Print(276,638,14,Caption(),listening?Bright:Dim,524);
            if(!listening) t.Button(Reset,HaulTrial.UsingPad?"[y] defaults":"[f9] defaults",overReset);
        }
    }
}
