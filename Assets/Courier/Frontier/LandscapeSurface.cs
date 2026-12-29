using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Courier
{
    public static partial class Landscape
    {
        // One mesh and draw per district. A vertex can have a second UV at the
        // transition from track to soil, but both share one collision surface.
        sealed class GroundMesh
        {
            const int Side=Tiles*8+1;
            readonly Survey survey;
            readonly LandscapeAssets assets;
            readonly Material material;
            readonly List<Vector3> points=new(10000);
            readonly List<Vector2> uv=new(10000);
            readonly List<int> faces=new(45000);
            readonly Sample[] samples=new Sample[Side*Side];
            readonly int[] stamp=new int[Side*Side], land=new int[Side*Side], road=new int[Side*Side];
            int revision,west,south;

            public GroundMesh(Survey survey,LandscapeAssets assets)
            {
                this.survey=survey;
                this.assets=assets;
                material=assets.Matte("Salt, tarmac and mud",assets.Own(SurfaceAtlas()),new Vector4(3.7f,.13f,.009f,.006f));
            }

            int SamplePoint(int index)
            {
                if(stamp[index]!=revision)
                {
                    samples[index]=survey.At(west+index%Side*Step,south+index/Side*Step);
                    stamp[index]=revision;
                    land[index]=road[index]=-1;
                }
                return index;
            }

            int Vertex(int index,bool track)
            {
                var lookup=track?road:land;
                int n=lookup[index];
                if(n>=0) return n;
                lookup[index]=points.Count;
                ref readonly var v=ref samples[index];
                points.Add(new Vector3(west+index%Side*Step,v.height,south+index/Side*Step));
                uv.Add(track?v.track:v.earth);
                return lookup[index];
            }

            void Tri(int a,int b,int c)
            {
                ref readonly var start=ref samples[a];
                bool track=start.lane>=0 && start.lane==samples[b].lane && start.lane==samples[c].lane &&
                    Min(start.edge,Min(samples[b].edge,samples[c].edge))<.34f;
                faces.Add(Vertex(a,track));
                faces.Add(Vertex(b,track));
                faces.Add(Vertex(c,track));
            }

            void Edge(int center,int a,int b,bool split)
            {
                if(!split) { Tri(center,a,b); return; }
                int mid=SamplePoint((a+b)/2);
                Tri(center,a,mid);
                Tri(center,mid,b);
            }

            public void Build(int x0,int z0)
            {
                revision++;
                west=x0*Tile-HalfX;
                south=z0*Tile-HalfZ;
                points.Clear(); uv.Clear(); faces.Clear();
                for(int z=z0;z<z0+Tiles;z++)
                for(int x=x0;x<x0+Tiles;x++)
                {
                    int step=survey.Stride(x,z);
                    int origin=(z-z0)*Side*8+(x-x0)*8;
                    for(int j=0;j<8;j+=step)
                    for(int i=0;i<8;i+=step)
                    {
                        int a=SamplePoint(origin+j*Side+i);
                        int b=SamplePoint(a+Side*step);
                        int c=SamplePoint(b+step);
                        int d=SamplePoint(a+step);
                        int seams=survey.Seams(x,z,i,j,step);
                        if(seams==0)
                        {
                            Tri(a,b,d);
                            Tri(d,b,c);
                        }
                        else
                        {
                            int center=SamplePoint((a+c)/2);
                            Edge(center,a,b,(seams&1)!=0);
                            Edge(center,b,c,(seams&2)!=0);
                            Edge(center,c,d,(seams&4)!=0);
                            Edge(center,d,a,(seams&8)!=0);
                        }
                    }
                }
                var mesh=assets.Own(new Mesh{name="Basin grade"});
                mesh.SetVertices(points);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(faces,0);
                mesh.RecalculateNormals();
                assets.Render($"Watershed {west} {south}",mesh,material,collision:mesh);
                mesh.UploadMeshData(true);
            }
        }

        // The first three columns read longitudinal station and signed lateral
        // distance, so paint and tyre wear follow corners without extra geometry.
        static Texture2D SurfaceAtlas()
        {
            const int Band=256, Width=Band*5, Height=512;
            var pixels=new Color32[Width*Height];
            Color ash=new Color32(143,128,116,255), pine=new Color32(112,115,78,255);
            Color gold=new Color32(160,142,94,255), rust=new Color32(154,106,74,255);
            Color shoulder=new Color32(150,128,94,255), gravel=new Color32(172,143,107,255);
            Color mud=new Color32(120,94,73,255), tar=new Color32(84,82,87,255);
            Color chalk=new Color32(231,220,173,255), yellow=new Color32(229,165,72,255);
            Color water=new Color32(74,105,100,255), silt=new Color32(149,181,178,255);
            for(int y=0;y<Height;y++)
            {
                float station=y*48f/Height;
                float r=Sin(2*PI*y/Height);
                float edgeWave=.019f*Sin(4*PI*r)+.012f*Sin(14*PI*r);
                // V chooses the district's soil. U blends that soil into the
                // shoulder, or fills a junction where two road UVs disagree.
                float v=(y+.5f)/Height;
                Color earth=v<.16f?Color.Lerp(water,ash,Fade(.085f,.155f,v)):
                    v<.22f?ash:v<.4f?Color.Lerp(ash,pine,Fade(.22f,.4f,v)):
                    v<.56f?Color.Lerp(pine,gold,Fade(.40f,.56f,v)):
                    v<.74f?Color.Lerp(gold,rust,Fade(.56f,.74f,v)):Color.Lerp(rust,shoulder,Fade(.74f,.85f,v));
                float run=v*Crossing, flood=Fade(38,76,run), worn=1-Fade(112,310,run);
                for(int x=0;x<Band;x++)
                {
                    float t=(x+.5f)/Band;
                    float grain=Hash(x,y)-.5f;
                    float stain=Noise(x*.078f,y*.08f)-.5f;
                    float grainy=grain*.16f+stain*.13f;
                    int k=y*Width+x;
                    float side=(t-.5f)/.277f;
                    float d=Abs(side);
                    float edge=d+edgeWave+.03f*stain;
                    float wheel=1-Fade(.02f,.17f,Abs(Abs(side)-.5f)-.178f);
                    Color c=tar*(1+grainy*.52f-.085f*wheel+.045f*Sin(y*.16f));
                    if(Abs(d-.924f)<.019f && grainy>-.085f) c=chalk*.82f;
                    if(d<.021f && station%8<4.4f && grainy>-.078f) c=yellow;
                    if(Abs(station-24)<.08f) c*=.77f;
                    Color grit=shoulder*(1+grainy*(1-Fade(1,1.39f,d)));
                    pixels[k]=Color.Lerp(c,grit,Fade(.985f,1.034f,edge));

                    float track=Abs(d-.31f+r*.017f+stain*.025f);
                    c=gravel*(1+grainy-.13f*(1-Fade(.049f,.114f,track))+.04f*(1-Fade(.02f,.16f,d)));
                    pixels[k+Band]=Color.Lerp(c,grit,Fade(.94f,1.13f,edge));
                    track=Abs(d-.39f+r*.056f+stain*.05f);
                    c=mud*(1+grainy*1.42f-.23f*(1-Fade(.08f,.21f,track)));
                    if(d<.22f && grainy>.035f) c=Color.Lerp(c,pine,.37f);
                    Color trail=Color.Lerp(c,grit,Fade(.81f,1.09f,edge));
                    pixels[k+Band*2]=trail;

                    // One non-repeating length of submerged ruts. Keep the
                    // ground and its reflections in a single depth surface.
                    float rut=1-Fade(.035f,.131f,Abs(d-.39f+stain*.048f+.021f*r));
                    float gleam=Fade(.21f,.47f,stain);
                    float mark=(.56f*rut+gleam*.44f)*(.91f+grainy*2)*(1-Fade(.56f,1.1f,d));
                    Color bed=Color.Lerp(water,silt,mark*worn);
                    pixels[k+Band*4]=Color.Lerp(trail,bed,flood);

                    c=t<.18f?Color.Lerp(tar,mud,Fade(.04f,.18f,t)):
                        t<.32f?Color.Lerp(mud,gravel,Fade(.18f,.32f,t)):
                        t<.47f?Color.Lerp(gravel,shoulder,Fade(.32f,.47f,t)):
                        Color.Lerp(shoulder,earth,Fade(.48f,.81f,t));
                    pixels[k+Band*3]=c;
                }
            }

            // Fissures and square patches break up the old arterial surface.
            var rng=new System.Random(774);
            for(int i=0;i<19;i++)
            {
                int row=rng.Next(18,Height-18), x=rng.Next(57,190);
                int run=rng.Next(6,40);
                for(int j=0;j<run;j++)
                {
                    int n=row*Width+x+j;
                    pixels[n]=Color.Lerp(pixels[n],tar*.55f,.78f);
                    row=Clamp(row+rng.Next(-1,2),0,Height-1);
                }
            }
            var texture=new Texture2D(Width,Height,TextureFormat.RGBA32,true)
            {
                name="Road survey", wrapModeU=TextureWrapMode.Clamp, wrapModeV=TextureWrapMode.Repeat,
                filterMode=FilterMode.Trilinear, anisoLevel=4
            };
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }
    }
}
