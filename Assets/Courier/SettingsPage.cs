using System.Collections.Generic;
using UnityEngine;
using static Courier.TerminalDisplay;

namespace Courier
{
    public sealed class SettingsPage
    {
        enum Row { Volume, Look, Pixels, Dither, Post, Display, Resolution, Sync, Fps, Remap }
        static readonly string[] Names={"volume","look sensitivity","pixelation","dithering","post processing",
            "display mode","resolution","v-sync","frame limit","remap controls"};
        static readonly string[] Modes={"windowed","fullscreen","windowed fullscreen"};
        static readonly int[] FrameRates={-1,30,60,90,120,144,165,240};
        static readonly Rect Back=new(846,76,132,34);
        static Rect Line(int i) => new(304,138+44*i,672,38);
        static Rect Level(int n) => new(732+62*n,Line((int)Row.Dither).y+4,53,30);
        readonly List<Vector2Int> sizes=new();
        readonly BindingPage bindings;
        CourierOptions Options => HaulTrial.Options;
        int focus, dragging=-1;
        bool editing, overBack;
        Vector2Int desktop;
        public bool Preview { get; private set; }
        bool Visual => (Row)focus is Row.Pixels or Row.Dither or Row.Post;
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
            var info=Screen.mainWindowDisplayInfo;
            desktop=new Vector2Int(info.width,info.height);
            if(desktop.x<1 || desktop.y<1)
                desktop=new Vector2Int(Screen.currentResolution.width,Screen.currentResolution.height);
            if(Options.windowMode==WindowMode.Windowed)
            {
                Options.width=Screen.width;
                Options.height=Screen.height;
            }
            sizes.Clear();
            void Add(Vector2Int size)
            {
                if(!sizes.Contains(size) && size.x>0 && size.y>0) sizes.Add(size);
            }
            foreach(int w in new[]{960,1280,1366,1440,1600,1920,2560,3200,3840})
                if(w<=desktop.x && w*9/16<=desktop.y) Add(new Vector2Int(w,Mathf.RoundToInt(w*9/16f)));
            foreach(var r in Screen.resolutions)
                if(r.width>=960 && r.height>=540 && r.width<=desktop.x && r.height<=desktop.y)
                    Add(new Vector2Int(r.width,r.height));
            Add(desktop);
            Add(new Vector2Int(Options.width,Options.height));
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

        static int Cycle(int n,int delta,int count) => (n+delta+count)%count;
        void Adjust(int delta)
        {
            if(!Enabled((Row)focus)) return;
            switch((Row)focus)
            {
                case Row.Volume:
                case Row.Look: Set(focus,Value(focus)+delta*.05f); break;
                case Row.Dither: Options.dithering=Cycle(Options.dithering,delta,4); break;
                case Row.Post: Options.postProcessing=!Options.postProcessing; break;
                case Row.Display:
                    Options.windowMode=(WindowMode)Cycle((int)Options.windowMode,delta,Modes.Length);
                    Options.SetDisplay();
                    break;
                case Row.Resolution:
                    int index=sizes.IndexOf(new Vector2Int(Options.width,Options.height));
                    var target=sizes[Cycle(index,delta,sizes.Count)];
                    Options.width=target.x; Options.height=target.y;
                    Options.SetDisplay();
                    break;
                case Row.Pixels:
                    Options.pixelHeight=PixelGrid.Step(Screen.width,Screen.height,Options.pixelHeight,delta);
                    break;
                case Row.Sync:
                    Options.vsync=!Options.vsync;
                    Options.ApplyGraphics(true);
                    break;
                case Row.Fps:
                    int n=System.Array.IndexOf(FrameRates,Options.frameLimit);
                    Options.frameLimit=FrameRates[Cycle(n,delta,FrameRates.Length)];
                    Options.ApplyGraphics(true);
                    break;
                case Row.Remap: editing=true; bindings.Enter(); break;
            }
        }

        public bool Tick(MenuInput nav)
        {
            Preview=!editing && Visual && ((nav.keyboard?.shiftKey.isPressed??false) ||
                (nav.pad?.leftTrigger.isPressed??false));
            if(Preview)
            {
                if(nav.back) { Preview=false; return true; }
                if(nav.horizontal!=0) Adjust(nav.horizontal);
                else if(nav.scroll!=0) Adjust(nav.scroll>0?1:-1);
                return false;
            }
            if(editing)
            {
                if(bindings.Tick(nav)) editing=false;
                return false;
            }
            overBack=Back.Contains(nav.pointer);
            if(nav.back || (overBack && nav.click)) return true;
            if(!nav.held) dragging=-1;
            if(dragging>=0)
            {
                Set(dragging,(nav.pointer.x-714)/234);
                return false;
            }
            if(nav.moved || nav.scroll!=0)
            {
                for(int i=0;i<Names.Length;i++)
                {
                    if(!Line(i).Contains(nav.pointer)) continue;
                    focus=i;
                    if(!nav.click || !Enabled((Row)i)) break;
                    if(i<=1)
                    {
                        if(nav.pointer.x>=694)
                        {
                            dragging=i;
                            Set(i,(nav.pointer.x-714)/234);
                        }
                    }
                    else if(i==(int)Row.Dither)
                    {
                        for(int n=0;n<4;n++)
                            if(Level(n).Contains(nav.pointer)) { Options.dithering=n; return false; }
                    }
                    else Adjust(nav.pointer.x>=675 && nav.pointer.x<761 ? -1:1);
                    return false;
                }
            }
            if(nav.vertical!=0 || nav.next)
            {
                int delta=nav.next?1:nav.vertical;
                do focus=Cycle(focus,delta,Names.Length); while(!Enabled((Row)focus));
            }
            if(nav.horizontal!=0 && (Row)focus!=Row.Remap) Adjust(nav.horizontal);
            else if(nav.scroll!=0 && (Row)focus!=Row.Remap) Adjust(nav.scroll>0?1:-1);
            else if(nav.accept) Adjust(1);
            return false;
        }

        string Choice(Row row) => row switch {
            Row.Post=>Options.postProcessing?"on":"off",
            Row.Display=>Modes[(int)Options.windowMode],
            Row.Resolution=>Options.windowMode==WindowMode.Borderless ? $"{desktop.x} x {desktop.y}" : $"{Options.width} x {Options.height}",
            Row.Pixels=>PixelLabel(),
            Row.Sync=>Options.vsync?"on":"off",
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
            _=>HaulTrial.UsingPad?"[d-pad] adjust    [a] select":"[left / right] adjust    [enter] select"
        };

        public void Draw(TerminalDisplay t)
        {
            if(editing) { bindings.Draw(t); return; }
            Fill(new Rect(273,52,734,616),Rule);
            Fill(new Rect(274,53,732,614),Ink);
            t.Print(305,93,22,"settings",Bright);
            if(overBack) Fill(Back,Rule);
            t.Center(Back.center.x,Back.center.y,14,HaulTrial.UsingPad?"[b] back":"[esc] back",Green,132);
            Fill(new Rect(304,122,672,1),Rule);
            for(int i=0;i<Names.Length;i++)
            {
                var row=Line(i);
                var id=(Row)i;
                bool active=focus==i;
                bool enabled=Enabled(id);
                Color c=enabled ? (active?Bright:Green) : Dim;
                float y=row.center.y;
                if(active)
                {
                    Fill(row,new Color32(14,50,29,255));
                    t.Print(317,y,16,">",c);
                }
                t.Print(340,y,16,Names[i],c);
                if(i<=1)
                {
                    float v=Value(i);
                    var num=i==0?$"{Mathf.RoundToInt(v*100)}%":$"{Options.lookSensitivity:0.00}x";
                    t.Print(568,y,15,num,c,120,TextAnchor.MiddleRight);
                    for(int n=0;n<39;n++)
                        Fill(new Rect(714+6*n,y-5,4,10),(n+.5f)/39<=v?c:Rule);
                    Fill(new Rect(713+234*v,y-8,3,16),Bright);
                }
                else if(id==Row.Dither)
                {
                    for(int n=0;n<4;n++)
                    {
                        var r=Level(n);
                        bool chosen=Options.dithering==n;
                        Fill(r,chosen?Green:Rule);
                        if(!chosen) Fill(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),Ink);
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
            Fill(new Rect(304,596,672,1),Rule);
            t.Print(306,628,14,Hint(),Dim,670);
        }
    }
}
