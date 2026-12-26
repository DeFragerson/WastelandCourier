using UnityEngine;
using static Courier.TerminalDisplay;

namespace Courier
{
    // Eight ortho captures, +Z to the right. Terrain and paint are all baked.
    // The markers stay in world coordinates and are projected onto the sheet.
    public sealed class RouteMap
    {
        const float Scale=5.5f;
        static readonly Rect Page=new(46,82,216*Scale,100*Scale);
        static readonly Color Paper=new Color32(218,255,222,255);
        static readonly Color Grid=new Color32(196,255,202,23);
        Texture2D atlas,clouds;

        static Vector2 Project(float x,float z) => Page.center + new Vector2(z-40,x-32)*Scale;
        static Vector2 Project(Transform t) => Project(t.position.x,t.position.z);
        static void Bar(float x,float y,float w,float h,Color c) => Fill(new Rect(x,y,w,h),c);

        static void Line(Vector2 a,Vector2 b,float weight,Color color)
        {
            var before=GUI.matrix;
            var d=b-a;
            GUI.matrix=before*Matrix4x4.TRS(a,Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
            Bar(0,-weight/2,d.magnitude,weight,color);
            GUI.matrix=before;
        }

        static void Marker(Transform t,Color c,float scale)
        {
            var p=Project(t);
            var q=new Vector2(Mathf.Clamp(p.x,Page.x+17,Page.xMax-17),Mathf.Clamp(p.y,Page.y+17,Page.yMax-17));
            float angle=p==q?t.eulerAngles.y:Mathf.Atan2(p.y-q.y,p.x-q.x)*Mathf.Rad2Deg;
            var before=GUI.matrix;
            GUI.matrix=before*Matrix4x4.TRS(q,Quaternion.Euler(0,0,angle),Vector3.one);
            for(int k=0;k<2;k++)
            {
                float s=scale*(k==0?1.34f:1);
                Color color=k==0?Ink:c;
                var nose=Vector2.right*(15*s);
                for(int side=-1;side<=1;side+=2)
                {
                    var wing=new Vector2(-10,9*side)*s;
                    Line(nose,wing,4*s,color);
                    Line(wing,Vector2.left*4*s,4*s,color);
                }
                Bar(-5*s,-4*s,12*s,8*s,color);
            }
            GUI.matrix=before;
        }

        // Slight parallax between the darker cloud shadow and the thin veil.
        void Weather()
        {
            double time=Time.unscaledTimeAsDouble;
            var drift=new Rect((float)(.006*time%1),(float)(.002*time%1),1.56f,.91f);
            GUI.color=new Color(0,.05f,.02f,.11f);
            GUI.DrawTextureWithTexCoords(Page,clouds,drift);
            drift.position+=new Vector2(.034f,.026f);
            GUI.color=new Color(.80f,1,.84f,.154f);
            GUI.DrawTextureWithTexCoords(Page,clouds,drift);
            GUI.color=Color.white;
        }

        static void Depot(Vector2 point)
        {
            var prev=GUI.matrix;
            GUI.matrix=prev*Matrix4x4.TRS(point,Quaternion.Euler(0,0,45),Vector3.one);
            Bar(-6,-6,12,12,Ink);
            Bar(-4.5f,-4.5f,9,9,Bright);
            Bar(-2.5f,-2.5f,5,5,Ink);
            GUI.matrix=prev;
        }

        static void Caption(TerminalDisplay screen,Vector2 pos,string label)
        {
            float w=label.Length*8+16;
            Bar(pos.x-w/2,pos.y-11,w,22,Ink);
            screen.Center(pos.x,pos.y,13,label,Bright,w);
        }

        static void Note(TerminalDisplay screen,float z,string label,bool far=false)
        {
            var p=Project(far?64:0,z);
            float side=far?1:-1;
            Line(p+Vector2.up*(29*side),p+Vector2.up*(54*side),1.5f,Ink);
            Caption(screen,p+Vector2.up*(60*side),label);
        }

        public void Draw(TerminalDisplay screen,Transform truck,Transform player)
        {
            if(!atlas) atlas=Resources.Load<Texture2D>("TestWorldAtlas");
            if(!clouds) clouds=Resources.Load<Texture2D>("CloudVeil");
            Bar(Page.x-1,Page.y-1,Page.width+2,Page.height+2,Rule);
            Fill(Page,Color.white,atlas);
            Weather();
            // Faint 20 m grid and 10 m edge ticks.
            for(int i=-10;i<=10;i++)
            {
                float x=Page.center.x+i*10*Scale;
                if(i%2==0) Bar(x,Page.y,1,Page.height,Grid);
                Bar(x,Page.y,1,i%2==0?8:4,Dim);
                Bar(x,Page.yMax-(i%2==0?8:4),1,i%2==0?8:4,Dim);
            }
            for(int j=-2;j<=2;j++) Bar(Page.x,Page.center.y+20*j*Scale,Page.width,1,Grid);

            screen.Center(79,118,15,"n",Paper,40);
            Line(new Vector2(94,118),new Vector2(137,118),2,Paper);
            Line(new Vector2(126,113),new Vector2(137,118),2,Paper);
            Line(new Vector2(126,123),new Vector2(137,118),2,Paper);
            Bar(72,604,110,2,Paper);
            for(int i=0;i<=2;i++) Bar(72+55*i,599,2,7,Paper);
            screen.Center(127,584,13,"20 m",Paper,80);

            Note(screen,0,"depot");
            Note(screen,34,"ruts");
            Note(screen,56,"bumps");
            Note(screen,83,"climb");
            Note(screen,69,"descent",true);
            Note(screen,21,"stop",true);
            Line(Project(32,105),Project(32,127),1.5f,Ink);
            Caption(screen,Project(32,99),"off-camber bend");

            Depot(Project(-3.6f,-1.5f));
            if(player)
            {
                var parked=Project(truck);
                Vector2 gap=parked-Project(player);
                if(gap.sqrMagnitude<24*24 && Page.Contains(parked))
                {
                    // At walking distances, a short leader keeps both symbols legible.
                    var dir=gap.sqrMagnitude>.01f ? gap.normalized : Vector2.up;
                    var pin=Project(player)+dir*24;
                    if(!Page.Contains(pin)) pin=parked-dir*30;
                    Line(parked,pin,3,Ink);
                    Line(parked,pin,1,Green);
                    Bar(pin.x-6,pin.y-6,12,12,Ink);
                    Bar(pin.x-4,pin.y-4,8,8,Green);
                }
                else Marker(truck,Green,.83f);
                Marker(player,Paper,.74f);
            }
            else Marker(truck,Paper,1);
            Bar(46,672,8,8,Paper);
            screen.Print(66,676,14,player?"on foot":"truck",Paper);
            Depot(new Vector2(185,676));
            screen.Print(201,676,14,"cargo depot",Bright);
            if(player)
            {
                Bar(347,672,8,8,Green);
                screen.Print(367,676,14,"parked truck",Green);
            }
            var at=(player?player:truck).position;
            screen.Print(834,676,14,$"e {at.x:0} m    n {at.z:0} m",Green,400,TextAnchor.MiddleRight);
        }
    }
}
