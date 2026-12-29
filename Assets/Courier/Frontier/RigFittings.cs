using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Courier
{
    // Hardware uses the same local coordinates as FleetTruck's Convoy shell.
    // One mesh, no decorative colliders to catch the courier or loose freight.
    sealed class RigFittings
    {
        const int Rubber=0, Iron=1, Steel=2, Straw=3, Ochre=4, Oxide=5, Coil=6;
        readonly Transform truck;
        readonly List<(Transform tire,Vector3 stock)> tires=new();
        readonly List<Vector3> vertices=new();
        readonly List<Vector2> uvs=new();
        readonly List<int> indices=new(), live=new();
        GameObject rack;
        Texture2D colors;
        Material metal, ceramic;
        Mesh mesh;
        MeshRenderer renderer;
        int installed;

        public RigFittings(Transform parent)
        {
            truck=parent;
            foreach(Transform hub in truck)
            {
                var tire=hub.Find("Tread");
                if(tire) tires.Add((tire,tire.localScale));
            }
        }

        void Assemble()
        {
            rack=new GameObject("Road kit");
            rack.transform.SetParent(truck,false);
            colors=new Texture2D(7,1,TextureFormat.RGBA32,false)
            {
                name="Depot enamel",hideFlags=HideFlags.DontSave,filterMode=FilterMode.Point
            };
            colors.SetPixels32(new Color32[]{
                new(38,39,39,255),new(66,70,63,255),new(141,144,128,255),
                new(236,215,161,255),new(225,147,54,255),new(136,62,39,255),new(91,213,197,255)
            });
            colors.Apply(false,true);
            metal=CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("ClaySurface"));
            metal.SetTexture("_BaseMap",colors);
            mesh=new Mesh {name="Convoy extras",hideFlags=HideFlags.DontSave};
            rack.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=rack.AddComponent<MeshRenderer>();
        }

        public void Fit(int grip,int spring,int engine,int brake,int fuel,int liner,int gear)
        {
            int kit=grip | spring<<2 | engine<<4 | brake<<6 | fuel<<8 | liner<<10 | gear<<12;
            if(kit==installed) return;
            installed=kit;
            foreach(var (tire,stock) in tires)
                tire.localScale=new Vector3(stock.x*(1+grip*.055f),stock.y,stock.z);
            if(!rack) Assemble();
            rack.SetActive(kit!=0);
            if(kit==0) return;
            vertices.Clear();
            uvs.Clear();
            indices.Clear();
            live.Clear();
            for(int s=-1;s<=1;s+=2)
            {
                // Wide mud flaps, reflective ends and larger skirts.
                if(grip>0)
                {
                    Box(Rubber,s*.931f,.384f,-3.235f,.522f+.027f*grip,.58f,.06f);
                    Box(Steel,s*.931f,.598f,-3.27f,.529f,.06f,.036f);
                    for(int i=0;i<grip;i++)
                        Box(Straw,s*(1.083f-.136f*i),.217f,-3.273f,.074f,.131f,.018f,s*30);
                }
                // Leaf packs below the deck and damper mounts above each axle.
                for(int i=0;i<spring;i++)
                {
                    Box(Iron,s*.61f,.357f+.047f*i,-2.08f, .106f,.046f,1.82f-.34f*i);
                    float z=-2.59f+.55f*i;
                    Box(Steel,s*1.173f,.925f,z,.075f,.16f,.229f);
                    Box(Ochre,s*1.203f,.933f,z,.051f,.083f,.187f);
                }
                // Insulated stack, clamps and bonnet louvers.
                if(engine>0)
                {
                    Box(Iron,s*1.015f,1.79f,-.187f,.194f,1.11f,.175f);
                    for(int i=0;i<engine;i++)
                    {
                        Box(i==0?Ochre:Steel,s*1.015f,2.27f-.288f*i,-.187f,.222f,.079f,.21f);
                        Box(Iron,s*.36f,1.353f,1.18f+.188f*i,.337f,.057f,.14f);
                        Box(Rubber,s*.36f,1.36f,1.254f+.188f*i,.27f,.032f,.018f);
                    }
                }
                // Air receiver behind the flaps, plus safety chevrons on the sill.
                if(brake>0)
                {
                    Box(Iron,s*.829f,.437f,-3.473f,.462f,.18f,.18f);
                    for(int i=0;i<brake;i++)
                    {
                        float x=s*(.745f+.127f*i);
                        Box(Steel,x,.437f,-3.473f,.049f,.211f,.211f);
                        Box(i%2==0?Ochre:Straw,x,.451f,-3.819f,.084f,.111f,.014f,s*28);
                    }
                }
                // Capped auxiliary cans secured alongside the two stock saddles.
                for(int i=0;i<fuel;i++)
                {
                    float z=-.5f-.21f*i;
                    Box(Oxide,s*1.082f,.534f,z,.209f,.357f,.186f);
                    Box(Iron,s*1.082f,.504f,z,.238f,.061f,.208f);
                    Box(Steel,s*1.102f,.735f,z,.076f,.056f,.095f);
                    Box(Straw,s*1.19f,.617f,z,.015f,.052f,.098f);
                }
                for(int i=0;i<liner;i++)
                {
                    float z=-1.01f-1.04f*i;
                    Box(Rubber,s*1.103f,1.412f,z,.141f,.069f,.914f);
                    Box(Steel,s*1.143f,1.348f,z,.108f,.213f,.109f);
                    Box(Ochre,s*1.203f,1.337f,z,.035f,.09f,.135f);
                }
            }
            if(liner>0)
            {
                Box(Rubber,0,.901f,-2.05f,2.087f,.006f,3.249f);
                for(int i=-5;i<=5;i++)
                    Box(Iron,i*.195f,.905f,-2.05f,.023f,.005f,3.21f);
            }
            if((gear & (1<<Career.Winch))!=0)
            {
                // The moving cable starts at the mouth of either fairlead.
                Fairlead(.57f,2.82f,1);
                Fairlead(.36f,-3.96f,-1);
            }
            bool radio=(gear & (1<<Career.Scanner))!=0, field=(gear & (1<<Career.Shield))!=0;
            bool can=(gear & (1<<Career.Can))!=0;
            if(radio || field || can) Roof(radio,field,can);
            if((gear & (1<<Career.Tie))!=0)
            {
                // Tensioner, return spring and anchor loops on the rear stake.
                Box(Iron,1.148f,1.068f,-3.382f,.106f,.304f,.236f);
                for(int s=-1;s<=1;s+=2)
                    Box(Steel,1.211f,1.068f+s*.118f,-3.382f,.086f,.043f,.298f);
                Box(Ochre,1.214f,1.068f,-3.382f,.082f,.186f,.157f);
                Box(Rubber,1.26f,1.068f,-3.382f,.03f,.063f,.07f);
            }
            if((gear & (1<<Career.CameraKit))!=0)
            {
                // White survey case and latches on the passenger side.
                Box(Rubber,1.13f,1.101f,-.843f,.146f,.358f,.544f);
                Box(Straw,1.198f,1.09f,-.843f,.121f,.317f,.504f);
                Box(Oxide,1.261f,1.08f,-.843f,.021f,.085f,.398f);
                for(int s=-1;s<=1;s+=2)
                    Box(Iron,1.255f,1.177f,-.843f+s*.171f,.045f,.12f,.069f);
                Box(Steel,1.186f,1.261f,-.843f,.065f,.065f,.194f);
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uvs);
            mesh.subMeshCount=field?2:1;
            mesh.SetTriangles(indices,0,false);
            if(field)
            {
                if(!ceramic) ceramic=new Material(metal){hideFlags=HideFlags.DontSave};
                renderer.sharedMaterials=new[]{metal,ceramic};
                mesh.SetTriangles(live,1,false);
                Field(0);
            }
            else renderer.sharedMaterials=new[]{metal};
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        void Fairlead(float y,float z,float direction)
        {
            Box(Iron,0,y,z-.153f*direction,.928f,.22f,.215f);
            Box(Rubber,0,y,z-.044f*direction,.515f,.144f,.072f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(Steel,0,y+s*.077f,z,.415f,.058f,.075f);
                Box(Ochre,s*.231f,y,z,.058f,.224f,.089f);
                Box(Iron,s*.307f,y,z-.061f*direction,.139f,.288f,.151f);
                // Shackles on each side of the roller jaws.
                Box(Steel,s*.369f,y+.037f,z,.183f,.042f,.057f);
                Box(Ochre,s*.304f,y-.04f,z,.043f,.166f,.048f,s*9);
                Box(Ochre,s*.434f,y-.04f,z,.043f,.166f,.048f,-s*9);
                Box(Ochre,s*.369f,y-.127f,z,.181f,.042f,.048f);
            }
        }

        void Roof(bool radio,bool field,bool can)
        {
            for(int s=-1;s<=1;s+=2)
            {
                Box(Iron,s*.697f,2.27f,.141f,.089f,.119f,.563f);
                Box(Steel,0,2.334f,.141f+s*.252f,1.673f,.058f,.064f);
            }
            Box(Iron,0,2.373f,.141f,1.577f,.037f,.553f);
            if(radio)
            {
                // Receiver with a raked whip and two directional elements.
                Box(Rubber,-.556f,2.48f,.14f,.403f,.191f,.397f);
                Box(Steel,-.556f,2.59f,.14f,.431f,.042f,.415f);
                for(int i=0;i<4;i++) Box(Iron,-.687f+i*.085f,2.484f,-.068f,.042f,.113f,.026f);
                Box(Ochre,-.669f,2.652f,0,.107f,.115f,.102f);
                Box(Steel,-.703f,3.032f,0,.037f,.751f,.039f,5);
                Box(Iron,-.713f,3.157f,0,.381f,.042f,.054f,5);
                Box(Iron,-.726f,3.298f,0,.269f,.036f,.049f,5);
                Box(Ochre,-.736f,3.402f,0,.056f,.102f,.067f,5);
            }
            if(field)
            {
                Box(Rubber,.554f,2.473f,.14f,.432f,.168f,.409f);
                Box(Oxide,.554f,2.719f,.14f,.154f,.377f,.154f);
                for(int i=0;i<3;i++)
                {
                    Box(Steel,.554f,2.557f+i*.108f,.14f,.381f,.041f,.332f);
                    Box(Coil,.554f,2.605f+i*.108f,.14f,.282f,.054f,.236f);
                }
                Box(Iron,.554f,2.895f,.14f,.347f,.079f,.308f);
                Box(Straw,.554f,2.968f,.14f,.122f,.091f,.106f);
            }
            if(can)
            {
                // Spare diesel rides upright in a strapped steel cradle.
                Box(Oxide,0,2.612f,.14f,.437f,.448f,.239f);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(Ochre,0,2.612f,.018f,.028f,.341f,.021f,s*43);
                    Box(Rubber,s*.168f,2.607f,.14f,.047f,.471f,.267f);
                    Box(Steel,.036f+s*.081f,2.875f,.14f,.042f,.092f,.089f);
                }
                Box(Iron,.036f,2.924f,.14f,.208f,.033f,.094f);
                Box(Steel,-.127f,2.869f,.14f,.092f,.073f,.102f);
            }
        }

        public void Field(float exposure)
        {
            if(ceramic) ceramic.SetFloat("_Bulb",.16f+exposure*(1.33f+.46f*Mathf.Sin(Time.time*17)));
        }

        void Box(int color,float x,float y,float z,float w,float h,float d,float roll=0)
        {
            var p=new Vector3(x,y,z);
            var q=Quaternion.Euler(0,0,roll);
            var a=q*Vector3.right*(w*.5f);
            var b=q*Vector3.up*(h*.5f);
            var c=Vector3.forward*(d*.5f);
            Face(p+c,a,b,color); Face(p-c,b,a,color);
            Face(p+a,b,c,color); Face(p-a,c,b,color);
            Face(p+b,c,a,color); Face(p-b,a,c,color);
        }

        void Face(Vector3 p,Vector3 a,Vector3 b,int color)
        {
            int i=vertices.Count;
            vertices.Add(p-a-b); vertices.Add(p+a-b); vertices.Add(p+a+b); vertices.Add(p-a+b);
            for(int k=0;k<4;k++) uvs.Add(new Vector2((color+.5f)/7,.5f));
            var tris=color==Coil ? live : indices;
            tris.Add(i); tris.Add(i+1); tris.Add(i+2);
            tris.Add(i); tris.Add(i+2); tris.Add(i+3);
        }

        public void Dispose()
        {
            foreach(var (tire,stock) in tires) if(tire) tire.localScale=stock;
            CoreUtils.Destroy(rack);
            CoreUtils.Destroy(mesh);
            CoreUtils.Destroy(colors);
            CoreUtils.Destroy(metal);
            CoreUtils.Destroy(ceramic);
        }
    }
}
