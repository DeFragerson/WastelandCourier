using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Courier
{
    public static partial class Landscape
    {
        static void Dress(LandscapeAssets assets,Survey grid)
        {
            var brush=new Wilds(assets,grid);
            brush.Industry();
            for(int z=-HalfZ;z<HalfZ;z+=Chunk)
            for(int x=-HalfX;x<HalfX;x+=Chunk)
            {
                if(x>Basin.East || z>Basin.North || x+Chunk<Basin.West || z+Chunk<Basin.South) continue;
                brush.Grove(x,z);
                brush.Flush("Tree line");
            }
            brush.Verges();
            brush.Horizons();
        }

        // A single draw per grove. Only the stout trunks and hard rock faces
        // are collidable, so tyres roll through rushes, brush and loose shale.
        sealed partial class Wilds
        {
            const int Bark=0,Birch=1,Coal=2,Bone=3,Needle=4,Aspen=8,Brush=14,
                Rush=18,Slate=22,Lime=25,Basalt=26,Timber=28,Iron=29,Zinc=30,
                Chalk=31,Scarlet=32,Ochre=33,Tar=34,Oxide=35,Pool=36,TileBlue=38,Glint=39;

            static Texture2D Pigments()
            {
                int[] colors={
                    0x5A4237,0xCBBDA0,0x392F2D,0x92735A, // bark
                    0x354B43,0x465F53,0x506454,0x646F53, // firs
                    0xAD492F,0xC76635,0xDB893C,0xDFA343,0xD6B853,0xAD994B, // canopies
                    0x6C7145,0x8B874C,0xAA7837,0x985B37, // scrub
                    0x99713C,0xBD8B41,0xD5AB5B,0xD9C284, // grasses
                    0x656365,0x79716C,0x907E71,0xAC9880,0x4D4F51,0xA17558, // stone
                    0x684736,0x544C47,0xA39780,0xDFD4B5,0xC6402B,0xEB9F35,0x302F32,0x93472F,
                    0x7B9C91,0xAEC6B5,0x3F7378,0x639AAB,0xA2C7D0
                };
                var pixels=new Color32[colors.Length];
                for(int i=0;i<pixels.Length;i++)
                    pixels[i]=new Color32((byte)(colors[i]>>16),(byte)(colors[i]>>8),(byte)colors[i],255);
                var texture=new Texture2D(pixels.Length,1,TextureFormat.RGBA32,false){
                    name="Autumn",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
                };
                texture.SetPixels32(pixels);
                texture.Apply(false,true);
                return texture;
            }

            readonly Survey grid;
            readonly LandscapeAssets assets;
            readonly Material material;
            readonly Vector2[] swatch;
            readonly List<Vector3> points=new(16000), hull=new(3000);
            readonly List<int> faces=new(24000), solid=new(5000);
            readonly List<Vector2> uv=new(16000);
            uint state;

            public Wilds(LandscapeAssets assets,Survey grid)
            {
                this.assets=assets;
                this.grid=grid;
                var pigment=assets.Own(Pigments());
                material=assets.Matte("Scorched brush",pigment,new Vector4(9,.095f,.012f,.016f));
                swatch=new Vector2[pigment.width];
                for(int i=0;i<swatch.Length;i++) swatch[i]=new Vector2((i+.5f)/swatch.Length,.5f);
            }

            public GameObject Flush(string label,bool cast=true)
            {
                if(points.Count==0) return null;
                var mesh=assets.Own(new Mesh{name=label});
                if(points.Count>65535) mesh.indexFormat=IndexFormat.UInt32;
                mesh.SetVertices(points);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(faces,0);
                mesh.RecalculateNormals();
                Mesh proxy=null;
                if(hull.Count>0)
                {
                    proxy=assets.Own(new Mesh{name=label+" • collision"});
                    if(hull.Count>65535) proxy.indexFormat=IndexFormat.UInt32;
                    proxy.SetVertices(hull);
                    proxy.SetTriangles(solid,0);
                }
                var obj=assets.Render(label,mesh,material,cast,proxy);
                mesh.UploadMeshData(true);
                if(proxy) proxy.UploadMeshData(true);
                points.Clear(); uv.Clear(); faces.Clear(); hull.Clear(); solid.Clear();
                return obj;
            }

            // Record the last complete primitive in the district's collision mesh.
            void Seal(int first)
            {
                int offset=hull.Count-first;
                for(int j=first;j<points.Count;j++) hull.Add(points[j]);
                for(int j=faces.Count-3;j>=0 && faces[j]>=first;j-=3)
                {
                    solid.Add(faces[j]+offset); solid.Add(faces[j+1]+offset); solid.Add(faces[j+2]+offset);
                }
            }

            void Tri(Vector3 a,Vector3 b,Vector3 c,int tint)
            {
                int i=points.Count;
                points.Add(a); points.Add(b); points.Add(c);
                var v=swatch[tint];
                uv.Add(v); uv.Add(v); uv.Add(v);
                faces.Add(i); faces.Add(i+1); faces.Add(i+2);
            }

            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int tint)
            {
                int i=points.Count;
                Tri(a,b,c,tint);
                points.Add(d); uv.Add(swatch[tint]);
                faces.Add(i); faces.Add(i+2); faces.Add(i+3);
            }

            float Rand(float min=0,float max=1)
            {
                state^=state<<13; state^=state>>17; state^=state<<5;
                return min+(max-min)*((state>>8)*(1f/16777216f));
            }

            static readonly Vector3 Up=Vector3.up;
            static Vector3 Ring(float angle) => new(Sin(angle),0,Cos(angle));
            Vector3 Place(Vector2 p) => new(p.x,grid.Height(p.x,p.y),p.y);
            Vector2 Spread(float radius) => new(Rand(-radius,radius),Rand(-radius,radius));

            readonly List<(Vector2 pos,float radius)>[] clearings=new List<(Vector2,float)>[Columns*Rows/(Tiles*Tiles)];
            static int District(Vector2 p) => (int)(p.y+HalfZ)/Chunk*(Columns/Tiles)+(int)(p.x+HalfX)/Chunk;
            void Clear(Vector2 p,float radius)
            {
                int center=District(p);
                for(int row=-Columns/Tiles;row<=Columns/Tiles;row+=Columns/Tiles)
                for(int col=-1;col<=1;col++)
                    (clearings[center+row+col] ??= new()).Add((p,radius));
            }

            // Allow room to pull over on both sides, and keep sight lines clear
            // around junction boards, field caches and settlement approaches.
            bool Open(Vector2 p,float radius,float margin=2.6f)
            {
                if(Abs(p.x)>Basin.East || Abs(p.y)>Basin.North) return false;
                float south=ShoreZ-p.y, offset=Abs(p.x-FordX);
                if(Abs(south-Crossing)<116+radius && offset<110+radius) return false;
                if(south>9 && south<Crossing && offset<14+radius) return false;
                var near=grid.Nearest(p);
                if(near.Gap<radius+margin) return false;
                if(near.id>=0 && near.Gap<radius+8 && Min(near.along,near.Road.Length-near.along)<48) return false;
                foreach(var site in Basin.Sites)
                    if(Abs(site.pos.x-p.x)<60+radius && Abs(site.pos.y-p.y)<66+radius) return false;
                if(grid.Reserved(p,radius)) return false;
                var local=clearings[District(p)];
                if(local!=null)
                foreach(var plot in local)
                    if((plot.pos-p).sqrMagnitude<(plot.radius+radius)*(plot.radius+radius)) return false;
                return true;
            }

            // Irregular angular crowns with a dark, undercut skirt.
            void Crown(Vector3 p,float radius,float height,int tint,int sides=5)
            {
                float angle=Rand(0,PI*2);
                Vector3 high=p+Up*height+Ring(angle)*(radius*.37f), low=p-Up*(height*.75f);
                var first=p+Ring(angle)*radius-Up*(height*.22f);
                var second=p+Ring(angle+.24f)*(radius*.72f)+Up*(height*.59f);
                var a=first; var u=second;
                for(int i=1;i<=sides;i++)
                {
                    float yaw=angle+(PI*2/sides)*i;
                    var b=i==sides?first:p+Ring(yaw)*(radius*Rand(.72f,1.17f))+Up*(height*Rand(-.36f,.09f));
                    if(sides==5)
                    {
                        var v=i==5?second:p+Ring(yaw+.24f)*(radius*Rand(.49f,.84f))+Up*(height*Rand(.34f,.67f));
                        Quad(a,b,v,u,tint);
                        Tri(u,v,high,tint);
                        u=v;
                    }
                    else Tri(a,b,high,tint);
                    Tri(low,b,a,tint);
                    a=b;
                }
            }

            // Four tapered faces suffice even on the nearest saplings. Pines
            // keep their lower branches, whereas the birches fork higher up.
            void Stem(Vector3 a,Vector3 b,float r,int tint,bool collide)
            {
                int first=points.Count;
                Vector3 u=new(r,0,0), v=new(0,0,r);
                for(int i=0;i<4;i++)
                {
                    Quad(a+v,a+u,b+u*.43f,b+v*.43f,tint);
                    (v,u)=(u,-v);
                }
                if(collide) Seal(first);
            }

            void Tree(Vector3 p,float h,float pine,float burn)
            {
                bool dead=Rand()<burn;
                bool fir=!dead && Rand()<pine;
                bool birch=!fir && Rand()<.4f;
                int trunk=birch?Birch:dead?Coal:Bark;
                var axis=Ring(Rand(0,PI*2));
                var lean=axis*Rand(-.12f,.12f)+Up;
                var top=p+lean*h;
                float r=Clamp(h*(birch?.022f:.031f),.12f,.58f);
                Stem(p-Up*.62f,top-lean*(h*(dead?0:.25f)),r,trunk,true);
                if(fir)
                {
                    float width=h*Rand(.145f,.245f);
                    int tone=Needle+(int)Rand(0,2.98f);
                    for(int i=0;i<3;i++)
                    {
                        float t=.25f+.19f*i;
                        var center=p+lean*(h*t);
                        var apex=p+lean*(h*(t+.37f));
                        float radius=width*(1-i*.175f);
                        float angle=Rand(0,PI*2);
                        var first=center+Ring(angle)*radius;
                        var a=first;
                        for(int j=1;j<=5;j++)
                        {
                            var b=j==5?first:center+Ring(angle+j*PI*.4f)*(radius*Rand(.86f,1.1f))+Up*Rand(-.48f,.35f);
                            Tri(a,b,apex,tone+(i==2?1:0));
                            if(i==0) Tri(center,b,a,Needle);
                            a=b;
                        }
                    }
                }
                else if(dead)
                {
                    for(int i=0;i<3;i++)
                    {
                        var start=p+lean*(h*(.31f+.16f*i));
                        var tip=start+(Ring(i*2.4f+h)+Up*Rand(.5f,2))*h*.16f;
                        Stem(start,tip,r*.5f,trunk,false);
                        if(i==0) Stem(tip,tip+Up*h*.14f,r*.25f,Bone,false);
                    }
                }
                else
                {
                    int color=Aspen+(int)Rand(0,5.95f);
                    float w=h*Rand(.20f,.37f);
                    var center=top-lean*(h*.19f);
                    Crown(center,w*.94f,h*.29f,color);
                    for(int i=-1;i<=1;i+=2)
                    {
                        var fork=p+lean*h*Rand(.59f,.73f)+axis*(i*w*.74f);
                        Stem(p+lean*(h*.37f),fork,r*.48f,trunk,false);
                        Crown(fork,w*Rand(.61f,.9f),h*.23f,Max(Aspen,color-1),4);
                    }
                }
            }

            void Boulder(Vector3 p,float radius,float height,int tint)
            {
                int first=points.Count;
                float angle=Rand(0,PI*2);
                var shift=Ring(angle)*radius*.31f;
                var crown=p+Up*height-shift;
                var start=p+Ring(angle)*radius-Up*(radius*.97f);
                var end=p+Ring(angle)*radius*.69f+Up*(height*.7f);
                Vector3 a=start,b=end;
                for(int i=1;i<=5;i++)
                {
                    var v=Ring(angle+i*PI*.4f)*radius*Rand(.72f,1.15f);
                    var c=i==5?start:p+v-Up*(radius*.97f);
                    var d=i==5?end:p+v*Rand(.58f,.91f)+Up*(height*Rand(.48f,.89f));
                    Quad(a,c,d,b,tint);
                    Tri(b,d,crown,tint==Basalt?Slate:tint);
                    a=c; b=d;
                }
                if(height>.58f) Seal(first);
            }

            void Tuft(Vector3 p,float height,int tint)
            {
                float angle=Rand(0,PI*2);
                var center=p-Up*.105f;
                for(int i=0;i<4;i++)
                {
                    var side=Ring(angle+i*PI*.5f);
                    var tip=center+(side*.46f+Up*Rand(.68f,1.32f))*height;
                    Tri(center+Ring(angle+i*PI*.5f+.82f)*height*.44f,center,tip,tint);
                }
            }

            // Short wind-streaks across shallow standing water.
            void Ripples(Vector3 p,int color)
            {
                for(int i=0;i<5;i++)
                {
                    var center=p+new Vector3(Rand(-2,2),.04f+i*.004f,Rand(-1,1));
                    var u=Vector3.right*Rand(.46f,2.39f);
                    var v=Vector3.forward*Rand(.046f,.14f);
                    Quad(center-u-v,center-u+v,center+u+v*.36f,center+u-v*.42f,color+(i==0?1:0));
                }
            }

            void Fen(Vector2 q)
            {
                if(Marsh(q.x,q.y)<.65f || !Open(q,3)) return;
                var p=Place(q);
                if(Abs(p.y-WaterLevel)>.02f) return;
                Ripples(p,Pool);
                if(Rand()<.43f) return;
                for(int j=0;j<8;j++)
                {
                    var root=p+Ring(j*1.63f)*Rand(.34f,1.63f);
                    float h=Rand(.62f,1.74f);
                    Tuft(root,h,Rush+(j%3));
                    if(j>2) continue;
                    var tip=root+Up*h*1.3f+Vector3.right*.23f;
                    Stem(root-Up*.15f,tip,.049f,Brush,false);
                    Crown(tip,.086f,.27f,Bark,4);
                }
            }

            public void Grove(int x,int z)
            {
                state=(uint)((x+HalfX)*1597334677 ^ (z+HalfZ)*68363) | 1u;
                Vector2 Spot() => new(x+Rand(0,Chunk),z+Rand(0,Chunk));

                for(int i=0;i<10;i++)
                {
                    var center=Spot();
                    float pine=Highland(center.x,center.y), ash=Ash(center.x,center.y), marsh=Marsh(center.x,center.y);
                    float density=Noise(center.x*.009f+1.5f,center.y*.009f+73.2f);
                    int count=(int)((density-.23f)*(16+pine*22)*(1-.74f*ash));
                    float burn=Clamp01(.11f+ash*.7f+marsh*.61f+.72f*Fade(.66f,.79f,density));
                    for(int j=0;j<count;j++)
                    {
                        var q=center+Spread(21);
                        if(!Open(q,3.5f)) continue;
                        float h=Rand(5.4f,13.5f)*(1+pine*.45f-marsh*.21f);
                        Tree(Place(q),h,.13f+.73f*pine,burn);
                    }
                }

                for(int i=0;i<6;i++)
                {
                    var q=Spot();
                    float ash=Ash(q.x,q.y), hills=Highland(q.x,q.y);
                    float size=Rand(.6f,2.8f)*(1+ash*2.5f+hills*1.5f);
                    if(!Open(q,size*1.3f)) continue;
                    var p=Place(q);
                    if(p.y< -19) continue;
                    Boulder(p,size,size*Rand(.46f,1.75f),Slate+(int)Rand(0,5));
                    for(int j=0;j<2;j++)
                    {
                        var offset=q+Spread(size*1.46f);
                        if(Open(offset,size*.6f)) Boulder(Place(offset),size*.46f,size*Rand(.15f,.7f),Slate+j);
                    }
                }

                for(int i=0;i<22;i++)
                {
                    var q=Spot();
                    int color=Brush+(int)Rand(0,4);
                    for(int j=0;j<4;j++)
                    {
                        var a=q+Spread(5);
                        if(!Open(a,1,.8f)) continue;
                        var p=Place(a);
                        if(Marsh(a.x,a.y)>.65f && p.y< -18.9f)
                        {
                            for(int k=0;k<4;k++) Tuft(p+Ring(k*1.49f)*.49f,Rand(.92f,1.7f),Rush+k);
                        }
                        else if(j==0) Crown(p+Up*.29f,Rand(.74f,2.22f),Rand(.55f,1.51f),color,4);
                        else Tuft(p,Rand(.34f,1.19f),color+4);
                    }
                }
                if(x>450 && z< -580)
                    for(int i=0;i<84;i++) Fen(Spot());
            }
        }
    }
}
