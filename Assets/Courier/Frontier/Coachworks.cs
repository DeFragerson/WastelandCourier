using UnityEngine;

namespace Courier
{
    // Body and trim use per-renderer overrides. The shared fleet materials
    // always keep their original colours for the proving ground.
    public sealed partial class Career
    {
        internal readonly struct Finish
        {
            public readonly string name;
            public readonly int price, rank;
            public readonly Color32 enamel, trim;
            public Finish(string name,int price,int rank,int enamel,int trim)
            {
                this.name=name; this.price=price; this.rank=rank;
                static Color32 ColorOf(int c)=>new((byte)(c>>16),(byte)(c>>8),(byte)c,255);
                this.enamel=ColorOf(enamel);
                this.trim=ColorOf(trim);
            }
        }
        internal const int TidePaint=8, PostPaint=9, NightPaint=10, TradePaint=11;
        internal static readonly Finish[] Paints={
            new("field green",0,0,0x757b55,0x535d40),
            new("switchyard amber",95,0,0xe19b38,0x6c4432),
            new("railway blue",125,0,0x51788f,0x304756),
            new("red oxide",130,1,0xb75339,0x593329),
            new("porcelain",145,1,0xe2d9bd,0x547981),
            new("peat black",195,2,0x37333b,0x24222a),
            new("night post",260,3,0x3d515f,0xd5902e),
            new("brass service",350,4,0xcba258,0x4c3a38),
            new("tideglass",0,0,0x70cfbb,0x314064),
            new("postal scarlet",0,0,0xd23a32,0xffe2a5),
            new("indigo",0,0,0x464682,0x80e3d5),
            new("copper verdigris",0,0,0x287e73,0xe78951)
        };
        MeshRenderer shell;
        Material[] coats;
        int applied=-1;
        MaterialPropertyBlock pigment;
        readonly RaycastHit[] obstacles=new RaycastHit[24];
        internal bool Painted(int i)=>(Data.colors & (1<<i))!=0;

        internal void Coat(int color)
        {
            if(applied==color) return;
            if(!shell)
            {
                shell=Truck.transform.Find("Olive cargo body")?.GetComponent<MeshRenderer>();
                if(!shell) return;
                coats=shell.sharedMaterials;
                pigment=new MaterialPropertyBlock();
            }
            applied=color;
            for(int i=0;i<coats.Length;i++)
            {
                string layer=coats[i].name;
                bool main=layer.StartsWith("Olive");
                if(!main && !layer.StartsWith("Field green")) continue;
                pigment.SetColor("_BaseColor",main?Paints[color].enamel:Paints[color].trim);
                shell.SetPropertyBlock(color==0?null:pigment,i);
            }
        }

        internal void Respray(int i)
        {
            if(!AtDesk || !Data.Workshop(Stop)) { Deny("park at a workshop"); return; }
            var finish=Paints[i];
            if(!Painted(i))
            {
                if(i==TradePaint) { Deny("sell goods to all ten settlements"); return; }
                if(i==NightPaint) { Deny("file all three night prints"); return; }
                if(i==TidePaint) { Deny("earn this finish on the old ferry road"); return; }
                if(i==PostPaint) { Deny("recover all six safe deposits"); return; }
                if(Data.Rank<finish.rank) { Deny("build your rank with more deliveries"); return; }
                if(!Spend(finish.price)) return;
                Post(finish.name,-finish.price);
                Data.colors|=1<<i;
            }
            Data.paint=i;
            Coat(i);
            Notify(finish.name+" applied","purchase");
            Save();
        }

        internal void InspectTruck(float angle,int paint)
        {
            Coat(paint);
            var view=Game.chase.transform;
            var focus=Truck.position+Vector3.up*1.2f-Truck.transform.forward*.49f;
            var delta=Quaternion.Euler(0,angle+Truck.rotation.eulerAngles.y,0)*new Vector3(0,2.46f,8.8f);
            float range=delta.magnitude;
            int count=Physics.SphereCastNonAlloc(focus,.32f,delta.normalized,obstacles,range,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
            {
                var hit=obstacles[i];
                if(!hit.rigidbody && !hit.transform.IsChildOf(Truck.transform)) range=Mathf.Min(range,Mathf.Max(.5f,hit.distance-.16f));
            }
            view.position=focus+delta.normalized*range;
            view.LookAt(focus);
            Game.chase.fieldOfView=44;
        }
    }
}
