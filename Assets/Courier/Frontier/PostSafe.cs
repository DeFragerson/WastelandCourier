using UnityEngine;
using static Courier.Enamel;

namespace Courier
{
    // A freestanding branch safe faces the road (-Z locally). The door and
    // dispatch bag have independent meshes. Everything else is one batch.
    internal sealed class PostSafe
    {
        internal Transform frame, door, bag;
        internal Vector2 position;
        internal string route, name;
        internal float angle, speed;
        internal Vector3 Hook=>door.TransformPoint(1.33f,0,-.25f);
        internal void Restore(bool open,bool paid)
        {
            angle=open?112:0;
            door.localRotation=Quaternion.Euler(0,angle,0);
            bag.gameObject.SetActive(!paid);
        }
    }

    internal sealed partial class Yard
    {
        internal static PostSafe Safe(OutpostLife shop,Transform parent,int index,int link,float portion,int side)
        {
            var road=Basin.Roads[link];
            float d=road.Length*portion;
            var tangent=(road.At(d+2)-road.At(d-2)).normalized;
            var normal=new Vector2(tangent.y,-tangent.x)*side;
            var p=road.At(d)+normal*13;
            var rot=Quaternion.LookRotation(V(normal.x,0,normal.y));
            var pos=V(p.x,Landscape.Height(p.x,p.y),p.y);
            string name=$"safe {index+1:00}";
            var yard=new Yard(shop,parent,name,pos,rot);
            var safe=new PostSafe {frame=yard.root,position=p,name=name,route=road.code};
            yard.Strongbox(safe,index);
            yard.Finish();
            return safe;
        }

        void Strongbox(PostSafe safe,int id)
        {
            Box(Slab,0,-.2f,0,2.42f,1.17f,1.81f,true);
            Box(Coal,0,1.31f,.48f,1.96f,1.95f,.21f);
            Box(Red,0,.5f,0,1.96f,.29f,1.19f);
            Box(Claret,0,2.16f,0,1.96f,.22f,1.19f);
            Solid(0,1.29f,0,1.96f,1.93f,1.19f);
            Box(Iron,0,2.31f,0,2.07f,.09f,1.34f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(Claret,s*.895f,1.36f,0,.18f,1.47f,1.19f);
                Box(Paper,s*.99f,1.64f,0,.03f,.2f,1.12f);
                Box(Tar,s*.85f,.33f,-.78f,.24f,.16f,.24f);
                using(Place(s*.996f,.02f,-s*90)) Letter("07",Claret,Paper,0,1.19f,-.012f,.72f,.51f);
                // Short reflective bollards flank the approach.
                float x=s*1.58f;
                Drum(Tar,x,.31f,-.94f,.128f,1.29f);
                Drum(Safety,x,.817f,-.94f,.131f,.15f,lit:true);
            }
            Drum(Tar,0,2.62f,0,.105f,.6f);
            Drum(Red,0,3.24f,0,.42f,.84f);
            Drum(Snow,0,3.25f,0,.426f,.135f,lit:true);
            Drum(Tar,0,3.72f,0,.466f,.15f,top:.32f);
            Sign($"POST {id+1:00}",0,2.55f,-.46f,1.75f,.36f,Claret,Paper);
            Box(Oiled,0,.674f,0,1.58f,.064f,1.08f);
            Box(Oiled,0,1.609f,0,1.58f,.046f,1.08f);
            for(int i=0;i<7;i++)
                Box(i%2==1?Dust:Paper,-.48f+.155f*i,1.709f,.08f,.125f,.16f,.48f);
            Glow(Candle,0,2.02f,-.415f,1.38f,.035f,.071f);
            safe.bag=Joint("Rail pouch",V(0,.71f,-.09f),b=>{
                b.Box(Teal,0,.31f,0,.92f,.61f,.48f);
                b.Box(Mint,0,.554f,0,.94f,.18f,.49f);
                b.Box(Boot,0,.314f,-.253f,.122f,.61f,.04f);
                b.Glow(Snow,0,.366f,-.28f,.17f,.14f,.034f);
                b.Letter("MAIL",Paper,Teal,-.256f,.347f,-.249f,.32f,.16f,true);
            });
            safe.door=Joint("Seized hinge",V(-.79f,1.35f,-.637f),b=>{
                b.Box(Red,.79f,0,0,1.59f,1.46f,.155f);
                b.Box(Oxide,.79f,0,.084f,1.466f,1.37f,.043f);
                b.Box(Coal,.79f,.391f,-.082f,1.11f,.134f,.048f);
                b.Box(Snow,.79f,.481f,-.141f,1.23f,.056f,.17f);
                b.Letter("PULL",Safety,Tar,.61f,-.026f,-.089f,.792f,.26f,true);
                for(int s=-1;s<=1;s+=2)
                {
                    b.Drum(Zinc,0,s*.487f,0,.092f,.285f);
                    b.Box(Iron,1.33f,s*.185f,-.189f,.092f,.077f,.235f);
                    b.Box(Paper,.79f,s*.635f,-.081f,1.38f,.038f,.033f);
                }
                b.Box(Safety,1.33f,0,-.256f,.095f,.397f,.113f);
                for(int i=0;i<5;i++)
                    b.Box(Claret,.279f+i*.231f,-.398f,-.092f,.091f,.212f,.032f);
            });
        }
    }
}
