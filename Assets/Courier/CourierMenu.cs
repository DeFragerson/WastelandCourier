using UnityEngine;
using UnityEngine.InputSystem;
using static Courier.TerminalDisplay;

namespace Courier
{
    // Drawing and pointer hit tests share the same 1280 x 720 canvas.
    public sealed class CourierMenu
    {
        enum Page { Road, Main, Pause, Settings, Map, Journal, Console }
        Page page;
        readonly HaulTrial game;
        readonly FootMode foot;
        readonly RouteMap map=new();
        readonly JournalPage journal;
        readonly SettingsPage settings;
        readonly FieldConsole console;
        public bool Cheats => console.Enabled;
        readonly TerminalDisplay terminal=new();

        static readonly Rect CloseTabs=new(1110,25,124,40);
        int focus, hoverTab=-1;
        Vector2 pointer;
        float Scale => Mathf.Min(Screen.width/1280f,Screen.height/720f);
        Vector2 Offset => new((Screen.width-1280*Scale)*.5f,(Screen.height-720*Scale)*.5f);
        public bool Open => page!=Page.Road;
        bool Title => page==Page.Main;
        bool Tabs => page==Page.Map || page==Page.Journal;
        public bool CoversWorld => Title || Tabs;
        string Key(Bind command) => game.Keys.Name(command,HaulTrial.UsingPad);

        public CourierMenu(HaulTrial world,FootMode pedestrian,bool startInWorld,bool cheats)
        {
            game=world;
            foot=pedestrian;
            page=startInWorld?Page.Road:Page.Main;
            settings=new SettingsPage(game.Keys);
            console=new FieldConsole(game.Weather.Forecast,cheats);
            journal=new JournalPage(game.Journal,game.State.player.journalUnlocks)
                { SelectedId=game.State.player.journalSelection };
            game.State.player.journalSelection=journal.SelectedId;
        }

        public void Dispose()
        {
            console.Close();
            terminal.Dispose();
        }

        void Change(Page next)
        {
            bool wasOpen=Open;
            page=next;
            focus=0;
            hoverTab=-1;
            if(page==Page.Settings) settings.Enter();
            if(page==Page.Map) map.Enter();
            if(wasOpen!=Open) game.Freeze(Open);
        }

        Rect Row(int n) => Title ? new Rect(526,418+46*n,228,36) : new Rect(480,294+45*n,320,36);
        static Rect Tab(int n) => new(46+166*n,25,156,40);

        void Activate()
        {
            if(Title)
            {
                if(focus==0) Change(Page.Road);
                else
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.ExitPlaymode();
#else
                    Application.Quit();
#endif
                }
            }
            else if(focus==0) Change(Page.Settings);
            else if(focus==2) game.ReturnToTitle();
        }

        // Returning true consumes the transition frame as well as the page.
        public bool Tick(Keyboard k,Gamepad pad)
        {
            if(page==Page.Console)
            {
                if((k!=null && (k.backquoteKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)) ||
                   (pad!=null && (pad.startButton.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame)))
                {
                    console.Close();
                    Change(Page.Road);
                }
                else console.Tick(k);
                return true;
            }
            if(!Open)
            {
                if(k!=null && k.backquoteKey.wasPressedThisFrame)
                {
                    console.Open(k);
                    Change(Page.Console);
                }
                else if((k!=null && k.escapeKey.wasPressedThisFrame) || (pad!=null && pad.startButton.wasPressedThisFrame))
                    Change(Page.Pause);
                else if(game.Keys.Pressed(Bind.Journal)) Change(Page.Journal);
                else if(game.Keys.Pressed(Bind.Map) || (k!=null && k.tabKey.wasPressedThisFrame)) Change(Page.Map);
                return Open;
            }
            var nav=new MenuInput(k,pad,Scale,Offset,ref pointer);
            if(page==Page.Settings)
            {
                if(settings.Tick(nav)) Change(Page.Pause);
                return true;
            }
            if(!Title && nav.back) { Change(Page.Road); return true; }
            if(Tabs)
            {
                if(nav.moved)
                {
                    hoverTab=Tab(0).Contains(nav.pointer)?0:Tab(1).Contains(nav.pointer)?1:-1;
                    if(nav.click && hoverTab>=0) { Change(hoverTab==0?Page.Map:Page.Journal); return true; }
                    if(nav.click && CloseTabs.Contains(nav.pointer)) { Change(Page.Road); return true; }
                }
                bool shoulder=pad!=null && (pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame);
                if(nav.next || shoulder) Change(page==Page.Map?Page.Journal:Page.Map);
                else if(!nav.click && game.Keys.Pressed(Bind.Map)) Change(page==Page.Map || HaulTrial.UsingPad?Page.Road:Page.Map);
                else if(!nav.click && game.Keys.Pressed(Bind.Journal)) Change(page==Page.Journal?Page.Road:Page.Journal);
                else if(page==Page.Map && map.Tick(nav)) return true;
                else if(nav.horizontal!=0) Change(page==Page.Map?Page.Journal:Page.Map);
                else if(page==Page.Journal)
                {
                    journal.Tick(nav);
                    game.State.player.journalSelection=journal.SelectedId;
                }
                return true;
            }
            if(nav.moved)
            {
                for(int i=0;i<(Title?2:3);i++)
                {
                    if(!Title && i==1 || !Row(i).Contains(nav.pointer)) continue;
                    focus=i;
                    if(nav.click) { Activate(); return true; }
                }
            }
            if(nav.up || nav.down || nav.next) focus=focus==0?(Title?1:2):0;
            if(nav.accept) Activate();
            return true;
        }

        void Button(int n,string name)
        {
            var row=Row(n);
            bool selected=n==focus;
            if(selected) Fill(row,Green);
            bool disabled=page==Page.Pause && n==1;
            Color c=selected?Ink:disabled?Dim:Bright;
            if(selected) terminal.Print(row.x+13,row.center.y,16,">",c);
            if(Title) terminal.Center(row.center.x,row.center.y,16,name,c,row.width);
            else terminal.Print(row.x+34,row.center.y,16,name,c);
            if(disabled) terminal.Print(row.x,row.center.y,13,"[unavailable]",Dim,row.width-12,TextAnchor.MiddleRight);
            if(selected && Time.unscaledTimeAsDouble%1.12<.68)
                Fill(new Rect(row.xMax-21,row.center.y-6,8,13),Ink);
        }

        void Controls()
        {
            void Pair(float y,string a,string label,string b,string other)
            {
                terminal.Print(36,y,Mathf.Clamp(227/a.Length,10,17),a,Green,139);
                terminal.Print(182,y,17,label,Bright);
                terminal.Print(297,y,Mathf.Clamp(211/b.Length,10,17),b,Green,130);
                terminal.Print(433,y,17,other,Bright);
            }
            string Duo(Bind a,Bind b)=>Key(a)+" / "+Key(b);
            bool pad=HaulTrial.UsingPad;
            Pair(578,Duo(Bind.Gas,Bind.Brake),"pedals",pad?"ls":Duo(Bind.Left,Bind.Right),"steer");
            Pair(603,Duo(Bind.Downshift,Bind.Upshift),"gears",Key(Bind.Handbrake),"handbrake");
            Pair(628,Key(Bind.Vehicle),"get out",Key(Bind.Map),"map");
            Pair(653,pad?Key(Bind.Cycle):Key(Bind.Empty)+" "+Key(Bind.Single)+" "+Key(Bind.Stack),"load",Key(Bind.Journal),"journal");
            Pair(678,Key(Bind.Reset),"restart",pad?"start":"esc","menu");
        }

        void Pause()
        {
            Fill(new Rect(451,200,378,320),Rule);
            Fill(new Rect(452,201,376,318),Ink);
            terminal.Print(480,243,21,"paused",Bright);
            Fill(new Rect(480,268,320,1),Rule);
            Fill(new Rect(783,235,5,16),Green);
            Fill(new Rect(793,235,5,16),Green);
            Button(0,"settings");
            Button(1,"save");
            Button(2,"exit to main menu");
            terminal.Print(480,480,14,HaulTrial.UsingPad?"[start] resume":"[esc] resume",Dim);
        }

        void FieldTabs()
        {
            for(int i=0;i<2;i++)
            {
                bool active=(i==0)==(page==Page.Map);
                var r=Tab(i);
                if(active || hoverTab==i) Fill(r,active?Green:Rule);
                string title=i==0?"map":"journal";
                string shortcut=Key(i==0?Bind.Map:Bind.Journal);
                string label=title+"  ["+shortcut+"]";
                terminal.Center(r.center.x,r.center.y,label.Length>16?12:16,label,active?Ink:Bright,r.width);
            }
            terminal.Print(398,45,14,page==Page.Map?"test world  /  441 m":"field notes",Dim);
            terminal.Print(758,45,14,HaulTrial.UsingPad?"[lb / rb] switch":"[tab] switch",Dim,320,TextAnchor.MiddleRight);
            if(CloseTabs.Contains(pointer)) Fill(CloseTabs,Rule);
            terminal.Center(CloseTabs.center.x,45,14,HaulTrial.UsingPad?"[b] close":"[esc] close",Green,124);
            if(page==Page.Map) map.Draw(terminal,game.driver.vehicleRB.transform,foot.Walking?game.chase.transform:null);
            else journal.Draw(terminal);
        }

        void Interaction()
        {
            if(foot.Hands.OverTruck)
            {
                string text="press ["+Key(Bind.Vehicle)+"] to enter truck";
                float width=text.Length*11+30;
                terminal.Center(640,408,17,text,Bright,width);
                return;
            }
            // Aim assistance is deliberately confined to loose objects.
            // The dot lights only when the centre ray can actually pick one up.
            int radius=foot.Hands.CanAct?7:10;
            for(int y=-1;y<=1;y+=2)
            for(int x=-1;x<=1;x+=2)
            {
                var origin=new Vector2(640+x*radius,360+y*radius);
                var c=foot.Hands.CanAct?Bright:Green;
                float u=origin.x-(x>0?4:1),v=origin.y-(y>0?4:1);
                Fill(new Rect(u-1,origin.y-2,7,4),Ink);
                Fill(new Rect(origin.x-2,v-1,4,7),Ink);
                Fill(new Rect(u,origin.y-1,5,2),c);
                Fill(new Rect(origin.x-1,v,2,5),c);
            }
            if(foot.Hands.CanAct)
            {
                Fill(new Rect(637,357,6,6),Ink);
                Fill(new Rect(638,358,4,4),Bright);
            }
        }

        public void Draw()
        {
            if(page==Page.Settings && settings.Preview) return;
            var old=GUI.matrix;
            var color=GUI.color;
            var offset=Open || foot.Walking ? Offset : new Vector2(0,Screen.height-720*Scale);
            var scale=Scale;
            var screen=new Rect(0,0,Width,Height);
            var raster=Matrix4x4.Scale(new Vector3((float)Width/Screen.width,(float)Height/Screen.height,1));
            terminal.Begin(!Open);
            try
            {
                if(Open && page!=Page.Console) Fill(screen,CoversWorld?Ink:new Color32(1,10,5,187));
                GUI.matrix=raster *
                    Matrix4x4.TRS(offset,Quaternion.identity,new Vector3(scale,scale,1));
                if(Title)
                {
                    terminal.Logo();
                    Button(0,"test world");
                    Button(1,"exit");
                }
                else if(page==Page.Console) console.Draw(terminal);
                else if(Tabs) FieldTabs();
                else if(page==Page.Settings) settings.Draw(terminal);
                else if(page==Page.Pause) Pause();
                else if(foot.Walking) Interaction();
                else Controls();
                if(page==Page.Console) terminal.Scan(new Rect(46,34,1188,297));
                else if(Open)
                {
                    GUI.matrix=Matrix4x4.identity;
                    terminal.Scan(screen);
                }
            }
            finally
            {
                terminal.End(old);
                GUI.color=color;
            }
        }
    }
}
