using System.Collections.Generic;
using UnityEngine;
using static Courier.TerminalDisplay;

namespace Courier
{
    public sealed class BindingPage
    {
        static readonly string[] Groups={"shared","driving","on foot"};
        static readonly Rect Back=new(876,57,132,34);
        static readonly Rect Reset=new(808,620,200,36);
        static Rect Tab(int i) => new(276+246*i,108,238,36);
        static Rect Line(int i) => new(276,184+34*i,730,32);
        static Rect Cell(int i,bool pad) => new(pad?808:606,Line(i).y,198,32);
        readonly List<CourierBindings.Definition> rows=new();
        readonly CourierBindings keys;
        int group, focus;
        bool gamepad, listening, overBack, overReset;
        int overTab;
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
            group=(n+Groups.Length)%Groups.Length;
            rows.Clear();
            foreach(var d in CourierBindings.Catalog)
                if(d.section==group) rows.Add(d);
            focus=0;
            listening=false;
            notice="";
            if(keys.Path(Command,gamepad)==null) gamepad=!gamepad;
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
                    return false;
                }
                string path=keys.Capture(Command,gamepad);
                if(path!=null)
                {
                    listening=!keys.Change(Command,gamepad,path,out string message);
                    Message(message);
                }
                return false;
            }
            overBack=Back.Contains(nav.pointer);
            overReset=Reset.Contains(nav.pointer);
            if(nav.back || (overBack && nav.click)) return true;
            if((overReset && nav.click) || nav.keyboard?.f9Key.wasPressedThisFrame==true ||
                nav.pad?.buttonNorth.wasPressedThisFrame==true)
            {
                keys.Defaults();
                Message("default controls restored");
                return false;
            }
            overTab=-1;
            for(int i=0;i<Groups.Length;i++)
            {
                if(!Tab(i).Contains(nav.pointer)) continue;
                overTab=i;
                if(nav.click) { Section(i); return false; }
            }
            if(nav.next || nav.pad?.rightShoulder.wasPressedThisFrame==true) Section(group+1);
            else if(nav.pad?.leftShoulder.wasPressedThisFrame==true) Section(group-1);
            if(nav.vertical!=0 || nav.scroll!=0)
            {
                int step=nav.vertical!=0 ? nav.vertical : nav.scroll>0 ? -1 : 1;
                do focus=(focus+step+rows.Count)%rows.Count; while(keys.Path(Command,gamepad)==null);
            }
            if(nav.horizontal!=0 && keys.Path(Command,!gamepad)!=null) gamepad=!gamepad;
            if(nav.moved)
            {
                for(int i=0;i<rows.Count;i++)
                {
                    if(!Line(i).Contains(nav.pointer)) continue;
                    bool column=Cell(i,true).Contains(nav.pointer);
                    if(!Cell(i,column).Contains(nav.pointer) || keys.Path(rows[i].command,column)==null) break;
                    focus=i;
                    gamepad=column;
                    listening=nav.click;
                    break;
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
            Fill(new Rect(245,36,790,648),Rule);
            Fill(new Rect(246,37,788,646),Ink);
            t.Print(276,74,22,"remap controls",Bright);
            if(overBack) Fill(Back,Rule);
            t.Center(Back.center.x,Back.center.y,14,
                listening?(gamepad?"[start] cancel":"[esc] cancel"):(HaulTrial.UsingPad?"[b] back":"[esc] back"),Green,132);
            for(int i=0;i<Groups.Length;i++)
            {
                var rect=Tab(i);
                bool active=group==i;
                Fill(rect,active?Green:overTab==i?Rule:new Color32(12,35,22,255));
                t.Center(rect.center.x,rect.center.y,15,Groups[i],active?Ink:Green,210);
            }
            t.Print(297,165,14,"action",Dim);
            t.Center(Cell(0,false).center.x,165,14,"keyboard / mouse",Dim,198);
            t.Center(Cell(0,true).center.x,165,14,"gamepad",Dim,198);
            for(int i=0;i<rows.Count;i++)
            {
                var line=Line(i);
                var row=rows[i];
                if(focus==i) Fill(line,new Color32(14,50,29,255));
                t.Print(297,line.center.y,16,row.label,i==focus?Bright:Green,286);
                for(int col=0;col<2;col++)
                {
                    bool pad=col==1;
                    var cell=Cell(i,pad);
                    bool selected=i==focus && gamepad==pad;
                    bool bound=keys.Path(row.command,pad)!=null;
                    string label=keys.Name(row.command,pad);
                    if(pad && !bound && (row.command==Bind.Left || row.command==Bind.Right ||
                       (row.command>=Bind.Forward && row.command<=Bind.StrafeRight))) label="left stick";
                    if(selected)
                    {
                        Fill(cell,listening?Bright:Rule);
                        if(listening) label="...";
                    }
                    t.Center(cell.center.x,cell.center.y,15,label,
                        selected?(listening?Ink:Bright):bound?Green:Dim,196);
                }
            }
            Fill(new Rect(276,605,730,1),Rule);
            t.Print(276,638,14,Caption(),listening?Bright:Dim,524);
            if(!listening)
            {
                if(overReset) Fill(Reset,Rule);
                t.Center(Reset.center.x,638,14,HaulTrial.UsingPad?"[y] defaults":"[f9] defaults",Green,200);
            }
        }
    }
}
