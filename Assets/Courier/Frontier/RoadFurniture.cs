using System.Collections.Generic;
using UnityEngine;
using static Courier.Enamel;

namespace Courier
{
    // Share the settlements' five-column stencil. Each turn board points to the
    // closest service stop reachable by taking that branch, excluding a U-turn.
    internal sealed partial class Yard
    {
        internal static OutpostLife RoadSigns(Transform root)
        {
            var host=new GameObject("District sign works");
            host.transform.SetParent(root,false);
            var shop=host.AddComponent<OutpostLife>();
            shop.Init();
            var directions=new Itinerary[Basin.Sites.Length];
            for(int i=0;i<directions.Length;i++)
            {
                directions[i]=new Itinerary();
                directions[i].Plan(i,false);
            }
            var exits=new List<Road>();
            for(int node=Basin.Sites.Length;node<Basin.Nodes.Length;node++)
            {
                exits.Clear();
                foreach(var r in Basin.Roads) if(r.from==node || r.to==node) exits.Add(r);
                if(exits.Count<3) continue;
                Vector2 Point(Road r,float d) => r.At(node==r.from?d:r.Length-d);
                var labels=new Dictionary<Road,string>();
                foreach(var road in exits)
                {
                    int id=Itinerary.Signpost(directions,node,road);
                    labels[road]=road.code=="F0"?"F0  CLOSED":id<0?road.code:Basin.Sites[id].name;
                }
                foreach(var inbound in exits)
                {
                    var forward=(Point(inbound,31)-Point(inbound,43)).normalized;
                    var right=new Vector2(forward.y,-forward.x);
                    var p=Point(inbound,37)+right*(inbound.width*.5f+3);
                    var near=Basin.Nearest(p);
                    if(near.distance<near.road.width*.5f+1) continue;
                    var pos=new Vector3(p.x,Landscape.Height(p.x,p.y),p.y);
                    var yard=new Yard(shop,host.transform,"Junction "+node,pos,Quaternion.LookRotation(V(forward.x,0,forward.y)));
                    int n=exits.Count-1;
                    foreach(int s in new[]{-1,1})
                    {
                        yard.Box(Zinc,s*1.39f,1.12f+n*.19f,0,.115f,3.1f+n*.38f,.12f);
                        yard.Box(Red,s*1.39f,1,0,.13f,.3f,.13f);
                    }
                    foreach(var r in exits)
                    {
                        if(r==inbound) continue;
                        float turn=Vector2.SignedAngle(forward,Point(r,24)-Point(r,0));
                        string line=turn>28 ? "< "+labels[r] : turn< -28 ? labels[r]+" >" : labels[r]+" +";
                        yard.Sign(line,0,1.8f+.60f*--n,-.12f,3.72f,.50f,
                            r.kind==0?Teal:r.kind==1?Navy:Oxide,Snow);
                    }
                    yard.Finish();
                }
            }
            return shop;
        }

        // Cargo paint is cosmetic. The original loose bodies, grip points and
        // box colliders still take every bump through the suspension.
        internal static GameObject[] Straps(OutpostLife shop,Rigidbody box,int serial)
        {
            var col=box.GetComponent<BoxCollider>();
            var items=new GameObject[5];
            var colors=new[]{Teal,Enamel.Flare,Blue,Iron,Claret};
            string[] mark={"07","FAST","GLASS","KG","SEAL"};
            for(int k=0;k<colors.Length;k++)
            {
                var y=new Yard(shop,box.transform,"Waybill "+serial,col.center,Quaternion.identity);
                float x=col.size.x/2, h=col.size.y/2, z=col.size.z/2;
                bool glass=k==(int)FreightClass.Fragile;
                if(glass)
                {
                    // A blue transit jacket and two reflective bands. Salvage
                    // has to be recognisable from the side and in bad light.
                    y.Box(Blue,0,0,0,x*2+.026f,h*2+.028f,z*2+.026f);
                    y.Box(Navy,0,0,0,x*2+.04f,.18f,z*2+.04f);
                }
                for(int s=-1;s<=1;s+=2)
                {
                    if(glass) y.Glow(Ice,s*x*.69f,0,0,.105f,h*2+.05f,z*2+.05f);
                    else y.Box(colors[k],s*x*.68f,0,0,.087f,h*2+.02f,z*2+.02f);
                    using(y.Place(0,0,s>0?180:0))
                    {
                        y.Letter(mark[k],colors[k],Paper,0,.07f,-z-.032f,.75f,.25f);
                        y.Letter("B-"+serial,Paper,Coal,0,-.18f,-z-.032f,.4f,.17f);
                    }
                    if(glass) using(y.Place(0,0,s*90))
                        y.Letter("GLASS",Navy,Ice,0,.04f,-x-.032f,.99f,.31f);
                }
                y.Finish();
                items[k]=y.root.gameObject;
                items[k].SetActive(false);
            }
            return items;
        }

        internal static GameObject Salvage(OutpostLife shop,Transform root,int index,Vector3 p,int kind)
        {
            var y=new Yard(shop,root,"Drift "+index,p,Quaternion.identity);
            var color=kind==0?Ice:kind==1?Straw:OldPink;
            for(int i=0;i<11;i++)
            {
                float angle=i*137.5f*Mathf.Deg2Rad;
                float radius=5+i*.52f;
                var xy=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*radius;
                using(y.Tilt(V(xy.x,i%4*.64f,xy.y),i*31,i*25,i*9))
                {
                    y.Box(i%2==0?Soot:Zinc,0,0,0,.31f,.4f,.38f);
                    y.Glow(color,0,.04f,0,.35f,.085f,.41f);
                }
            }
            y.Finish();
            return y.root.gameObject;
        }
    }
}
