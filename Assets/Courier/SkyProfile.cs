using System;
using UnityEngine;

namespace Courier
{
    [CreateAssetMenu(menuName="Courier/Sky profile")]
    public sealed class SkyProfile : ScriptableObject
    {
        [Header("Clock and sun")]
        [Min(1)] public float dayMinutes=24;
        [Range(0,23.99f)] public float startHour=15;
        [Range(15,85)] public float altitude=65;
        [Range(-180,180)] public float orientation=-6;
        public Material skybox;
        [Header("Season")]
        public Vector2 clearSeconds=new(65,155);
        public Vector2 eventSeconds=new(42,110);
        [Min(1)] public float fadeSeconds=10;
        public Front[] fronts={
            new(){id="rain",weight=3,intensity=new(.15f,1),peak=new(){rain=1,cover=1}},
            new(){id="fog",weight=2,intensity=new(.18f,1),peak=new(){fog=1,cover=.75f}}
        };

        [Header("Cyclic palette, in order by local hour")]
        public Palette[] lightKeys =
        {
            new(0,    "111635","454571","9397bf","4c68a2",.31f,.12f,1),
            new(4.6f, "171b40","6b577f","a58ca0","6779a5",.21f,.16f,.85f),
            new(5.5f, "423669","ec8768","ffb375","e88b76",.06f,.39f,.23f),
            new(6,    "584277","ffac72","ffcc86","ff9061",0,.52f,0),
            new(7,    "525983","ffd495","ffe4be","ffb871",1.35f,.77f,0),
            new(9,    "517ead","ffdeba","fff2db","ffe0b6",1.62f,.97f,0),
            new(12,   "4181ac","ffe6c9","fff9ec","fff3d9",1.78f,1,0),
            new(15,   "47789c","ffdbad","fff0d4","ffebcf",1.65f,1,0),
            new(17,   "56577f","ffaf6e","ffe19c","ffb362",1.39f,.79f,0),
            new(18,   "593759","ff9257","ffad78","ff7c4d",0,.50f,0),
            new(18.6f,"3f3261","d9656b","f09877","bb86a8",.06f,.34f,.24f),
            new(19.6f,"232049","895e84","917997","6476ac",.19f,.18f,.82f),
            new(21,   "141730","484775","a39ac1","50659f",.30f,.12f,1)
        };

        public Palette Evaluate(float hour)
        {
            if(lightKeys==null || lightKeys.Length==0) return new Palette(0,"4781aa","ffe9c8","fff5dd","ffefdd",1.6f,1,0);
            for(int i=0;i<lightKeys.Length;i++)
            {
                var a=lightKeys[i];
                var b=lightKeys[(i+1)%lightKeys.Length];
                float end=i==lightKeys.Length-1 ? b.hour+24 : b.hour;
                float t=hour<lightKeys[0].hour ? hour+24 : hour;
                if(t>=a.hour && t<end) return Palette.Lerp(a,b,(t-a.hour)/(end-a.hour));
            }
            return lightKeys[0];
        }

        public Vector3 Sun(float hour)
        {
            float phase=(hour-6)*Mathf.PI/12;
            float tilt=altitude*Mathf.Deg2Rad;
            float sine=Mathf.Sin(phase);
            return Quaternion.Euler(0,orientation,0)*
                new Vector3(-Mathf.Cos(phase),sine*Mathf.Sin(tilt),-sine*Mathf.Cos(tilt));
        }
    }

    [Serializable]
    public struct Palette
    {
        [Range(0,24)] public float hour;
        public Color zenith,horizon,cloud,direct;
        public float power,ambient,stars;

        static Color Colour(string value)
        {
            ColorUtility.TryParseHtmlString("#"+value,out var c);
            return c;
        }

        public Palette(float hour,string zenith,string horizon,string cloud,string direct,float power,float ambient,float stars)
        {
            this.hour=hour;
            this.zenith=Colour(zenith);
            this.horizon=Colour(horizon);
            this.cloud=Colour(cloud);
            this.direct=Colour(direct);
            this.power=power;
            this.ambient=ambient;
            this.stars=stars;
        }

        public static Palette Lerp(Palette a,Palette b,float t) => new()
        {
            zenith=Color.Lerp(a.zenith,b.zenith,t),
            horizon=Color.Lerp(a.horizon,b.horizon,t),
            cloud=Color.Lerp(a.cloud,b.cloud,t),
            direct=Color.Lerp(a.direct,b.direct,t),
            power=Mathf.Lerp(a.power,b.power,t),
            ambient=Mathf.Lerp(a.ambient,b.ambient,t),
            stars=Mathf.Lerp(a.stars,b.stars,t)
        };
    }
}
