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

        public readonly Font Font=Resources.Load<Font>("LiberationMono-Regular");
        readonly Texture2D lines=Texture(1,32);
        readonly Texture2D sweep=Texture(1,256);
        readonly Texture2D emblem=Texture(184,88);
        GUIStyle style;
        readonly Font strong=Resources.Load<Font>("LiberationMono-Bold");
        public const int Width=840, Height=450;
        readonly Material ink=UnityEngine.Rendering.CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("Terminal"));
        RenderTexture previous;
        bool hud;
        readonly RenderTexture display = new(Width,Height,0,RenderTextureFormat.ARGB32)
        {
            name="Terminal", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
            hideFlags=HideFlags.DontSave
        };

        readonly RenderTexture printed=new(Width,Height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear)
        {
            name="Terminal ink", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
            hideFlags=HideFlags.DontSave
        };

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

            // Small raster stamp. Each stripe is its own row of phosphor.
            emblem.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<emblem.height;y++)
            for(int x=0;x<emblem.width;x++)
            {
                float u=x-91.5f;
                float a=Mathf.Abs(u);
                bool print=u*u+(y-32)*(y-32)<54*54 && y>=37 && (y>=67 || (y-37)%6>=2);
                if(y<34)
                {
                    float d=(34-y)/34f;
                    float road=u-20*Mathf.Sin(d*Mathf.PI*1.27f)*(.48f+d*.52f);
                    float half=4+d*30;
                    print=(Mathf.Abs(road)<half && Mathf.Abs(road)>1+d*2) ||
                          (y>=30 && a>13 && a<90);
                }
                emblem.SetPixel(x,y,print?Color.white:Color.clear);
            }
            emblem.Apply(false,true);
        }

        public void Dispose()
        {
            Object.Destroy(display);
            Object.Destroy(printed);
            UnityEngine.Rendering.CoreUtils.Destroy(ink);
            Object.Destroy(lines);
            Object.Destroy(sweep);
            Object.Destroy(emblem);
        }

        public static void Fill(Rect r,Color c,Texture texture=null)
        {
            GUI.color=c;
            GUI.DrawTexture(r,texture?texture:Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        public void Print(float x,float y,int size,string caption,Color c,float width=400,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            style ??= new GUIStyle(GUI.skin.label)
                { font=Font, padding=new RectOffset(), wordWrap=false, clipping=TextClipping.Clip, richText=false };
            style.font=hud ? strong : Font;
            style.fontSize=size;
            style.alignment=anchor;
            // IMGUI labels linearize their colors again in a linear project.
            // Compensate to keep the dim prompts at their designed contrast.
            if(hud)
            {
                style.normal.textColor=Ink;
                GUI.Label(new Rect(x+1.6f,y-size+1.6f,width,2*size),caption,style);
                GUI.Label(new Rect(x-1.6f,y-size+1.6f,width,2*size),caption,style);
                GUI.Label(new Rect(x,y-size-1.6f,width,2*size),caption,style);
                c=Color.Lerp(c,Color.white,.32f);
            }
            style.normal.textColor=QualitySettings.activeColorSpace==ColorSpace.Linear ? c.gamma : c;
            GUI.Label(new Rect(x,y-size,width,2*size),caption,style);
        }

        public void Center(float x,float y,int size,string caption,Color c,float width=400)
            => Print(x-width/2,y,size,caption,c,width,TextAnchor.MiddleCenter);

        public void Logo()
        {
            Fill(new Rect(548,219,184,88),Green,emblem);
            Center(640,348,34,"wasteland courier",Bright);
        }

        public void Scan(Rect area)
        {
            GUI.color=Color.white;
            double t=Time.unscaledTimeAsDouble;
            const float pitch=3;
            GUI.DrawTextureWithTexCoords(area,lines,
                new Rect(0,(float)(t*.52%1),1,area.height/pitch));
            GUI.DrawTextureWithTexCoords(area,sweep,
                new Rect(0,(float)(t/9.5%1),1,1));
        }
    }
}
