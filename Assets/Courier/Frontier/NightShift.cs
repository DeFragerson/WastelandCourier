using UnityEngine;
using static UnityEngine.Mathf;

namespace Courier
{
    // A cut-paper landscape on the terminal raster, from sky to foreground.
    // No scene camera, materials or input need to run behind the title.
    internal static class NightShift
    {
        public static Texture2D Paint()
        {
            const int W=640,H=360;
            var canvas=new Color32[W*H];
            var seed=new System.Random(117);
            int R(int lo,int hi)=>seed.Next(lo,hi);
            Color32 C(int rgb)=>new((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            var dark=C(0x081815);
            var soot=C(0x0e2422);
            var sun=C(0xffdf89);
            var brass=C(0xeea550);
            var orange=C(0xbc6036);
            void Paint(int x,int y,Color32 c)
            {
                if(x>=0 && x<W && y>=0 && y<H) canvas[x+W*(H-1-y)]=c;
            }
            void Box(int x,int y,int w,int h,Color32 c)
            {
                for(int i=0;i<w;i++)
                for(int j=0;j<h;j++) Paint(x+i,y+j,c);
            }
            void Stroke(int x,int y,int a,int b,Color32 c)
            {
                int steps=Max(1,Max(Abs(x-a),Abs(y-b)));
                for(int i=0;i<=steps;i++)
                    Paint(x+(a-x)*i/steps,y+(b-y)*i/steps,c);
            }
            void Disk(int x,int y,int r,Color32 c)
            {
                for(int i=-r;i<=r;i++)
                {
                    int reach=RoundToInt(Sqrt(r*r-i*i));
                    Box(x-reach,y+i,reach*2+1,1,c);
                }
            }
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                float h=InverseLerp(0,182,y);
                float shade=PerlinNoise(x*.009f,y*.08f);
                var c=Color32.Lerp(C(0x213a40),C(0xef9750),h*h*.45f+.57f*h+.055f*shade);
                if(shade<.33f && y<123) c=Color32.Lerp(c,soot,.16f);
                Paint(x,y,c);
            }
            Disk(466,120,62,C(0xffb55a));
            Disk(466,120,60,sun);
            for(int i=0;i<67;i++)
            {
                int x=R(270,640), y=R(35,142);
                Box(x,y,R(10,66),R(1,3),y>111?C(0xde8f53):C(0xad7957));
            }
            for(int j=0;j<3;j++)
            {
                var ink=j==0?C(0xa56c4d):j==1?C(0x7e5542):C(0x4f493b);
                for(int x=0;x<W;x++)
                {
                    int h=185+j*14-(int)(PerlinNoise(x*.014f,7.3f*j)*57+PerlinNoise(x*.067f,11.5f+j)*10)-R(0,4);
                    Box(x,h,1,270-h,ink);
                }
            }
            var steel=C(0x443f34);
            for(int i=0;i<5;i++)
            {
                int x=315+i*19,y=R(105,163);
                Box(x,y,7,202-y,steel);
                for(int j=0;j<3;j++) Box(x,y+8*j,7,3,C(0x83503c));
                Box(x-3,y+23,13,1,steel);
                for(int k=0;k<7;k++) Box(x-4-6*k,y-4-2*k,R(8,13),R(1,4),C(0x815f4d));
            }
            for(int i=0;i<14;i++) Box(R(254,448),R(151,183),R(14,50),53,steel);
            // Lattice repeater, guy wires and dish.
            for(int s=-1;s<=1;s+=2)
            {
                Stroke(487,47,487+s*15,180,soot);
                Stroke(487,69,487+s*79,197,steel);
                Stroke(487,115,487+s*48,202,steel);
                for(int j=0;j<9;j++)
                {
                    int y=65+j*12;
                    Stroke(487-s*(2+j),y,487+s*(4+j),y+12,soot);
                    Box(482-j,y,11+j*2,2,soot);
                }
            }
            Box(486,41,2,93,soot);
            Box(477,59,20,4,soot);
            Box(480,53,1,8,soot);
            Disk(500,82,7,soot);
            Disk(500,82,5,steel);
            Stroke(500,82,509,77,soot);
            for(int n=0;n<160;n++)
            {
                int x=R(210,650),y=R(187,224);
                int h=R(15,49)+(x>535?R(0,46):0);
                var c=n<80?C(0x373f34):C(0x20322b);
                Box(x,y-h,2,h,c);
                for(int j=3;j<h-10;j+=R(3,7))
                {
                    int reach=R(2,6)+j/8;
                    for(int k=-reach;k<=reach;k++)
                        Box(x+k,y-h+j+Abs(k)/2,1,R(1,8),c);
                }
            }
            for(int i=0;i<4;i++)
            {
                int x=609-i*94,y=63+i*38;
                Box(x,y,4,251-y,soot);
                Box(x-14,y+6,32,3,soot);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(x+s*11,y+1,3,7,soot);
                    for(int d=0;d<=95;d++)
                    {
                        float t=d/94f;
                        Paint(x+s*11-d,y+2+(int)(38*t+50*t*(1-t)),soot);
                    }
                }
            }
            Box(0,213,W,147,soot);
            for(int i=0;i<575;i++)
            {
                int y=R(215,313);
                Box(R(253,635),y,R(3,52),R(1,4),y<251?C(0x334335):C(0x21312a));
            }
            for(int i=0;i<42;i++) Box(R(250,631),R(244,263),R(7,32),1,i%5==0?brass:C(0x845941));
            // Flatbed 07, warm glass, spare wheel and a split headlight beam.
            for(int y=210;y<=235;y++)
                Stroke(542,213,640,y,y%4==0?C(0xcf9247):C(0xe1a858));
            Box(327,222,219,9,dark);
            Box(330,187,126,36,C(0x283b30));
            Box(332,190,119,22,soot);
            for(int x=330;x<456;x+=22) Box(x,188,3,34,dark);
            for(int y=187;y<222;y+=9) Box(330,y,125,2,dark);
            Box(330,187,125,2,brass);
            Box(341,166,54,21,soot);
            Box(346,165,49,2,orange);
            Box(393,168,46,19,C(0x28332d));
            for(int x=350;x<=431;x+=32) Box(x,166,3,24,dark);
            Box(448,174,14,49,dark);
            Box(459,167,52,60,C(0x324132));
            Box(459,164,55,6,dark);
            Box(461,164,52,2,brass);
            Box(468,171,39,24,dark);
            Box(470,173,16,20,C(0x916b40));
            Box(489,173,16,20,brass);
            Box(501,173,4,20,sun);
            Box(500,196,39,25,C(0x354331));
            Box(509,194,31,3,brass);
            Box(536,198,6,25,dark);
            Box(538,208,5,8,sun);
            Box(527,222,20,6,dark);
            Box(457,207,5,22,soot);
            Box(479,199,6,2,dark);
            Box(470,205,6,9,brass);
            Box(472,207,2,5,soot);
            Box(479,205,6,2,brass);
            Stroke(484,207,480,213,brass);
            Box(512,174,10,2,dark);
            Box(518,173,5,11,dark);
            Box(451,143,3,38,dark);
            Stroke(452,143,456,140,dark);
            Box(328,212,6,5,C(0xf15a28));
            for(int i=0;i<3;i++)
            {
                int x=i==2?511:359+i*38;
                Disk(x,229,18,dark);
                Disk(x,229,11,C(0x3b4235));
                Disk(x,229,8,soot);
                Disk(x,229,4,C(0x474735));
                Stroke(x-11,216,x+7,214,C(0x665a39));
            }
            for(int i=0;i<310;i++)
            {
                int x=R(202,690), y=R(274,320);
                Stroke(x,y,x+R(-19,13),y-R(4,29),dark);
            }
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int i=y*W+x;
                float light=SmoothStep(0,1,InverseLerp(173,381,x))*SmoothStep(0,1,InverseLerp(42,99,y));
                canvas[i]=Color32.Lerp(dark,canvas[i],light*R(91,101)*.01f);
            }
            var tex=new Texture2D(W,H,TextureFormat.RGBA32,false)
                {name="Night shift",filterMode=FilterMode.Point,hideFlags=HideFlags.DontSave};
            tex.SetPixels32(canvas);
            tex.Apply(false,true);
            return tex;
        }
    }
}
