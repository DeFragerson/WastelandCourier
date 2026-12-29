using UnityEngine;
using static UnityEngine.Mathf;

namespace Courier
{
    // Only the upper aerial needs to outlive the far clip. Scaling around the
    // camera retains its exact angular size and bearing, behind nearer ridges.
    // Its real foundation and collision stay fixed. The grade handles mist.
    [DefaultExecutionOrder(300)]
    sealed class LandscapeHorizon : MonoBehaviour
    {
        internal Vector3 foot;
        Camera view;

        void LateUpdate()
        {
            if(!view) view=Camera.main;
            if(!view || view.cullingMask==0) return;
            Vector3 eye=view.transform.position;
            float scale=Min(1,view.farClipPlane*.88f/Max(1,(eye-foot).magnitude));
            transform.localPosition=eye*(1-scale);
            transform.localScale=Vector3.one*scale;
        }
    }

    public static partial class Landscape
    {
        sealed partial class Wilds
        {
            // Append once every ordinary plot has been dressed. These surveyed
            // clearings leave the existing trees, wrecks and access paths intact.
            public void Horizons()
            {
                void Site(int x,int z,float yaw,int radius,string label,System.Action build,float scale=1)
                {
                    var p=new Vector2(x,z);
                    if(!Open(p,radius,10)) return;
                    Plot(p,radius,Ring(yaw));
                    build();
                    if(scale!=1)
                    {
                        for(int i=0;i<points.Count;i++) points[i]=origin+(points[i]-origin)*scale;
                        for(int i=0;i<hull.Count;i++) hull[i]=origin+(hull[i]-origin)*scale;
                    }
                    Flush("Horizon • "+label,false);
                }
                Site(-679,480,-.34f,13,"Repeater",Repeater);
                Site(-833,81,-.36f,11,"Listening post",Dish);
                Site(-1413,14,-1.94f,15,"Bucket wheel",Excavator,.51f);
                Site(-446,169,.18f,12,"Dry well",Jack);
                Site(-862,-1292,2.81f,22,"Broken railway",Viaduct,.69f);
                Site(396,285,2.68f,10,"Town gas",Holder,.55f);
                Site(1685,13,2.94f,17,"Cable crane",Crane,.71f);
                Site(1596,36,2.66f,11,"Tank car",Tanker);
                Site(909,-748,-.88f,9,"Grounded tug",Tug);
            }

            void Brace(int tint,float ax,float ay,float bx,float by,float z,float size) =>
                Beam(At(ax,ay,z),At(bx,by,z),tint,size,size);

            void Repeater()
            {
                Drum(At(0,-3,0),At(0,4,0),7,5.5f,Slate,true);
                Drum(At(0,4,0),At(0,13,0),5.5f,3.3f,Lime,true);
                for(int i=-2;i<=2;i++) Box(Tar,1.58f*i,2,-5.84f+.21f*i*i,1.03f,1.24f,1);
                Flush("Horizon • Repeater base",false);

                // Extend the buried stem below the distant terrain cutoff.
                Drum(At(0,-142,0),At(0,13,0),3.1f,3.2f,Slate,false,false);
                Drum(At(0,13,0),At(0,25,0),3.3f,2.2f,Lime);
                Drum(At(0,25,0),At(0,29,0),2.2f,10.4f,Iron);
                Drum(At(0,29,0),At(0,30,0),10.4f,10.4f,Oxide);
                Drum(At(0,30,0),At(0,33,0),9.6f,9.6f,Tar);
                Drum(At(0,33,0),At(0,34,0),10.2f,9.5f,Zinc);
                Drum(At(0,34,0),At(0,38,0),3.2f,2.3f,Iron);
                for(int i=0;i<5;i++)
                    Drum(At(0,38+2.6f*i,0),At(0,40.6f+2.6f*i,0),1.5f-i*.2f,1.3f-i*.2f,i%2==0?Oxide:Chalk);
                Box(Iron,-5,36,0,10,.55f,.9f);
                Box(Iron,-9,37.7f,0,.65f,7.5f,.65f);
                Box(Oxide,6,34,0,2,3,3);
                var tower=Flush("Horizon • Carrier",false);
                tower.AddComponent<LandscapeHorizon>().foot=origin;

                // A handful of amber panes and steady aircraft warning lamps.
                Vector3 Edge(int face)=>At(9.72f*Sin(face*PI*.2f),31.5f,9.72f*Cos(face*PI*.2f));
                for(int i=0;i<10;i++)
                    if(i%3!=0) Beam(Edge(i),Edge(i+1),Ochre,.18f,1.55f);
                Box(Scarlet,0,51.65f,0,1.54f,1.5f,1.54f);
                Box(Scarlet,-9,41.92f,0,1.11f,1.13f,1.11f);
                var lamps=Flush("Horizon • Night watch",false);
                lamps.transform.SetParent(tower.transform,false);
                var glow=assets.Own(new Material(material){name="Aerial lights"});
                glow.SetFloat("_Bulb",1.48f);
                lamps.GetComponent<MeshRenderer>().sharedMaterial=glow;
            }

            void Dish()
            {
                Box(Slate,-2,.4f,0,9,3,5,true);
                Box(Iron,0,5,0,1,8,1.6f,true);
                Brace(Oxide,-4,1,0,7,0,.6f);
                var center=At(0,8,0);
                var axis=(right*.7f+Up*.55f-back*.54f).normalized;
                var u=Vector3.Cross(axis,Up).normalized;
                var v=Vector3.Cross(axis,u);
                Vector3 Rim(int i)=>center+axis*2.15f+(u*Cos(i*PI*.2f)+v*Sin(i*PI*.2f))*5;
                for(int i=0;i<9;i++)
                {
                    Tri(center,Rim(i),Rim(i+1),Zinc);
                    Tri(center,Rim(i+1),Rim(i),Slate);
                    Beam(center,Rim(i),Iron,.16f,.16f);
                    if(i%3==0) Beam(Rim(i),center+axis*6,Iron,.12f,.12f);
                }
                Beam(center+axis*5.3f,center+axis*6.3f,Oxide,.8f,.8f);
            }

            void Excavator()
            {
                Box(Tar,-2,-.5f,0,17,9,11,true);
                Box(Iron,-2,4,0,19,1.5f,12,true);
                Box(Oxide,-6,7,0,14,5,9,true);
                Box(Zinc,2,9,-3,4,4,4);
                Box(Tar,2,10,-5.05f,3.8f,1.1f,.12f);
                Beam(At(-5,7,0),At(17,14,0),Iron,4,1.8f);
                Beam(At(-5,7,0),At(-23,14,0),Slate,4,1.3f);
                for(int s=-1;s<=1;s+=2)
                {
                    float z=3*s;
                    Brace(Iron,-10,8,-4,24,z,1.4f);
                    Brace(Oxide,1,8,-4,24,z,1.4f);
                    Brace(Tar,-4,24,16,14,z,.33f);
                    Brace(Tar,-4,24,-22,14,z,.28f);
                    Vector3 Tooth(int i,float r)=>At(17+r*Cos(i*PI/6),14+r*Sin(i*PI/6),z);
                    for(int i=0;i<12;i++)
                    {
                        Beam(Tooth(i,6.3f),Tooth(i+1,6.3f),Oxide,.76f,.86f);
                        if(i%2==0) Beam(At(17,14,z),Tooth(i,6.3f),Iron,.49f,.49f);
                        if(s<0) Beam(Tooth(i,6.2f),Tooth(i,7.55f),Iron,6,1.24f);
                    }
                }
                Drum(At(17,14,3.8f),At(17,14,-3.8f),1.8f,1.8f,Lime);
                Drum(At(17,14,3.7f),At(17,14,3.94f),1.82f,1.65f,Iron);
            }

            void Jack()
            {
                Box(Slate,0,-.25f,0,15,3,4,true);
                Box(Oxide,-5,2.8f,0,4.5f,3.5f,4.4f,true);
                for(int s=-1;s<=1;s+=2)
                    Beam(At(s*2.5f,1,0),At(0,8,0),Iron,2,.6f,true);
                Beam(At(-6,6,0),At(6,10,0),Iron,1.5f,1.1f);
                Beam(At(5.4f,10.8f,0),At(7,7,0),Oxide,2,1.9f);
                Brace(Iron,6.9f,7,6.9f,1,0,.25f);
                Brace(Zinc,-5,6,-4,3,0,.33f);
            }

            void Viaduct()
            {
                for(int i=0;i<4;i++)
                {
                    float x=-25+16*i,h=i==3?10:19;
                    Box(Slate,x,h*.5f-3,0,3.5f,h+6,6.8f,true);
                    Box(Zinc,x,h,0,6,2,8);
                    Box(Iron,x,h+1,0,4,1,7);
                }
                Box(Iron,-10,22,0,39,2,7);
                Beam(At(9,22,0),At(26,11,0),Oxide,7,1.5f);
                for(int s=-1;s<=1;s+=2)
                {
                    float z=3.32f*s;
                    Brace(Oxide,-29,27,8,27,z,.7f);
                    for(int i=0;i<10;i++)
                    {
                        float x=-29+i*3.7f;
                        Brace(Iron,x,i%2==0?22:27,x+3.7f,i%2==0?27:22,z,.46f);
                    }
                }
                Box(Iron,-24,26,0,.45f,10,.46f);
                Brace(Tar,-24,31,14,25,0,.2f);
                Brace(Iron,8,23,14,25,0,.53f);
            }

            void Holder()
            {
                Drum(At(0,-3,0),At(0,19,0),11.4f,11.4f,Oxide,true);
                Drum(At(0,14,0),At(0,16,0),11.55f,11.55f,Lime);
                Drum(At(0,19,0),At(0,22,0),11.8f,3,Iron);
                Vector3 P(int i,float y)=>At(Sin(i*PI/5)*13,y,Cos(i*PI/5)*13);
                for(int i=0;i<10;i++)
                {
                    Beam(P(i,-3),P(i,32),Iron,.98f,.98f,true);
                    for(int j=0;j<3;j++)
                    {
                        float y=2+10*j;
                        Beam(P(i,y+10),P(i+1,y+10),Iron,.6f,.68f);
                        Beam(P(i,y),P(i+1,y+10),Slate,.36f,.36f);
                    }
                }
                Box(Zinc,-12,15,0,3,35,3,true);
                Box(Oxide,-12,33,0,4.6f,3.8f,4.5f);
            }

            void Crane()
            {
                for(int s=-1;s<=1;s+=2)
                for(int n=-1;n<=1;n+=2)
                    Beam(At(s*8,-4,n*6),At(s*3,16,n*3),Iron,2.1f,1.95f,true);
                Box(Oxide,0,16,0,16,3,11);
                Box(Slate,4,20,0,8,6,8);
                Box(Tar,3,22,-4,5,1.8f,.45f);
                Beam(At(2,20,0),At(-19,31,0),Iron,4,1);
                for(int s=-1;s<=1;s+=2)
                {
                    float z=s*2;
                    Brace(Oxide,2,23,-19,34,z,.69f);
                    Brace(Iron,8,21,5,35,z,1.13f);
                    Brace(Iron,5,35,-1,17,z,.92f);
                    Brace(Tar,5,35,-18,33,z,.28f);
                    for(int j=0;j<7;j++) Brace(Oxide,-j*3,21+j*1.55f,-j*3,24+j*1.55f,z,.54f);
                }
                Box(Tar,-18,23,0,.21f,18,.21f);
                Box(Oxide,-18,14,0,2,2,2);
            }

            void Tanker()
            {
                Box(Iron,0,0,0,17,3.2f,4,true);
                Drum(At(-8,3,0),At(8,3,0),2.05f,2.05f,Slate,true);
                Drum(At(-7.94f,3,0),At(-8.27f,3,0),2.08f,1.83f,Iron,true);
                for(int i=-1;i<=1;i+=2)
                    Drum(At(5*i,3,0),At(5*i+.7f,3,0),2.12f,2.12f,Oxide);
                Box(Tar,1,5,0,2.5f,1,1.57f);
            }

            void Tug()
            {
                Box(Iron,0,.21f,0,12,2,4.3f,true);
                Beam(At(5,0,0),At(7.8f,1.4f,0),Oxide,4,1.3f,true);
                Box(Oxide,-1,1.46f,0,8,.69f,4.5f,true);
                Box(Lime,1,2.81f,0,4,2.6f,3.8f,true);
                Box(Tar,1,3.29f,0,4.14f,.97f,3.91f);
                Box(Slate,1,4.13f,0,4.7f,.29f,4.13f);
                Drum(At(-3,1,0),At(-3,5,0),.78f,.78f,Tar);
                Drum(At(-3,4,0),At(-3,4.67f,0),.81f,.81f,Oxide);
                Brace(Timber,.86f,4,1.4f,9,0,.26f);
                Brace(Iron,-.18f,7,2.6f,7,0,.19f);
                Brace(Tar,-5,1,1.4f,8,0,.09f);
                for(int j=-1;j<=1;j+=2) Box(Timber,7*j,.7f,-3,.31f,3.5f,.31f,true);
            }
        }
    }
}
