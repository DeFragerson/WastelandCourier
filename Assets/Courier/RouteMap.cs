using UnityEngine;
using static Courier.TerminalDisplay;

namespace Courier
{
    // Sheet coordinates are metres, north (+Z) right, east (+X) down.
    // Only the atlas UVs change. Text, live markers and tabs keep their UI scale.
    public sealed class RouteMap
    {
        public const int AtlasWidth=272, AtlasHeight=156;
        public static readonly Vector2 Origin=new(40,32);
        static readonly Vector2 Extent=new(AtlasWidth,AtlasHeight);
        static readonly Rect Page=new(46,82,1188,550);
        static readonly Color Paper=new Color32(255,247,221,255);
        static readonly Color Gold=new Color32(255,190,75,255);
        static readonly Color Parked=new Color32(110,229,241,255);
        static readonly Color Shadow=new Color32(32,27,35,233);
        Texture2D atlas,clouds;
        Vector2 centre=Origin, previous;
        bool dragging;
        float zoom=1;
        float Scale => zoom*5.5f;

        public void Enter() => dragging=false;

        // Keep the ground point beneath the cursor fixed as the magnification changes.
        void Zoom(float factor,Vector2 pivot)
        {
            var anchor=(pivot-Page.center)/Scale;
            zoom=Mathf.Clamp(zoom*factor,.8f,5);
            centre+=anchor-(pivot-Page.center)/Scale;
        }

        // Preserve left/right arrows and D-pad for tab changes.
        public bool Tick(MenuInput nav)
        {
            var key=nav.keyboard;
            var pad=nav.pad;
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            if(nav.click && Page.Contains(nav.pointer))
            {
                dragging=true;
                previous=nav.pointer;
            }
            if(!nav.held) dragging=false;
            if(dragging)
            {
                centre+=(previous-nav.pointer)/Scale;
                previous=nav.pointer;
            }
            if(nav.scroll!=0 && Page.Contains(nav.pointer))
                Zoom(nav.scroll>0 ? 1.25f : .8f,nav.pointer);

            Vector2 move=Vector2.zero;
            float magnify=0;
            if(key!=null)
            {
                if(key.wKey.isPressed) move.y--;
                if(key.sKey.isPressed) move.y++;
                if(key.aKey.isPressed) move.x--;
                if(key.dKey.isPressed) move.x++;
                if(key.equalsKey.isPressed || key.numpadPlusKey.isPressed) magnify++;
                if(key.minusKey.isPressed || key.numpadMinusKey.isPressed) magnify--;
            }
            if(pad!=null)
            {
                move+=Vector2.Scale(pad.leftStick.ReadValue(),new Vector2(1,-1));
                magnify+=pad.rightTrigger.ReadValue()-pad.leftTrigger.ReadValue();
            }
            centre+=Vector2.ClampMagnitude(move,1)*(dt*420/Scale);
            if(magnify!=0) Zoom(Mathf.Exp(magnify*dt*1.4f),Page.center);
            if((key!=null && key.homeKey.wasPressedThisFrame) || (pad!=null && pad.buttonNorth.wasPressedThisFrame))
            {
                centre=Origin;
                zoom=1;
                dragging=false;
            }
            var limit=(Extent-Page.size/Scale)*.5f;
            centre=Vector2.Max(Origin-limit,Vector2.Min(centre,Origin+limit));
            return !(key!=null && (key.leftArrowKey.wasPressedThisFrame || key.rightArrowKey.wasPressedThisFrame))
                && !(pad!=null && (pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame));
        }

        Vector2 Project(float x,float z) => Page.center+(new Vector2(z,x)-centre)*Scale;
        Vector2 Project(Transform t) => Project(t.position.x,t.position.z);
        static void Bar(float x,float y,float w,float h,Color c) => Fill(new Rect(x,y,w,h),c);
        static bool Inside(Vector2 p,float x,float y) =>
            p.x>=Page.x+x && p.x<=Page.xMax-x && p.y>=Page.y+y && p.y<=Page.yMax-y;

        static void Line(Vector2 a,Vector2 b,float weight,Color color)
        {
            var before=GUI.matrix;
            var d=b-a;
            GUI.matrix=before*Matrix4x4.TRS(a,Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
            Bar(0,-weight/2,d.magnitude,weight,color);
            GUI.matrix=before;
        }

        void Marker(Transform t,Color c,float size)
        {
            var p=Project(t);
            var q=new Vector2(Mathf.Clamp(p.x,Page.x+22,Page.xMax-22),Mathf.Clamp(p.y,Page.y+22,Page.yMax-22));
            float angle=p==q?t.eulerAngles.y:Mathf.Atan2(p.y-q.y,p.x-q.x)*Mathf.Rad2Deg;
            var before=GUI.matrix;
            GUI.matrix=before*Matrix4x4.TRS(q,Quaternion.Euler(0,0,angle),Vector3.one);
            for(int k=0;k<2;k++)
            {
                float s=size*(k==0?1.34f:1);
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

        void Photograph()
        {
            if(!atlas) atlas=Resources.Load<Texture2D>("TestWorldAtlas");
            if(!clouds) clouds=Resources.Load<Texture2D>("CloudVeil");
            Vector2 size=Page.size/Scale/Extent;
            var uv=(centre-Origin)/Extent;
            uv.y=-uv.y;
            uv+=(Vector2.one-size)*.5f;
            GUI.color=Color.white;
            GUI.DrawTextureWithTexCoords(Page,atlas,new Rect(uv,size));

            // The cloud veil drifts slowly across the same ground while panning.
            double t=Time.unscaledTimeAsDouble;
            var drift=new Rect(uv*1.9f+new Vector2((float)(.006*t%1),(float)(.002*t%1)),size*1.9f);
            GUI.color=new Color(.05f,.04f,.12f,.14f);
            GUI.DrawTextureWithTexCoords(Page,clouds,drift);
            drift.position+=new Vector2(.035f,.026f);
            GUI.color=new Color(1,.96f,.92f,.14f);
            GUI.DrawTextureWithTexCoords(Page,clouds,drift);
            GUI.color=Color.white;
        }

        static void Depot(Vector2 point)
        {
            var prev=GUI.matrix;
            GUI.matrix=prev*Matrix4x4.TRS(point,Quaternion.Euler(0,0,45),Vector3.one);
            Bar(-8,-8,16,16,Ink);
            Bar(-6,-6,12,12,Gold);
            Bar(-3,-3,6,6,Ink);
            GUI.matrix=prev;
        }

        void Note(TerminalDisplay screen,float x,float z,Vector2 side,string label)
        {
            var point=Project(x,z);
            float near=Mathf.Min(28*zoom,76);
            var start=point+side*near;
            float w=label.Length*10+16;
            var end=start+side*(side.x==0?33:w*.5f+22);
            if(!Inside(start,1,1) || !Inside(end,w/2+2,15)) return;
            Line(start,end,2,Shadow);
            Bar(end.x-w/2,end.y-13,w,26,Shadow);
            screen.Center(end.x,end.y,16,label,Paper,w);
        }

        // Keep these on the tab strip. Pinned edge markers need all four corners.
        void Compass(TerminalDisplay screen)
        {
            screen.Center(611,45,16,"n",Green,30);
            Line(new Vector2(627,45),new Vector2(667,45),2,Green);
            Line(new Vector2(654,39),new Vector2(667,45),2,Green);
            Line(new Vector2(654,51),new Vector2(667,45),2,Green);

            int metres=zoom<1.5f?20:zoom<3?10:5;
            float length=metres*Scale;
            Bar(698,47,length,2,Green);
            for(int i=0;i<=2;i++) Bar(698+length*i*.5f,40,2,9,Green);
            screen.Center(734+length,45,16,$"{metres} m",Green,58);
        }

        void DepotMarker(Transform truck,Transform player)
        {
            var depot=Project(-3.6f,-1.5f);
            if(!Inside(depot,12,12)) return;
            var pin=depot;
            // The truck spawns alongside the crates. Keep the diamond visible
            // when both markers would touch at overview scale.
            void Avoid(Vector2 icon)
            {
                var gap=pin-icon;
                if(gap.sqrMagnitude>=32*32) return;
                pin=icon+(gap.sqrMagnitude>.01f?gap.normalized:Vector2.left)*32;
            }
            Avoid(Project(truck));
            if(player) Avoid(Project(player));
            if(!Inside(pin,12,12)) pin=depot;
            if(pin!=depot) Line(pin,depot,2,Ink);
            Depot(pin);
        }

        public void Draw(TerminalDisplay screen,Transform truck,Transform player)
        {
            Bar(Page.x-1,Page.y-1,Page.width+2,Page.height+2,Rule);
            Photograph();
            Note(screen,0,0,Vector2.down,"depot");
            Note(screen,0,34,Vector2.down,"ruts");
            Note(screen,0,56,Vector2.down,"bumps");
            Note(screen,0,83,Vector2.down,"climb");
            Note(screen,64,69,Vector2.up,"descent");
            Note(screen,64,21,Vector2.up,"stop");
            Note(screen,32,132,Vector2.left,"off-camber bend");
            Compass(screen);
            DepotMarker(truck,player);
            if(player)
            {
                var parked=Project(truck);
                Vector2 gap=parked-Project(player);
                if(gap.sqrMagnitude<26*26 && Inside(parked,34,34))
                {
                    // A short leader separates truck and player at walking distances.
                    var dir=gap.sqrMagnitude>.01f ? gap.normalized : Vector2.up;
                    var pin=Project(player)+dir*26;
                    Line(parked,pin,3,Ink);
                    Line(parked,pin,1,Parked);
                    Bar(pin.x-7,pin.y-7,14,14,Ink);
                    Bar(pin.x-5,pin.y-5,10,10,Parked);
                }
                else Marker(truck,Parked,.83f);
                Marker(player,Paper,.84f);
            }
            else Marker(truck,Paper,1);
            Bar(46,671,10,10,Paper);
            screen.Print(66,676,16,player?"on foot":"truck",Paper);
            Depot(new Vector2(171,676));
            screen.Print(189,676,16,"depot",Gold);
            if(player)
            {
                Bar(270,671,10,10,Parked);
                screen.Print(290,676,16,"truck",Parked);
            }
            string controls=HaulTrial.UsingPad?"[ls] pan   [lt / rt] zoom   [y] reset":"drag / wasd pan   wheel / +/- zoom   home reset";
            screen.Center(635,676,16,controls,Green,530);
            var at=(player?player:truck).position;
            screen.Print(910,676,16,$"{zoom:0.0}x   e {at.x:0} m   n {at.z:0} m",Green,324,TextAnchor.MiddleRight);
        }
    }
}
