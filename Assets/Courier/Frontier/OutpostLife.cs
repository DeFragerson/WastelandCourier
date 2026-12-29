using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Courier
{
    // One palette atlas for the whole line. The dispatch boards use a hand-drawn
    // five-column stencil so they stay readable through the low-resolution camera.
    internal enum Enamel
    {
        Coal=0x24252b, Tar=0x383741, Rubber=0x262129, Glass=0x374955,
        Soot=0x484541, Iron=0x56565a, Zinc=0x858686, Mist=0xabb3a9,
        Paper=0xe1d7b5, Plaster=0xb7ae95, Sand=0xa98d69, Slab=0x888273,
        Brick=0x8c5743, Dust=0xc59973, Boot=0x442c22, Oiled=0x5d4033,
        Pine=0x78644f, Wheat=0xbf9963, Straw=0xe9bf68, Amber=0xed9036,
        Safety=0xd8ac30, Flare=0xe35224, Oxide=0x98422d, Red=0xc63c2b,
        Claret=0x7c3739, OldPink=0xaa7364, Navy=0x39435c, Denim=0x4e6480,
        Blue=0x4c7991, Teal=0x2d6560, Mint=0x70a59a, Sage=0x909577,
        Pea=0x626941, Forest=0x38473e, Leaf=0x69834e, Honey=0xf1b76f,
        Candle=0xffdca2, Peach=0xd08c63, Copper=0x975b45, Skin=0xc4916a,
        Signal=0xff3214, Snow=0xf7f3d9, Flame=0xff7721, Ice=0x87cdda,
        Stain=0x9e957d, Rust=0x744530, Earth=0xa28b71, Silt=0xb29c7d,
        Ochre=0xa96a2f, Autumn=0xd58937
    }

    [DisallowMultipleComponent]
    public sealed class OutpostLife : MonoBehaviour
    {
        const int Side=512;
        Texture2D atlas;
        int nextColor, x=1, y=3;
        readonly Dictionary<Enamel,Vector2> swatches=new();
        readonly Dictionary<(string,Enamel,Enamel),Rect> labels=new();
        readonly List<Mesh> meshes=new();
        readonly List<Light> lamps=new();
        readonly List<(Transform joint,Quaternion rest,Vector3 axis,float rate,bool radio)> motors=new();
        readonly List<(Transform head,Quaternion rest)> crew=new();
        readonly List<(GameObject prop,System.Predicate<Waybill> show)> scenes=new();
        readonly Dictionary<int,GameObject[]> projects=new();
        internal readonly OutpostSmoke smoke=new();
        Career career;
        (int chapter,int caches,bool quiet) progress=(-1,0,false);
        Transform observer;
        Material clay, glass;

        internal void Init()
        {
            atlas=new Texture2D(Side,Side,TextureFormat.RGBA32,false)
            {
                name="Basin sign shop", filterMode=FilterMode.Point,
                wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.DontSave
            };
            var shader=Resources.Load<Shader>("ClaySurface");
            Material Coat(string label,float bulb)
            {
                var mat=new Material(shader) {name=label,hideFlags=HideFlags.DontSave};
                mat.SetTexture("_BaseMap",atlas);
                mat.SetVector("_Finish",new Vector4(6,.105f,.02f,.018f));
                mat.SetFloat("_Bulb",bulb);
                return mat;
            }
            clay=Coat("Weathered enamel",0);
            glass=Coat("Gaslight",1.15f);
        }

        internal void Finish()
        {
            atlas.Apply(false,true);
            swatches.Clear();
            labels.Clear();
        }

        internal Material[] Materials(Mesh mesh,bool matte,bool lit)
        {
            meshes.Add(mesh);
            return matte && lit ? new[]{clay,glass} : new[]{matte?clay:glass};
        }

        static Color32 ColorOf(Enamel p) => new((byte)((int)p>>16),(byte)((int)p>>8),(byte)p,255);

        internal Vector2 UV(Enamel p)
        {
            if(swatches.TryGetValue(p,out var uv)) return uv;
            atlas.SetPixel(nextColor,0,ColorOf(p));
            return swatches[p]=new Vector2((nextColor++ + .5f)/Side,.5f/Side);
        }

        // Top row is bit zero of each column.
        static long Glyph(char c) => c switch
        {
            'A'=>0x7e0909097e, 'B'=>0x7f49494936, 'C'=>0x3e41414122,
            'D'=>0x7f4141221c, 'E'=>0x7f49494941, 'F'=>0x7f09090901,
            'G'=>0x3e4149497a, 'H'=>0x7f0808087f, 'I'=>0x00417f4100,
            'J'=>0x2040413f01, 'K'=>0x7f08142241, 'L'=>0x7f40404040,
            'M'=>0x7f020c027f, 'N'=>0x7f0204087f, 'O'=>0x3e4141413e,
            'P'=>0x7f09090906, 'Q'=>0x3e4151215e, 'R'=>0x7f09192946,
            'S'=>0x4649494931, 'T'=>0x01017f0101, 'U'=>0x3f4040403f,
            'V'=>0x1f2040201f, 'W'=>0x7f2018207f, 'X'=>0x6314081463,
            'Y'=>0x0304780403, 'Z'=>0x6151494543, '0'=>0x3e5149453e,
            '1'=>0x00427f4000, '2'=>0x6251494946, '3'=>0x2241494936,
            '4'=>0x1814127f10, '5'=>0x2745454539, '6'=>0x3e49494932,
            '7'=>0x0101710907, '8'=>0x3649494936, '9'=>0x264949493e,
            '-'=>0x0808080808, '+'=>0x08083e0808, '/'=>0x6010080403,
            '>'=>0x08082a1c08, '<'=>0x081c2a0808, _=>0
        };

        internal Rect Label(string text,Enamel bg,Enamel fg)
        {
            text=text.ToUpperInvariant();
            var key=(text,bg,fg);
            if(labels.TryGetValue(key,out var result)) return result;
            int width=6*text.Length+1;
            if(x+width>=Side){ x=1; y+=10; }
            var paper=ColorOf(bg);
            var ink=ColorOf(fg);
            for(int j=0;j<9;j++)
            for(int i=0;i<width;i++) atlas.SetPixel(x+i,y+j,paper);
            for(int n=0;n<text.Length;n++)
            {
                long bits=Glyph(text[n]);
                for(int i=0;i<5;i++)
                for(int j=0;j<7;j++)
                    if((bits & (1L<<(8*(4-i)+j)))!=0) atlas.SetPixel(x+1+n*6+i,y+7-j,ink);
            }
            result=new Rect((x+.1f)/Side,(y+.1f)/Side,(width-.2f)/Side,8.8f/Side);
            x+=width+1;
            return labels[key]=result;
        }

        internal void Lamp(Transform parent,Vector3 position,float range,float power,Color color)
        {
            var go=new GameObject("Sodium");
            go.transform.SetParent(parent,false);
            go.transform.localPosition=position;
            var lamp=go.AddComponent<Light>();
            lamp.type=LightType.Point;
            lamp.range=range;
            lamp.intensity=power;
            lamp.color=color;
            lamp.shadows=LightShadows.None;
            lamp.enabled=false;
            lamps.Add(lamp);
        }

        internal void Motor(Transform t,Vector3 axis,float rate,bool radio)
            => motors.Add((t,t.localRotation,axis,rate,radio));

        internal void Watch(Transform head) => crew.Add((head,head.rotation));

        internal void Reveal(Transform prop,System.Predicate<Waybill> show,bool initially)
        {
            prop.gameObject.SetActive(initially);
            scenes.Add((prop.gameObject,show));
        }

        internal void RegisterWorks(int site,GameObject[] stages)
        {
            projects.Add(site,stages);
            SetWorks(site,0);
        }

        // Only the dressing and lights change. Vehicle and pedestrian collision
        // volumes belong to the permanent yard throughout restoration.
        public void SetWorks(int site,int stage)
        {
            if(!projects.TryGetValue(site,out var stages)) return;
            stage=Mathf.Clamp(stage,0,stages.Length-1);
            for(int i=0;i<stages.Length;i++)
                if(stages[i].activeSelf!=(stage==i)) stages[i].SetActive(stage==i);
        }

        void Start()
        {
            if(scenes.Count>0) career=FindAnyObjectByType<Career>();
        }

        void LateUpdate()
        {
            if(career && career.Data!=null)
            {
                var data=career.Data;
                var state=(data.chapter,data.caches,data.quiet);
                if(state!=progress)
                {
                    progress=state;
                    foreach(var (prop,show) in scenes) prop.SetActive(show(data));
                }
            }
            if(motors.Count+crew.Count+lamps.Count==0) return;
            if(!observer) observer=Camera.main?.transform;
            if(!observer) return;
            var eye=observer.position;
            float t=Time.time;
            smoke.Draw(transform,eye,t);
            foreach(var (part,rest,axis,rate,radio) in motors)
            {
                if((eye-part.position).sqrMagnitude>550*550) continue;
                if(radio && progress.quiet && progress.chapter>=15) continue;
                part.localRotation=rest*Quaternion.AngleAxis(t*rate,axis);
            }
            foreach(var (head,rest) in crew)
            {
                Vector3 delta=eye-head.position;
                if(delta.sqrMagnitude>3600) continue;
                Vector3 local=Quaternion.Inverse(rest)*delta;
                float turn=local.z<0 && delta.sqrMagnitude<230
                    ? Mathf.Clamp(Mathf.Atan2(-local.x,-local.z)*Mathf.Rad2Deg,-60,60)
                    : 14*Mathf.Sin(t*.8f);
                var to=rest*Quaternion.Euler(3*Mathf.Sin(t*1.4f),turn,0);
                head.rotation=Quaternion.Slerp(head.rotation,to,1-Mathf.Exp(-4*Time.deltaTime));
            }
            if(Time.frameCount%10!=0) return;
            foreach(var lamp in lamps)
                lamp.enabled=(eye-lamp.transform.position).sqrMagnitude<105*105;
        }

        void OnDestroy()
        {
            smoke.Dispose();
            foreach(var mesh in meshes) CoreUtils.Destroy(mesh);
            CoreUtils.Destroy(atlas);
            CoreUtils.Destroy(clay);
            CoreUtils.Destroy(glass);
        }
    }
}
