using System.Collections.Generic;
using UnityEngine;
using static Courier.MenuInput;
using static Courier.TerminalDisplay;

namespace Courier
{
    public sealed class SettingsPage
    {
        enum Row { Volume, Look, Pixels, Dither, Post, Display, Resolution, Sync, Fps, Readout, Lightning, Camera, Remap }
        static readonly string[] Names={"volume","look sensitivity","pixelation","dithering","post processing",
            "display mode","resolution","v-sync","frame limit","road display","storm flashes","chase camera","remap controls"};
        static readonly string[] Cameras={"road","wide","close"};
        static readonly string[] Readouts={"adaptive","full","minimal","hidden"};
        static readonly string[] Modes={"windowed","fullscreen","windowed fullscreen"};
        static readonly int[] FrameRates={-1,30,60,90,120,144,165,240};
        static readonly Rect Back=new(846,76,132,34);
        static readonly MenuStrip Lines=new(304,133,672,34,dy:35);
        static readonly MenuStrip Levels=new(732,Lines[(int)Row.Dither].y+4,53,30,dx:62);
        const int SliderX=714, SliderWidth=234;
        readonly List<Vector2Int> sizes=new();
        readonly BindingPage bindings;
        CourierOptions Options => HaulTrial.Options;
        int focus, dragging=-1;
        bool editing, overBack;
        Vector2Int desktop;
        public bool Preview { get; private set; }
        bool Visual => (Row)focus is Row.Pixels or Row.Dither or Row.Post or Row.Camera;
        string PixelLabel()
        {
            var size=PixelGrid.Size(Screen.width,Screen.height,Options.pixelHeight);
            return size.y==Screen.height?"native":$"{size.x} x {size.y}";
        }

        public SettingsPage(CourierBindings keys) => bindings=new BindingPage(keys);
        public void Enter()
        {
            focus=0;
            Preview=editing=overBack=false;
            dragging=-1;
            // A headless player has no native window or display to query.
            if(Application.isBatchMode)
            {
                desktop=new Vector2Int(Screen.width,Screen.height);
                sizes.Clear();
                sizes.Add(desktop);
                return;
            }
            var info=Screen.mainWindowDisplayInfo;
            desktop=new Vector2Int(info.width,info.height);
            if(desktop.x<1 || desktop.y<1)
                desktop=new Vector2Int(Screen.currentResolution.width,Screen.currentResolution.height);
            if(Options.windowMode==WindowMode.Windowed) (Options.width,Options.height)=(Screen.width,Screen.height);
            sizes.Clear();
            void Add(Vector2Int size)
            {
                if(!sizes.Contains(size) && size.x>0 && size.y>0) sizes.Add(size);
            }
            foreach(int w in new[]{960,1280,1366,1440,1600,1920,2560,3200,3840})
                if(w<=desktop.x && w*9/16<=desktop.y) Add(new(w,Mathf.RoundToInt(w*9/16f)));
            foreach(var r in Screen.resolutions)
                if(r.width>=960 && r.height>=540 && r.width<=desktop.x && r.height<=desktop.y)
                    Add(new(r.width,r.height));
            Add(desktop);
            Add(new(Options.width,Options.height));
            sizes.Sort((a,b)=>a.x!=b.x?a.x.CompareTo(b.x):a.y.CompareTo(b.y));
        }

        bool Enabled(Row row) => row switch {
            Row.Pixels=>Screen.width>456 && Screen.height>256,
            Row.Resolution=>Options.windowMode!=WindowMode.Borderless && sizes.Count>1,
            Row.Fps=>!Options.vsync,
            _=>true
        };

        float Value(int i) => i==0?Options.volume:(Options.lookSensitivity-.25f)/1.5f;
        void Set(int i,float v)
        {
            v=Mathf.Round(Mathf.Clamp01(v)*100)/100;
            if(i==0) AudioListener.volume=Options.volume=v;
            else Options.lookSensitivity=.25f+v*1.5f;
        }

        void Adjust(int delta)
        {
            if(!Enabled((Row)focus)) return;
            switch((Row)focus)
            {
                case Row.Volume or Row.Look: Set(focus,Value(focus)+delta*.05f); break;
                case Row.Dither: Options.dithering=Cycle(Options.dithering,delta,4); break;
                case Row.Post: Options.postProcessing=!Options.postProcessing; break;
                case Row.Display:
                    Options.windowMode=(WindowMode)Cycle((int)Options.windowMode,delta,Modes.Length);
                    Options.SetDisplay();
                    break;
                case Row.Resolution:
                    int index=sizes.IndexOf(new(Options.width,Options.height));
                    var target=sizes[Cycle(index,delta,sizes.Count)];
                    (Options.width,Options.height)=(target.x,target.y);
                    Options.SetDisplay();
                    break;
                case Row.Pixels:
                    Options.pixelHeight=PixelGrid.Step(Screen.width,Screen.height,Options.pixelHeight,delta);
                    break;
                case Row.Sync: Options.vsync=!Options.vsync; Options.ApplyGraphics(true); break;
                case Row.Fps:
                    int n=System.Array.IndexOf(FrameRates,Options.frameLimit);
                    Options.frameLimit=FrameRates[Cycle(n,delta,FrameRates.Length)];
                    Options.ApplyGraphics(true);
                    break;
                case Row.Remap: editing=true; bindings.Enter(); break;
                case Row.Readout: Options.readout=Cycle(Options.readout,delta,Readouts.Length); break;
                case Row.Lightning: Options.noFlashes=!Options.noFlashes; break;
                case Row.Camera: Options.roadView=Cycle(Options.roadView,delta,Cameras.Length); break;
            }
        }

        public bool Tick(MenuInput nav)
        {
            if(editing) { editing=!bindings.Tick(nav); return false; }
            int adjust=nav.horizontal!=0?nav.horizontal:nav.scroll>0?1:nav.scroll<0?-1:0;
            Preview=Visual && (nav.keyboard?.shiftKey.isPressed==true || nav.pad?.leftTrigger.isPressed==true);
            if(Preview)
            {
                if(nav.back) { Preview=false; return true; }
                if(adjust!=0) Adjust(adjust);
                return false;
            }
            overBack=Back.Contains(nav.pointer);
            if(nav.back || (overBack && nav.click)) return true;
            if(!nav.held) dragging=-1;
            float slider=(nav.pointer.x-SliderX)/SliderWidth;
            if(dragging>=0) { Set(dragging,slider); return false; }
            int hit=nav.moved || nav.scroll!=0 ? Lines.Hit(nav.pointer,Names.Length) : -1;
            if(hit>=0) focus=hit;
            if(hit>=0 && nav.click && Enabled((Row)hit))
            {
                if(hit<=1)
                {
                    if(nav.pointer.x>=SliderX-20) { dragging=hit; Set(hit,slider); }
                }
                else if((Row)hit==Row.Dither)
                {
                    int level=Levels.Hit(nav.pointer,4);
                    if(level>=0) Options.dithering=level;
                }
                else Adjust(nav.pointer.x>=675 && nav.pointer.x<761 ? -1:1);
                return false;
            }
            if(nav.vertical!=0 || nav.next)
            {
                int delta=nav.next?1:nav.vertical;
                do focus=Cycle(focus,delta,Names.Length); while(!Enabled((Row)focus));
            }
            if(adjust!=0 && (Row)focus!=Row.Remap) Adjust(adjust);
            else if(nav.accept) Adjust(1);
            return false;
        }

        string Choice(Row row) => row switch {
            Row.Post=>Options.postProcessing?"on":"off",
            Row.Display=>Modes[(int)Options.windowMode],
            Row.Resolution=>Options.windowMode==WindowMode.Borderless ? $"{desktop.x} x {desktop.y}" : $"{Options.width} x {Options.height}",
            Row.Pixels=>PixelLabel(),
            Row.Sync=>Options.vsync?"on":"off",
            Row.Readout=>Readouts[Options.readout],
            Row.Camera=>Cameras[Options.roadView],
            Row.Lightning=>Options.noFlashes?"off":"on",
            Row.Fps=>Options.vsync?"display sync":Options.frameLimit<=0?"unlimited":$"{Options.frameLimit} fps",
            _=>""
        };

        string PreviewKey => HaulTrial.UsingPad?"   hold [lt] to preview":"   hold [shift] to preview";
        string Hint() => (Row)focus switch {
            Row.Pixels=>"3d view only    [< / >] adjust"+PreviewKey,
            Row.Post=>"colour ramps, haze and soft edges"+PreviewKey,
            Row.Dither=>"0 off   1 fine   2 standard   3 coarse"+PreviewKey,
            Row.Display or Row.Resolution when Application.isEditor=>"window changes apply in the standalone player",
            Row.Display or Row.Resolution when Options.windowMode==WindowMode.Borderless=>"borderless at the desktop's native resolution",
            Row.Display when Options.windowMode==WindowMode.Fullscreen=>"fills the screen at the selected resolution",
            Row.Fps when Options.vsync=>"turn off v-sync to select a frame limit",
            Row.Remap=>"change keys, mouse buttons and gamepad buttons",
            Row.Readout=>"campaign instruments, directions and radio alerts",
            Row.Lightning=>"turn off to remove lightning flashes in the basin",
            Row.Camera=>"campaign chase view while seated"+PreviewKey,
            _=>HaulTrial.UsingPad?"[d-pad] adjust    [a] select":"[left / right] adjust    [enter] select"
        };

        public void Draw(TerminalDisplay t)
        {
            if(editing) { bindings.Draw(t); return; }
            Frame(new(273,52,734,616));
            t.Print(305,93,22,"settings",Bright);
            t.Button(Back,BackLabel,overBack);
            Bar(304,122,672,1,Rule);
            for(int i=0;i<Names.Length;i++)
            {
                var row=Lines[i];
                var id=(Row)i;
                bool active=focus==i;
                bool enabled=Enabled(id);
                Color c=enabled ? (active?Bright:Green) : Dim;
                float y=row.center.y;
                if(active)
                {
                    Fill(row,Highlight);
                    t.Print(317,y,16,">",c);
                }
                t.Print(340,y,16,Names[i],c);
                if(i<=1)
                {
                    float v=Value(i);
                    var num=i==0?$"{Mathf.RoundToInt(v*100)}%":$"{Options.lookSensitivity:0.00}x";
                    t.Print(568,y,15,num,c,120,TextAnchor.MiddleRight);
                    for(int n=0;n<39;n++)
                        Bar(SliderX+6*n,y-5,4,10,(n+.5f)/39<=v?c:Rule);
                    Bar(SliderX-1+SliderWidth*v,y-8,3,16,Bright);
                }
                else if(id==Row.Dither)
                {
                    for(int n=0;n<4;n++)
                    {
                        var r=Levels[n];
                        bool chosen=Options.dithering==n;
                        if(chosen) Fill(r,Green);
                        else Frame(r);
                        t.Center(r.center.x,y,15,n.ToString(),chosen?Ink:c,46);
                    }
                }
                else if(id==Row.Remap) t.Print(920,y,16,"->",c);
                else
                {
                    if(enabled) { t.Center(708,y,18,"<",c,36); t.Center(948,y,18,">",c,36); }
                    t.Center(828,y,15,Choice(id),c,211);
                }
            }
            Bar(304,596,672,1,Rule);
            t.Print(306,628,14,Hint(),Dim,670);
        }
    }
}
