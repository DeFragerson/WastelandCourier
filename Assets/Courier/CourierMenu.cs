using UnityEngine;
using UnityEngine.InputSystem;
using static Courier.MenuInput;
using static Courier.TerminalDisplay;

namespace Courier
{
    // Drawing and pointer hit tests share the same 1280 x 720 canvas.
    public sealed class CourierMenu
    {
        enum Page { Road, Main, Loading, Pause, Settings, Map, Journal, Console, Dispatch }
        Page page;
        readonly HaulTrial game;
        readonly FootMode foot;
        readonly RouteMap map=new();
        readonly FrontPage front;
        readonly DispatchDesk desk;
        readonly BasinChart chart;
        readonly Dashboard dash;
        readonly JournalPage journal;
        readonly SettingsPage settings;
        readonly FieldConsole console;
        public bool Cheats => console.Enabled;
        readonly TerminalDisplay terminal=new();
        readonly AudioSource keySound, titleRain;
        readonly AudioClip key;
        float nextClick;

        static readonly Rect CloseTabs=new(1110,25,124,40);
        static readonly MenuStrip FieldPages=new(46,25,156,40,dx:166);
        static readonly MenuStrip PauseRows=new(480,294,320,36,dy:45);
        int focus, hoverTab=-1, ignoreWarp;
        bool titleSettings;
        internal bool Previewing=>page==Page.Settings && settings.Preview;
        Vector2 pointer;
        float Scale => Mathf.Min(Screen.width/1280f,Screen.height/720f);
        Vector2 Offset => new((Screen.width-1280*Scale)*.5f,(Screen.height-720*Scale)*.5f);
        public bool Open => page!=Page.Road;
        bool Title => page==Page.Main || page==Page.Loading;
        bool Tabs => page is Page.Map or Page.Journal;
        public bool Inspecting => page==Page.Dispatch && desk.Preview;
        public bool CoversWorld => Title || Tabs || page==Page.Dispatch && !Inspecting;
        bool Dispatch => game.Run && (game.Keys.Pressed(Bind.Dispatch) || game.Keys.Pressed(Bind.Cycle));
        string status;
        string Key(Bind command) => game.Keys.Name(command,HaulTrial.UsingPad);

        public CourierMenu(HaulTrial world,FootMode pedestrian,bool startInWorld,bool cheats)
        {
            game=world;
            foot=pedestrian;
            page=startInWorld?Page.Road:Page.Main;
            if(Title) front=new FrontPage();
            if(!Application.isBatchMode)
            {
                // UI sources run while the world is paused, but still pass
                // through the player's volume control.
                var panel=new GameObject("Terminal audio");
                panel.transform.SetParent(world.transform,false);
                keySound=panel.AddComponent<AudioSource>();
                keySound.ignoreListenerPause=true;
                key=RigSoundBank.Clip("Dispatch key",RigSoundBank.Cue("key"));
                if(Title)
                {
                    titleRain=panel.AddComponent<AudioSource>();
                    titleRain.clip=Resources.Load<AudioClip>("Drizzle");
                    titleRain.ignoreListenerPause=titleRain.loop=true;
                    titleRain.volume=.12f;
                    titleRain.Play();
                }
            }
            if(game.Run)
            {
                desk=new DispatchDesk(game.Run);
                chart=new BasinChart(game.Run);
                dash=new Dashboard(game.Run);
                if(game.Run.Fresh) { page=Page.Dispatch; desk.Enter(false); }
            }
            settings=new SettingsPage(game.Keys);
            console=new FieldConsole(game.Weather.Forecast,cheats);
            var player=game.State.player;
            journal=new JournalPage(game.Journal,player.journalUnlocks) { SelectedId=player.journalSelection };
            player.journalSelection=journal.SelectedId;
        }

        public void Dispose()
        {
            console.Close();
            if(key) Object.Destroy(key);
            front?.Dispose();
            chart?.Dispose();
            terminal.Dispose();
        }

        void Click(bool press)
        {
            if(!keySound || Time.unscaledTime<nextClick) return;
            keySound.pitch=press?.82f:1.08f;
            keySound.PlayOneShot(key,press?.26f:.16f);
            nextClick=Time.unscaledTime+.05f;
        }

        void Change(Page next)
        {
            bool wasOpen=Open, covered=CoversWorld;
            if(next==Page.Settings) titleSettings=page==Page.Main;
            page=next;
            if(titleRain && !Open) titleRain.Stop();
            Click(true);
            // Cursor unlock warps to the screen centre. It shouldn't select a
            // command just as a keyboard or controller user opens a panel.
            ignoreWarp=Time.frameCount+2;
            status="";
            focus=0;
            hoverTab=-1;
            if(page==Page.Settings) settings.Enter();
            if(page==Page.Journal) journal.SelectedId=game.State.player.journalSelection;
            if(page==Page.Map)
            {
                if(chart!=null) chart.Enter();
                else map.Enter();
            }
            if(wasOpen!=Open || covered!=CoversWorld) game.Freeze(Open);
        }

        void Activate()
        {
            if(focus==0) Change(Page.Settings);
            else if(focus==1 && game.Run) status=game.Run.Save()?"record saved":"save failed";
            else if(focus==2)
            {
                game.ReturnToTitle();
                if(game.Run && !game.Run.Saved) status="save failed";
            }
        }

        // Returning true consumes the transition frame as well as the page.
        public bool Tick(Keyboard k,Gamepad pad)
        {
            if(page==Page.Loading) return true;
            if(page==Page.Console)
            {
                if(Pressed(k?.backquoteKey) || Cancel(k,pad) || Pressed(pad?.buttonEast))
                {
                    console.Close();
                    Change(Page.Road);
                }
                else console.Tick(k);
                return true;
            }
            if(!Open)
            {
                if(Pressed(k?.backquoteKey))
                {
                    console.Open(k);
                    Change(Page.Console);
                }
                else if(Cancel(k,pad)) Change(Page.Pause);
                else if(game.Run && (Dispatch || game.Keys.Pressed(Bind.Reset)))
                {
                    if(Dispatch && game.Run.Search()) return true;
                    desk.Enter(!Dispatch);
                    Change(Page.Dispatch);
                }
                else if(game.Keys.Pressed(Bind.Journal)) Change(Page.Journal);
                else if(game.Keys.Pressed(Bind.Map) || Pressed(k?.tabKey)) Change(Page.Map);
                return Open;
            }
            var nav=new MenuInput(k,pad,Scale,Offset,ref pointer,Time.frameCount<=ignoreWarp);
            if(nav.accept || nav.back || nav.click) Click(true);
            else if(!Previewing && !Inspecting && (nav.horizontal!=0 || nav.vertical!=0 ||
                nav.TabStep!=0 || Tabs && (Pressed(k?.rKey) || Pressed(pad?.buttonWest)))) Click(false);
            if(page==Page.Main)
            {
                var chosen=front.Tick(nav);
                if(chosen==FrontPage.Action.Settings) Change(Page.Settings);
                else if(chosen==FrontPage.Action.Practice) Change(Page.Road);
                else if(chosen!=FrontPage.Action.Wait)
                {
                    Change(Page.Loading);
                    game.Begin(chosen==FrontPage.Action.New?null:front.Continue);
                }
                return true;
            }
            if(page==Page.Dispatch)
            {
                bool preview=Inspecting;
                if(desk.Tick(nav,Dispatch)) Change(Page.Road);
                else if(preview!=Inspecting) game.Freeze(true);
                return true;
            }
            if(page==Page.Settings)
            {
                if(settings.Tick(nav))
                {
                    Change(titleSettings?Page.Main:Page.Pause);
                    if(!Records.SaveOptions(HaulTrial.Options))
                    {
                        if(titleSettings) front.SaveError();
                        else status="preferences not saved";
                    }
                }
                return true;
            }
            if(!Title && nav.back) { Change(Page.Road); return true; }
            if(Tabs)
            {
                var other=page==Page.Map?Page.Journal:Page.Map;
                if(nav.moved) hoverTab=FieldPages.Hit(nav.pointer,2);
                if(nav.click && hoverTab>=0) Change(hoverTab==0?Page.Map:Page.Journal);
                else if(nav.click && CloseTabs.Contains(nav.pointer)) Change(Page.Road);
                else if(nav.TabStep!=0) Change(other);
                else if(page==Page.Map && chart!=null && chart.Tick(nav)) return true;
                else if(page==Page.Journal && journal.FilterInput(nav)) ReadJournal();
                else if(!nav.click && game.Keys.Pressed(Bind.Map)) Change(page==Page.Map || HaulTrial.UsingPad?Page.Road:Page.Map);
                else if(!nav.click && game.Keys.Pressed(Bind.Journal)) Change(page==Page.Journal?Page.Road:Page.Journal);
                else if(page==Page.Map && chart==null && map.Tick(nav)) return true;
                else if(nav.horizontal!=0) Change(other);
                else if(page==Page.Journal) ReadJournal();

                void ReadJournal()
                {
                    journal.Tick(nav);
                    game.State.player.journalSelection=journal.SelectedId;
                }
                return true;
            }
            int row=nav.moved?PauseRows.Hit(nav.pointer,3):-1;
            if(row>=0 && (row!=1 || game.Run))
            {
                focus=row;
                if(nav.click) { Activate(); return true; }
            }
            if(nav.vertical!=0 || nav.next)
                focus=game.Run?Cycle(focus,nav.next?1:nav.vertical,3):2-focus;
            if(Pressed(k?.homeKey)) focus=0;
            if(nav.accept) Activate();
            return true;
        }

        void Button(int n,string name)
        {
            var row=PauseRows[n];
            bool selected=n==focus;
            if(selected) Fill(row,Green);
            bool disabled=!game.Run && n==1;
            Color c=selected?Ink:disabled?Dim:Bright;
            if(selected) terminal.Print(row.x+13,row.center.y,16,">",c);
            terminal.Print(row.x+34,row.center.y,16,name,c);
            if(disabled) terminal.Print(row.x,row.center.y,13,"[unavailable]",Dim,row.width-12,TextAnchor.MiddleRight);
            if(selected && Time.unscaledTimeAsDouble%1.12<.68)
                Bar(row.xMax-21,row.center.y-6,8,13,Ink);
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
            Frame(new(451,200,378,320));
            terminal.Print(480,243,21,"paused",Bright);
            Bar(480,268,320,1,Rule);
            Bar(783,235,5,16,Green);
            Bar(793,235,5,16,Green);
            Button(0,"settings");
            Button(1,"save");
            Button(2,game.Run?"save and exit to title":"exit to main menu");
            terminal.Print(480,480,14,status!=""?status:HaulTrial.UsingPad?"[start] resume":"[esc] resume",Dim);
        }

        void FieldTabs()
        {
            for(int i=0;i<2;i++)
            {
                bool active=(i==0)==(page==Page.Map);
                var r=FieldPages[i];
                if(active || hoverTab==i) Fill(r,active?Green:Rule);
                string label=i==0?$"map  [{Key(Bind.Map)}]":$"journal  [{Key(Bind.Journal)}]";
                terminal.Center(r.center.x,r.center.y,label.Length>16?12:16,label,active?Ink:Bright,r.width);
            }
            terminal.Print(398,45,14,page==Page.Map?game.Run?"HUSH BASIN   /   DISTRICT 07":"test world  /  441 m":"field notes",Dim);
            terminal.Print(758,45,14,HaulTrial.UsingPad?"[lb / rb] switch":"[tab] switch",Dim,320,TextAnchor.MiddleRight);
            terminal.Button(CloseTabs,HaulTrial.UsingPad?"[b] close":"[esc] close",CloseTabs.Contains(pointer));
            if(page==Page.Map && chart!=null) chart.Draw(terminal);
            else if(page==Page.Map) map.Draw(terminal,game.driver.vehicleRB.transform,foot.Walking?game.chase.transform:null);
            else journal.Draw(terminal);
        }

        void Interaction()
        {
            if(foot.Hands.OverTruck)
            {
                string text=$"press [{Key(Bind.Vehicle)}] to enter truck";
                terminal.Center(640,408,17,text,Bright,text.Length*11+30);
                return;
            }
            // Aim assistance is deliberately confined to loose objects.
            // The dot lights only when the centre ray can actually pick one up.
            bool canAct=foot.Hands.CanAct;
            int radius=canAct?7:10;
            var c=canAct?Bright:Green;
            for(int y=-1;y<=1;y+=2)
            for(int x=-1;x<=1;x+=2)
            {
                var origin=new Vector2(640+x*radius,360+y*radius);
                float u=origin.x-(x>0?4:1),v=origin.y-(y>0?4:1);
                Bar(u-1,origin.y-2,7,4,Ink);
                Bar(origin.x-2,v-1,4,7,Ink);
                Bar(u,origin.y-1,5,2,c);
                Bar(origin.x-1,v,2,5,c);
            }
            if(canAct)
            {
                Bar(637,357,6,6,Ink);
                Bar(638,358,4,4,Bright);
            }
        }

        public void Draw()
        {
            if(Previewing || game.Run && game.Run.Exposing) return;
            var old=GUI.matrix;
            var color=GUI.color;
            var offset=Open || foot.Walking || game.Run ? Offset : new Vector2(0,Screen.height-720*Scale);
            var scale=Scale;
            var screen=new Rect(0,0,Width,Height);
            var raster=Matrix4x4.Scale(new Vector3((float)Width/Screen.width,(float)Height/Screen.height,1));
            terminal.Begin(!Open);
            try
            {
                if(Open && page!=Page.Console && !Inspecting) Fill(screen,CoversWorld?Ink:new Color32(1,10,5,187));
                GUI.matrix=raster*Matrix4x4.TRS(offset,Quaternion.identity,new Vector3(scale,scale,1));
                if(Title) front.Draw(terminal,page==Page.Loading);
                else if(page==Page.Dispatch) desk.Draw(terminal);
                else if(page==Page.Console) console.Draw(terminal);
                else if(Tabs) FieldTabs();
                else if(page==Page.Settings) settings.Draw(terminal);
                else if(page==Page.Pause) Pause();
                else if(game.Run && game.Run.LookingThroughLens) game.Run.DrawLens(terminal);
                else if(game.Run)
                {
                    dash.Draw(terminal);
                    if(foot.ShowInteraction) Interaction();
                }
                else if(foot.Walking) Interaction();
                else Controls();
                if(Open && !Inspecting)
                {
                    if(page!=Page.Console) GUI.matrix=Matrix4x4.identity;
                    terminal.Scan(page==Page.Console?FieldConsole.Bounds:screen);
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
