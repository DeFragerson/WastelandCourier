using UnityEngine;

namespace Courier
{
    // Only the terminal surfaces get scanlines. Both patterns keep rolling
    // with simulation time stopped, including on the map and settings pages.
    public sealed class TerminalDisplay
    {
        public static readonly Color Ink = new Color32(4,14,9,255);
        public static readonly Color Bright = new Color32(113,255,148,255);
        public static readonly Color Green = new Color32(88,227,126,255);
        public static readonly Color Dim = new Color32(103,172,121,255);
        public static readonly Color Rule = new Color32(44,106,65,255);
        public static readonly Color Amber = new Color32(255,197,91,255);
        public static readonly Color Paper = new Color32(224,232,202,255);
        public static readonly Color Alarm = new Color32(255,121,89,255);
        internal static readonly Color Highlight = new Color32(14,50,29,255);
        internal static string BackLabel => HaulTrial.UsingPad?"[b] back":"[esc] back";

        public readonly Font Font=Resources.Load<Font>("LiberationMono-Regular");
        readonly Texture2D lines=Texture(1,32);
        readonly Texture2D sweep=Texture(1,256);
        GUIStyle style;
        readonly Font strong=Resources.Load<Font>("LiberationMono-Bold");
        public const int Width=840, Height=450;
        readonly Material ink=UnityEngine.Rendering.CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("Terminal"));
        RenderTexture previous;
        bool hud;
        readonly RenderTexture display=Target("Terminal",RenderTextureReadWrite.Default);
        readonly RenderTexture printed=Target("Terminal ink",RenderTextureReadWrite.Linear);

        static RenderTexture Target(string label,RenderTextureReadWrite mode) =>
            new(Width,Height,0,RenderTextureFormat.ARGB32,mode)
            { name=label, filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.DontSave };

        public void Begin(bool inWorld)
        {
            hud=inWorld;
            previous=RenderTexture.active;
            RenderTexture.active=display;
            // IMGUI caches its projection. Refresh it at each target switch.
            GUI.matrix=Matrix4x4.identity;
            GL.Clear(false,true,Color.clear);
        }

        public void End(Matrix4x4 original)
        {
            int level=HaulTrial.Options.dithering;
            if(level>0)
            {
                ink.SetFloat("_DitherLevel",level);
                Graphics.Blit(display,printed,ink);
            }
            RenderTexture.active=previous;
            GUI.matrix=original;
            GUI.color=Color.white;
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),level>0?printed:display);
        }

        static Texture2D Texture(int w,int h) => new(w,h,TextureFormat.RGBA32,false)
            { wrapMode=TextureWrapMode.Repeat, filterMode=FilterMode.Bilinear, hideFlags=HideFlags.DontSave };

        public TerminalDisplay()
        {
            for(int y=0;y<lines.height;y++)
            {
                float t=(y+.5f)/lines.height;
                var weight=Mathf.Pow(.5f+.5f*Mathf.Cos(2*Mathf.PI*t),2);
                lines.SetPixel(0,y,new Color(0,.013f,0,.205f*weight));
            }
            lines.Apply(false,true);
            for(int y=0;y<sweep.height;y++)
            {
                float d=(y+.5f)/sweep.height-.5f;
                float band=.023f*Mathf.Exp(-190*d*d)+.018f*Mathf.Exp(-15000*d*d);
                sweep.SetPixel(0,y,new Color(.27f,.95f,.43f,band));
            }
            sweep.Apply(false,true);

        }

        public void Dispose()
        {
            Object.Destroy(display);
            Object.Destroy(printed);
            UnityEngine.Rendering.CoreUtils.Destroy(ink);
            Object.Destroy(lines);
            Object.Destroy(sweep);
        }

        public static void Fill(Rect r,Color c,Texture texture=null)
        {
            GUI.color=c;
            GUI.DrawTexture(r,texture?texture:Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        internal static void Bar(float x,float y,float w,float h,Color c) => Fill(new Rect(x,y,w,h),c);

        internal static void Frame(Rect r)
        {
            Fill(r,Rule);
            Bar(r.x+1,r.y+1,r.width-2,r.height-2,Ink);
        }

        internal void Button(Rect r,string caption,bool hover)
        {
            if(hover) Fill(r,Rule);
            Center(r.center.x,r.center.y,14,caption,Green,r.width);
        }

        // IMGUI linearizes label colors again in a linear project.
        internal static Color TextColor(Color c) => QualitySettings.activeColorSpace==ColorSpace.Linear ? c.gamma : c;

        public void Print(float x,float y,int size,string caption,Color c,float width=400,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            style ??= new GUIStyle(GUI.skin.label)
                { font=Font, padding=new RectOffset(), wordWrap=false, clipping=TextClipping.Clip, richText=false };
            style.font=hud ? strong : Font;
            style.fontSize=size;
            style.alignment=anchor;
            if(hud)
            {
                style.normal.textColor=Ink;
                GUI.Label(new Rect(x+1.6f,y-size+1.6f,width,2*size),caption,style);
                GUI.Label(new Rect(x-1.6f,y-size+1.6f,width,2*size),caption,style);
                GUI.Label(new Rect(x,y-size-1.6f,width,2*size),caption,style);
                c=Color.Lerp(c,Color.white,.32f);
            }
            style.normal.textColor=TextColor(c);
            GUI.Label(new Rect(x,y-size,width,2*size),caption,style);
        }

        public void Center(float x,float y,int size,string caption,Color c,float width=400)
            => Print(x-width/2,y,size,caption,c,width,TextAnchor.MiddleCenter);

        internal float Text(float x,float y,int size,string value,int columns,Color color,int spacing=24)
        {
            if(string.IsNullOrEmpty(value)) return y;
            for(int start=0;start<value.Length;)
            {
                int end=Mathf.Min(start+columns,value.Length);
                int line=value.IndexOf('\n',start,end-start);
                if(line>=0) end=line;
                else if(end<value.Length && value[end]!=' ' && value[end]!='\n')
                {
                    int space=value.LastIndexOf(' ',end,end-start);
                    if(space>start) end=space;
                }
                Print(x,y,size,value.Substring(start,end-start),color,columns*size*.66f+5);
                start=end;
                if(start<value.Length && (value[start]==' ' || value[start]=='\n')) start++;
                y+=spacing;
            }
            return y;
        }

        internal static void Line(Vector2 a,Vector2 b,float weight,Color color)
        {
            var delta=b-a;
            var old=GUI.matrix;
            GUI.matrix=old*Matrix4x4.TRS(a,Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg),Vector3.one);
            Bar(0,-weight*.5f,delta.magnitude,weight,color);
            GUI.matrix=old;
        }


        public void Scan(Rect area)
        {
            GUI.color=Color.white;
            double t=Time.unscaledTimeAsDouble;
            const float pitch=3;
            GUI.DrawTextureWithTexCoords(area,lines,new Rect(0,(float)(t*.52%1),1,area.height/pitch));
            GUI.DrawTextureWithTexCoords(area,sweep,new Rect(0,(float)(t/9.5%1),1,1));
        }
    }
}
